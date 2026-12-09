// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using System.Buffers.Binary;
using System.Text;
using MetadataExtractor.Formats.Tiff;
using MetadataExtractor.Util;

namespace MetadataExtractor.Formats.Jpeg2000;

/// <summary>Reads JPEG 2000 (jp2) files and raw codestreams (j2c, jpc).</summary>
/// <remarks>Reads the image size, the comment of codestreams and the Exif block of jp2 files.</remarks>
public static class Jpeg2000MetadataReader
{
    private const int MaxBoxes = 50;
    private const int MaxComments = 20;
    private const int MaxExifLength = 16 * 1024 * 1024;
    private const ushort StartOfTile = 0xFF90;
    private const ushort CommentMarker = 0xFF64;
    private static readonly byte[] _codestreamSignature = [0xFF, 0x4F, 0xFF, 0x51];
    private static readonly byte[] _exifUuid = Encoding.ASCII.GetBytes("JpgTiffExif->JP2");

    /// <exception cref="IOException"/>
    public static IReadOnlyList<Directory> ReadMetadata(Stream stream)
    {
        var directory = new Jpeg2000Directory();
        var directories = new List<Directory> { directory };

        try
        {
            stream.Position = 0;
            var header = new byte[4];
            stream.ReadFully(header, 0, header.Length);
            if (header.AsSpan().SequenceEqual(_codestreamSignature))
            {
                // SIZ marker segment: marker (already read), Lsiz(2), Rsiz(2), Xsiz(4), Ysiz(4), XOsiz(4), YOsiz(4)
                var siz = new byte[2 + 2 + 16];
                stream.ReadFully(siz, 0, siz.Length);
                var width = (long)BinaryPrimitives.ReadUInt32BigEndian(siz.AsSpan(4)) - BinaryPrimitives.ReadUInt32BigEndian(siz.AsSpan(12));
                var height = (long)BinaryPrimitives.ReadUInt32BigEndian(siz.AsSpan(8)) - BinaryPrimitives.ReadUInt32BigEndian(siz.AsSpan(16));
                SetSize(directory, width, height);
                stream.Seek(Math.Max(0, BinaryPrimitives.ReadUInt16BigEndian(siz) - siz.Length), SeekOrigin.Current);
                ReadComments(stream, directory);
                return directories;
            }

            // JP2 box structure: the size is in the JP2 Header box > Image Header box ("ihdr": height, width).
            var end = stream.Length;
            long position = 0;
            var sizeFound = false;
            for (var i = 0; i < MaxBoxes && position + 8 <= end; i++)
            {
                var (type, size, headerSize) = ReadBoxHeader(stream, position, end);
                if (size < headerSize)
                    break;

                if (type == "jp2h" && !sizeFound)
                {
                    sizeFound = true;
                    ReadHeaderBox(stream, position + headerSize, Math.Min(position + size, end), directory);
                }
                else if (type == "uuid")
                {
                    var length = Math.Min(position + size, end) - position - headerSize;
                    if (length > _exifUuid.Length && length <= MaxExifLength)
                    {
                        var payload = stream.ReadBytesAt(position + headerSize, length);
                        if (payload.AsSpan(0, _exifUuid.Length).SequenceEqual(_exifUuid))
                        {
                            var start = _exifUuid.Length;
                            if (payload.Length >= start + 6 && payload[start] == 'E' && payload[start + 1] == 'x' && payload[start + 2] == 'i' && payload[start + 3] == 'f' && payload[start + 4] == 0 && payload[start + 5] == 0)
                                start += 6;
                            directories.AddRange(TiffMetadataReader.ReadMetadata(new MemoryStream(payload, start, payload.Length - start)));
                            break;
                        }
                    }
                }

                position += size;
            }
        }
        catch (Exception ex) when (StreamHelper.IsCorruption(ex) || ex is TiffProcessingException or ImageProcessingException)
        {
            directory.AddError("Unable to read the JPEG 2000 file: " + ex.Message);
        }

        return directories;
    }

    private static (string Type, long Size, int HeaderSize) ReadBoxHeader(Stream stream, long position, long end)
    {
        var boxHeader = new byte[16];
        stream.Position = position;
        stream.ReadFully(boxHeader, 0, 8);
        long size = BinaryPrimitives.ReadUInt32BigEndian(boxHeader);
        var type = Encoding.ASCII.GetString(boxHeader, 4, 4);
        var headerSize = 8;
        if (size == 0)
        {
            size = end - position;
        }
        else if (size == 1)
        {
            stream.ReadFully(boxHeader, 8, 8);
            size = (long)Math.Min(BinaryPrimitives.ReadUInt64BigEndian(boxHeader.AsSpan(8)), long.MaxValue);
            headerSize = 16;
        }

        return (type, size, headerSize);
    }

    private static void ReadHeaderBox(Stream stream, long position, long end, Jpeg2000Directory directory)
    {
        var boxHeader = new byte[8];
        while (position + 8 <= end)
        {
            stream.Position = position;
            stream.ReadFully(boxHeader, 0, 8);
            long size = BinaryPrimitives.ReadUInt32BigEndian(boxHeader);
            if (size < 8)
                return;

            if (Encoding.ASCII.GetString(boxHeader, 4, 4) == "ihdr" && size >= 8 + 8)
            {
                var dimensions = new byte[8];
                stream.ReadFully(dimensions, 0, 8);
                SetSize(directory, BinaryPrimitives.ReadUInt32BigEndian(dimensions.AsSpan(4)), BinaryPrimitives.ReadUInt32BigEndian(dimensions));
                return;
            }

            position += size;
        }
    }

    private static void SetSize(Jpeg2000Directory directory, long width, long height)
    {
        if (width is > 0 and < int.MaxValue && height is > 0 and < int.MaxValue)
        {
            directory.Set(Jpeg2000Directory.TagImageWidth, (int)width);
            directory.Set(Jpeg2000Directory.TagImageHeight, (int)height);
        }
    }

    // COM marker segments of the main header: marker, Lcom (includes itself), Rcom (1 = Latin text), the text.
    private static void ReadComments(Stream stream, Jpeg2000Directory directory)
    {
        var segmentHeader = new byte[4];
        for (var i = 0; i < MaxComments * 10; i++)
        {
            // Stream.Read may return fewer bytes than requested before the end, so check the remaining length separately.
            if (stream.Length - stream.Position < segmentHeader.Length)
                return;

            stream.ReadFully(segmentHeader, 0, segmentHeader.Length);

            var marker = BinaryPrimitives.ReadUInt16BigEndian(segmentHeader);
            var length = BinaryPrimitives.ReadUInt16BigEndian(segmentHeader.AsSpan(2)) - 2;
            if (marker == StartOfTile || marker < 0xFF30 || (marker > 0xFF3F && length < 0))
                return;

            // Markers 0xFF30..0xFF3F have no segment.
            if (marker <= 0xFF3F)
            {
                stream.Seek(-2, SeekOrigin.Current);
                continue;
            }

            if (marker == CommentMarker && length > 2)
            {
                var comment = new byte[length];
                stream.ReadFully(comment, 0, length);
                var text = StreamHelper.Latin1.GetString(comment, 2, length - 2).TrimEnd('\0');
                if (text.Length != 0 && !directory.ContainsTag(Jpeg2000Directory.TagComment))
                    directory.Set(Jpeg2000Directory.TagComment, text);
            }
            else
            {
                stream.Seek(length, SeekOrigin.Current);
            }
        }
    }
}
