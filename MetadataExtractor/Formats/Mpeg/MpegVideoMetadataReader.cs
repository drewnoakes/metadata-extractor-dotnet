// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MetadataExtractor.Formats.Mpeg;

/// <summary>Reads the frame size from the first valid video sequence header of MPEG-1 and MPEG-2 streams (mpg, mpeg, vob, m2v).</summary>
/// <remarks>Like ExifTool, only the first 256 KiB are searched.</remarks>
public static class MpegVideoMetadataReader
{
    private const int MaxScanSize = 65536 * 4;

    /// <exception cref="IOException"/>
    public static IReadOnlyList<Directory> ReadMetadata(Stream stream)
    {
        var directory = new MpegVideoDirectory();

        var buffer = new byte[MaxScanSize];
        var length = 0;
        while (length < buffer.Length)
        {
            var read = stream.Read(buffer, length, buffer.Length - length);
            if (read <= 0)
                break;
            length += read;
        }

        var offset = 0;
        while (offset + 8 <= length)
        {
            var index = IndexOfSequenceHeader(buffer, offset, length);
            if (index < 0 || index + 8 > length)
                break;

            offset = index + 4;
            var word = (uint)(buffer[offset] << 24 | buffer[offset + 1] << 16 | buffer[offset + 2] << 8 | buffer[offset + 3]);
            var aspectRatio = (word >> 4) & 0xF;
            var frameRate = word & 0xF;
            if (aspectRatio is 0 or 0xF || frameRate is 0 or > 8)
                continue; // not a sequence header

            directory.Set(MpegVideoDirectory.TagImageWidth, (int)(word >> 20));
            directory.Set(MpegVideoDirectory.TagImageHeight, (int)((word >> 8) & 0xFFF));
            break;
        }

        return [directory];
    }

    private static int IndexOfSequenceHeader(byte[] data, int start, int end)
    {
        for (var i = start; i + 4 <= end; i++)
        {
            if (data[i] == 0 && data[i + 1] == 0 && data[i + 2] == 1 && data[i + 3] == 0xB3)
                return i;
        }
        return -1;
    }
}
