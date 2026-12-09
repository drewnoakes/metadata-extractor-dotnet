// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using System.Buffers.Binary;
using System.Text;
using MetadataExtractor.Formats.Tiff;
using MetadataExtractor.Formats.Xmp;
using MetadataExtractor.Util;

namespace MetadataExtractor.Formats.Jxl;

/// <summary>Reads JPEG XL files, either a bare codestream or a codestream in an ISO BMFF container.</summary>
/// <remarks>
/// Reads the image size and orientation from the codestream header, and the Exif and XMP boxes of containers.
/// Boxes may be stored as is (<c>Exif</c>, <c>xml </c>) or Brotli compressed in a <c>brob</c> box, which starts with the type of the compressed box.
/// Brotli compressed boxes are only read on .NET 8 and later.
/// </remarks>
public static class JxlMetadataReader
{
    private const int MaxBoxes = 1000;
    private const int MaxHeaderLength = 64;
    private const int MaxMetadataLength = 64 * 1024 * 1024; // for all Exif and XMP boxes of a file together, compressed and decompressed

    private static readonly byte[] _containerSignature = [0x00, 0x00, 0x00, 0x0C, 0x4A, 0x58, 0x4C, 0x20, 0x0D, 0x0A, 0x87, 0x0A];
    private static readonly byte[] _codestreamSignature = [0xFF, 0x0A];

    // Width / height ratios of the codestream size header, indexed by the ratio field minus one.
    private static readonly (int Numerator, int Denominator)[] _ratios = [(1, 1), (12, 10), (4, 3), (3, 2), (16, 9), (5, 4), (2, 1)];

    /// <exception cref="IOException"/>
    public static IReadOnlyList<Directory> ReadMetadata(Stream stream)
    {
        var directory = new JxlDirectory();
        var directories = new List<Directory> { directory };

        try
        {
            stream.Position = 0;
            var header = new byte[MaxHeaderLength];
            var read = ReadUpTo(stream, header, header.Length);
            var isContainer = read >= _containerSignature.Length && header.AsSpan(0, _containerSignature.Length).SequenceEqual(_containerSignature);

            if (!isContainer)
            {
                ReadCodestreamHeader(directory, header.AsSpan(0, read));
                return directories;
            }

            // The codestream header may be split over several partial codestream boxes, so the start of the codestream is collected from all of them.
            var codestream = new byte[MaxHeaderLength];
            var codestreamLength = 0;
            foreach (var (type, start, length) in ReadBoxes(stream))
            {
                if (codestreamLength >= codestream.Length || type is not ("jxlc" or "jxlp"))
                    continue;

                // A partial codestream box starts with a 4 byte index, which is followed by the codestream.
                var skip = type == "jxlp" ? 4 : 0;
                if (length > skip)
                {
                    stream.Position = start + skip;
                    var wanted = (int)Math.Min(codestream.Length - codestreamLength, length - skip);
                    var buffer = new byte[wanted];
                    var count = ReadUpTo(stream, buffer, wanted);
                    buffer.AsSpan(0, count).CopyTo(codestream.AsSpan(codestreamLength));
                    codestreamLength += count;
                }
            }

            ReadCodestreamHeader(directory, codestream.AsSpan(0, codestreamLength));

            var budget = new Budget();

            foreach (var data in ReadMetadataBoxes(stream, "Exif", budget))
            {
                // The box starts with the offset from the end of the offset field to the TIFF header.
                if (data.Length < 4)
                    continue;
                var tiffStart = 4L + BinaryPrimitives.ReadUInt32BigEndian(data);
                if (tiffStart < data.Length)
                {
                    directories.AddRange(TiffMetadataReader.ReadMetadata(new MemoryStream(data, (int)tiffStart, data.Length - (int)tiffStart)));
                    break;
                }
            }

            foreach (var data in ReadMetadataBoxes(stream, "xml ", budget))
                directories.Add(new XmpReader().Extract(data));
        }
        catch (Exception ex) when (StreamHelper.IsCorruption(ex) || ex is TiffProcessingException or ImageProcessingException)
        {
            directory.AddError("Unable to read the JPEG XL file: " + ex.Message);
        }

        return directories;
    }

    private static int ReadUpTo(Stream stream, byte[] buffer, int total)
    {
        var count = 0;
        while (count < total)
        {
            var read = stream.Read(buffer, count, total - count);
            if (read <= 0)
                break;
            count += read;
        }
        return count;
    }

    // The boxes of the container as type, start of the data and length of the data.
    private static IEnumerable<(string Type, long Start, long Length)> ReadBoxes(Stream stream)
    {
        var end = stream.Length;
        long position = 0;
        var boxHeader = new byte[16];
        for (var i = 0; i < MaxBoxes && position + 8 <= end; i++)
        {
            stream.Position = position;
            stream.ReadFully(boxHeader, 0, 8);
            long size = BinaryPrimitives.ReadUInt32BigEndian(boxHeader);
            var type = Encoding.ASCII.GetString(boxHeader, 4, 4);
            long headerLength = 8;
            if (size == 0)
            {
                size = end - position;
            }
            else if (size == 1)
            {
                stream.ReadFully(boxHeader, 8, 8);
                size = (long)Math.Min(BinaryPrimitives.ReadUInt64BigEndian(boxHeader.AsSpan(8)), long.MaxValue);
                headerLength = 16;
            }

            if (size < headerLength)
                yield break;

            var dataStart = position + headerLength;
            yield return (type, dataStart, Math.Min(position + size, end) - dataStart);
            position += size;
        }
    }

    // The number of bytes of metadata that may still be read from the file.
    private sealed class Budget
    {
        public long Remaining { get; set; } = MaxMetadataLength;
    }

    // The content of the boxes of the type, decompressing brob boxes where possible. Boxes are read when requested and count against the budget.
    private static IEnumerable<byte[]> ReadMetadataBoxes(Stream stream, string type, Budget budget)
    {
        foreach (var (boxType, start, length) in ReadBoxes(stream))
        {
            if (boxType != type && boxType != "brob")
                continue;

            if (length > budget.Remaining)
                continue;

            var data = stream.ReadBytesAt(start, length);
            budget.Remaining -= length;

            if (boxType == "brob")
            {
                if (length < 4 || Encoding.ASCII.GetString(data, 0, 4) != type)
                    continue;

                var decompressed = Decompress(data, 4, budget.Remaining);
                if (decompressed is null)
                    continue;
                budget.Remaining -= decompressed.Length;
                data = decompressed;
            }

            yield return data;
        }
    }

    // Returns null for data that is not valid Brotli or expands to more than the maximum length.
    private static byte[]? Decompress(byte[] compressed, int offset, long maxLength)
    {
#if NET
        try
        {
            using var input = new System.IO.Compression.BrotliStream(new MemoryStream(compressed, offset, compressed.Length - offset), System.IO.Compression.CompressionMode.Decompress);
            using var output = new MemoryStream();
            var buffer = new byte[81920];
            int read;
            while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
            {
                if (output.Length + read > maxLength)
                    return null;
                output.Write(buffer, 0, read);
            }

            return output.ToArray();
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or InvalidOperationException)
        {
            return null;
        }
#else
        return null;
#endif
    }

    private static void ReadCodestreamHeader(JxlDirectory directory, ReadOnlySpan<byte> codestream)
    {
        if (!codestream.StartsWith(_codestreamSignature) || !TryReadHeader(codestream.Slice(_codestreamSignature.Length), out var width, out var height, out var orientation))
            return;

        if (width is > 0 and < int.MaxValue && height is > 0 and < int.MaxValue)
        {
            directory.Set(JxlDirectory.TagImageWidth, (int)width);
            directory.Set(JxlDirectory.TagImageHeight, (int)height);
        }

        directory.Set(JxlDirectory.TagOrientation, orientation);
    }

    // Reads the size header and the start of the image metadata of the codestream (after the signature).
    private static bool TryReadHeader(ReadOnlySpan<byte> data, out long width, out long height, out int orientation)
    {
        var bits = new BitReader(data);
        var small = bits.Read(1) == 1;
        height = small ? (bits.Read(5) + 1) * 8 : bits.Read(SizeBits(bits.Read(2))) + 1;
        var ratio = (int)bits.Read(3);
        if (ratio == 0)
        {
            width = small ? (bits.Read(5) + 1) * 8 : bits.Read(SizeBits(bits.Read(2))) + 1;
        }
        else
        {
            var (numerator, denominator) = _ratios[ratio - 1];
            width = height * numerator / denominator;
        }

        // Image metadata: all_default, then extra_fields, which holds the orientation (minus one).
        orientation = 1;
        var allDefault = bits.Read(1) == 1;
        if (!allDefault && bits.Read(1) == 1)
            orientation = (int)bits.Read(3) + 1;

        return !bits.Overrun;
    }

    private static int SizeBits(long selector) => selector switch { 0 => 9, 1 => 13, 2 => 18, _ => 30 };

    // Reads bits starting with the least significant bit of each byte.
    private ref struct BitReader(ReadOnlySpan<byte> data)
    {
        private readonly ReadOnlySpan<byte> _data = data;
        private int _position;

        public bool Overrun { get; private set; }

        public long Read(int count)
        {
            long value = 0;
            for (var i = 0; i < count; i++, _position++)
            {
                var index = _position >> 3;
                if (index >= _data.Length)
                {
                    Overrun = true;
                    return 0;
                }

                value |= (long)((_data[index] >> (_position & 7)) & 1) << i;
            }

            return value;
        }
    }
}
