// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using System.Buffers.Binary;
using System.Text;
using MetadataExtractor.Util;

namespace MetadataExtractor.Formats.Asf;

/// <summary>Reads the creation date, title, author, copyright and description, and the size of the first video stream from the header object of ASF files (wmv, wma, asf).</summary>
public static class AsfMetadataReader
{
    private const int MaxHeaderSize = 8 * 1024 * 1024;
    private static readonly DateTime _fileTimeEpoch = new(1601, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private const double UnixEpochSeconds = 11644473600; // 1601-01-01 to 1970-01-01

    private static readonly byte[] _filePropertiesGuid = [0xA1, 0xDC, 0xAB, 0x8C, 0x47, 0xA9, 0xCF, 0x11, 0x8E, 0xE4, 0x00, 0xC0, 0x0C, 0x20, 0x53, 0x65];
    private static readonly byte[] _contentDescriptionGuid = [0x33, 0x26, 0xB2, 0x75, 0x8E, 0x66, 0xCF, 0x11, 0xA6, 0xD9, 0x00, 0xAA, 0x00, 0x62, 0xCE, 0x6C];
    private static readonly byte[] _streamPropertiesGuid = [0x91, 0x07, 0xDC, 0xB7, 0xB7, 0xA9, 0xCF, 0x11, 0x8E, 0xE6, 0x00, 0xC0, 0x0C, 0x20, 0x53, 0x65];
    private static readonly byte[] _videoStreamGuid = [0xC0, 0xEF, 0x19, 0xBC, 0x4D, 0x5B, 0xCF, 0x11, 0xA8, 0xFD, 0x00, 0x80, 0x5F, 0x5C, 0x44, 0x2B];

    /// <exception cref="IOException"/>
    public static IReadOnlyList<Directory> ReadMetadata(Stream stream)
    {
        var directory = new AsfDirectory();

        try
        {
            var preamble = new byte[24];
            stream.ReadFully(preamble, 0, preamble.Length);
            var declared = BinaryPrimitives.ReadInt64LittleEndian(preamble.AsSpan(16));
            var length = (int)Math.Min(Math.Min(declared, stream.Length), MaxHeaderSize);
            if (length < 30)
                return [directory];

            var data = stream.ReadBytesAt(0, length);

            var pos = 30; // object header (24), object count (4), reserved (2)
            var hasVideo = false;
            while (pos + 24 <= length)
            {
                var size = BinaryPrimitives.ReadInt64LittleEndian(data.AsSpan(pos + 16));
                if (size < 24 || pos + size > length)
                    break;

                var guid = data.AsSpan(pos, 16);
                var body = data.AsSpan(pos + 24, (int)size - 24);
                if (guid.SequenceEqual(_filePropertiesGuid) && body.Length >= 32)
                {
                    // File id (16), file size (8), then the creation date as 100 ns ticks since 1601.
                    if (FromFileTime(BinaryPrimitives.ReadInt64LittleEndian(body.Slice(24))) is { } created)
                        directory.Set(AsfDirectory.TagCreationDate, new DateTimeOffset(created, TimeSpan.Zero));
                }
                else if (guid.SequenceEqual(_contentDescriptionGuid) && body.Length >= 10)
                {
                    ReadContentDescription(directory, body);
                }
                else if (!hasVideo && guid.SequenceEqual(_streamPropertiesGuid) && body.Length >= 62 && body.Slice(0, 16).SequenceEqual(_videoStreamGuid))
                {
                    // Type specific data starts at 54 and begins with the encoded image width and height.
                    hasVideo = true;
                    directory.Set(AsfDirectory.TagImageWidth, (int)BinaryPrimitives.ReadUInt32LittleEndian(body.Slice(54)));
                    directory.Set(AsfDirectory.TagImageHeight, (int)BinaryPrimitives.ReadUInt32LittleEndian(body.Slice(58)));
                }

                pos += (int)size;
            }
        }
        catch (Exception ex) when (StreamHelper.IsCorruption(ex))
        {
            directory.AddError("Unable to read the ASF header: " + ex.Message);
        }

        return [directory];
    }

    // Converts the 100 ns ticks since 1601 like ExifTool: to Unix time, rounded to whole seconds (half to even).
    // Files that were never dated store the Unix epoch, which is left out.
    private static DateTime? FromFileTime(long ticks)
    {
        if (ticks <= 0 || ticks >= (DateTime.MaxValue - _fileTimeEpoch).Ticks)
            return null;

        var unix = ticks / 1e7 - UnixEpochSeconds;
        if (unix == 0)
            return null;

        var whole = Math.Floor(unix);
        var seconds = whole + Math.Round(unix - whole, MidpointRounding.ToEven);
        return new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(seconds);
    }

    // Five UTF-16 strings (title, author, copyright, description, rating) preceded by their byte lengths.
    private static void ReadContentDescription(AsfDirectory directory, ReadOnlySpan<byte> body)
    {
        int[] tags = [AsfDirectory.TagTitle, AsfDirectory.TagAuthor, AsfDirectory.TagCopyright, AsfDirectory.TagDescription];
        var offset = 10;
        for (var i = 0; i < 5; i++)
        {
            int length = BinaryPrimitives.ReadUInt16LittleEndian(body.Slice(i * 2));
            if (offset + length > body.Length)
                break;

            if (i < 4)
            {
                var text = Encoding.Unicode.GetString(body.Slice(offset, length).ToArray()).TrimEnd('\0');
                if (text.Length != 0)
                    directory.Set(tags[i], text);
            }

            offset += length;
        }
    }
}
