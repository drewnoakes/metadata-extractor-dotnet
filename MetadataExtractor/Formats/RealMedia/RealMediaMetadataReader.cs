// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using System.Buffers.Binary;
using MetadataExtractor.Util;

namespace MetadataExtractor.Formats.RealMedia;

/// <summary>Reads title, author, copyright and comment from the <c>CONT</c> chunk of RealMedia files (rm, rmvb).</summary>
public static class RealMediaMetadataReader
{
    private const int MaxChunks = 100;
    private const int MaxChunkSize = 64 * 1024;

    /// <exception cref="IOException"/>
    public static IReadOnlyList<Directory> ReadMetadata(Stream stream)
    {
        var directory = new RealMediaDirectory();

        try
        {
            var header = new byte[8];
            long position = 0;
            for (var i = 0; i < MaxChunks && position + 8 <= stream.Length; i++)
            {
                stream.Position = position;
                stream.ReadFully(header, 0, header.Length);
                var id = System.Text.Encoding.ASCII.GetString(header, 0, 4);
                var size = BinaryPrimitives.ReadUInt32BigEndian(header.AsSpan(4));
                if (size < 8 || id == "DATA")
                    break;

                if (id == "CONT" && size - 8 <= MaxChunkSize && position + size <= stream.Length)
                {
                    var data = new byte[size - 8];
                    stream.ReadFully(data, 0, data.Length);
                    ReadContent(directory, data);
                    break;
                }

                position += size;
            }
        }
        catch (Exception ex) when (StreamHelper.IsCorruption(ex))
        {
            directory.AddError("Unable to read the RealMedia content description: " + ex.Message);
        }

        return [directory];
    }

    // Object version (2), then title, author, copyright and comment, each with a 2 byte length.
    private static void ReadContent(RealMediaDirectory directory, byte[] data)
    {
        int[] tags = [RealMediaDirectory.TagTitle, RealMediaDirectory.TagAuthor, RealMediaDirectory.TagCopyright, RealMediaDirectory.TagComment];
        var pos = 2;
        foreach (var tag in tags)
        {
            if (pos + 2 > data.Length)
                return;

            int length = BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(pos));
            pos += 2;
            if (pos + length > data.Length)
                return;

            var text = StreamHelper.Latin1.GetString(data, pos, length);
            if (text.Length != 0)
                directory.Set(tag, text);
            pos += length;
        }
    }
}
