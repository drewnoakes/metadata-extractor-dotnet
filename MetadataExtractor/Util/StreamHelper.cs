// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using System.Text;

namespace MetadataExtractor.Util;

/// <summary>Helpers for the readers of simple container formats that work directly on a seekable stream.</summary>
internal static class StreamHelper
{
    public static readonly Encoding Latin1 = Encoding.GetEncoding(28591);

    /// <exception cref="EndOfStreamException"/>
    public static void ReadFully(this Stream stream, byte[] buffer, int offset, int count)
    {
        while (count > 0)
        {
            var read = stream.Read(buffer, offset, count);
            if (read <= 0)
                throw new EndOfStreamException();
            offset += read;
            count -= read;
        }
    }

    /// <exception cref="EndOfStreamException"/>
    public static byte[] ReadBytesAt(this Stream stream, long position, long length)
    {
        if (position < 0 || length < 0 || position + length > stream.Length)
            throw new EndOfStreamException();
        var bytes = new byte[length];
        stream.Position = position;
        stream.ReadFully(bytes, 0, bytes.Length);
        return bytes;
    }

    /// <summary>The exceptions that mean a file is cut off or damaged, as opposed to a failure of the stream itself.</summary>
    public static bool IsCorruption(Exception ex)
        => ex is EndOfStreamException or ArgumentException or OverflowException or FormatException or InvalidDataException or IndexOutOfRangeException;
}
