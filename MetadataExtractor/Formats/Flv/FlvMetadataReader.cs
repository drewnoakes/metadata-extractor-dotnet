// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using System.Buffers.Binary;
using System.Text;
using MetadataExtractor.Util;

namespace MetadataExtractor.Formats.Flv;

/// <summary>Reads the frame size from the <c>onMetaData</c> script tag of Flash video files.</summary>
public static class FlvMetadataReader
{
    private const int MaxScriptSize = 1024 * 1024;
    private const int MaxTags = 20;

    /// <exception cref="IOException"/>
    public static IReadOnlyList<Directory> ReadMetadata(Stream stream)
    {
        var directory = new FlvDirectory();

        try
        {
            var header = new byte[9];
            stream.ReadFully(header, 0, header.Length);
            long position = BinaryPrimitives.ReadUInt32BigEndian(header.AsSpan(5)) + 4; // header size, then the first previous tag size

            var tagHeader = new byte[11];
            for (var i = 0; i < MaxTags && position + 11 <= stream.Length; i++)
            {
                stream.Position = position;
                stream.ReadFully(tagHeader, 0, tagHeader.Length);
                var type = tagHeader[0];
                var size = (tagHeader[1] << 16) | (tagHeader[2] << 8) | tagHeader[3];
                if (type == 18 && size <= MaxScriptSize && position + 11 + size <= stream.Length)
                {
                    var data = new byte[size];
                    stream.ReadFully(data, 0, size);
                    var properties = ReadScriptData(data);
                    if (ToInt(properties, "width") is { } width && ToInt(properties, "height") is { } height)
                    {
                        directory.Set(FlvDirectory.TagImageWidth, width);
                        directory.Set(FlvDirectory.TagImageHeight, height);
                        break;
                    }
                }

                position += 11L + size + 4;
            }
        }
        catch (Exception ex) when (StreamHelper.IsCorruption(ex))
        {
            directory.AddError("Unable to read the FLV script data: " + ex.Message);
        }

        return [directory];
    }

    private static int? ToInt(Dictionary<string, object?> properties, string key)
        => properties.TryGetValue(key, out var value) && value is double d and > 0 and < int.MaxValue ? (int)d : null;

    // The script data is the string "onMetaData" followed by an ECMA array or object (AMF0).
    private static Dictionary<string, object?> ReadScriptData(byte[] data)
    {
        var result = new Dictionary<string, object?>();
        var pos = 0;
        if (ReadValue(data, ref pos, 0) is not "onMetaData" || pos >= data.Length)
            return result;

        var marker = data[pos++];
        if (marker == 8)
            pos += 4; // approximate number of entries
        else if (marker != 3)
            return result;

        while (pos + 2 <= data.Length)
        {
            int nameLength = BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(pos));
            pos += 2;
            if (nameLength == 0 || pos + nameLength > data.Length)
                break;

            var name = Encoding.UTF8.GetString(data, pos, nameLength);
            pos += nameLength;
            result[name] = ReadValue(data, ref pos, 0);
        }

        return result;
    }

    // Reads an AMF0 value. Numbers are returned as double, strings as string and everything else as null.
    private static object? ReadValue(byte[] data, ref int pos, int depth)
    {
        if (pos >= data.Length || depth > 8)
        {
            pos = data.Length;
            return null;
        }

        var type = data[pos++];
        switch (type)
        {
            case 0: // number
            {
                if (pos + 8 > data.Length)
                    break;
                var bits = BinaryPrimitives.ReadInt64BigEndian(data.AsSpan(pos));
                pos += 8;
                return BitConverter.Int64BitsToDouble(bits);
            }
            case 1: // boolean
                pos += 1;
                return null;
            case 2: // string
            case 12: // long string
            {
                var lengthSize = type == 2 ? 2 : 4;
                if (pos + lengthSize > data.Length)
                    break;
                long length = lengthSize == 2 ? BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(pos)) : BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(pos));
                pos += lengthSize;
                if (pos + length > data.Length)
                    break;
                var text = Encoding.UTF8.GetString(data, pos, (int)length);
                pos += (int)length;
                return text;
            }
            case 3: // object
            case 8: // ECMA array
                if (type == 8)
                    pos += 4;
                while (pos + 2 <= data.Length)
                {
                    int nameLength = BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(pos));
                    pos += 2 + nameLength;
                    if (nameLength == 0)
                    {
                        pos++; // object end marker
                        return null;
                    }
                    ReadValue(data, ref pos, depth + 1);
                }
                break;
            case 10: // strict array
            {
                if (pos + 4 > data.Length)
                    break;
                var count = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(pos));
                pos += 4;
                for (uint i = 0; i < count && pos < data.Length; i++)
                    ReadValue(data, ref pos, depth + 1);
                return null;
            }
            case 11: // date
                pos += 10;
                return null;
            case 5: // null
            case 6: // undefined
                return null;
        }

        pos = data.Length; // unknown or truncated value, stop reading
        return null;
    }
}
