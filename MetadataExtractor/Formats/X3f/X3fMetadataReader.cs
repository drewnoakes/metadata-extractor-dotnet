// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using System.Buffers.Binary;
using System.Globalization;
using System.Text;
using MetadataExtractor.Formats.Jpeg;
using MetadataExtractor.Util;

namespace MetadataExtractor.Formats.X3f;

/// <summary>Reads Sigma and Foveon raw files (X3F, "FOVb").</summary>
/// <remarks>
/// Reads the header (unique id, image size), the properties section (make, model, serial number, date, firmware)
/// and the Exif data of the embedded JPEG, like ExifTool does.
/// </remarks>
public static class X3fMetadataReader
{
    private const int ImageSectionHeaderSize = 28;
    private const int MaxDirectoryEntries = 100;
    private const int MaxExifBytes = 4 * 1024 * 1024;
    private const int MaxPropertiesBytes = 1024 * 1024;
    private const int MaxProperties = 1000;

    /// <exception cref="IOException"/>
    public static IReadOnlyList<Directory> ReadMetadata(Stream stream)
    {
        var directory = new X3fDirectory();
        var directories = new List<Directory> { directory };

        try
        {
            var header = new byte[52];
            stream.Position = 0;
            var length = 0;
            while (length < header.Length)
            {
                var read = stream.Read(header, length, header.Length - length);
                if (read <= 0)
                    break;
                length += read;
            }

            if (length < 40 || Encoding.ASCII.GetString(header, 0, 4) != "FOVb")
                return directories;

            var version = BinaryPrimitives.ReadUInt32LittleEndian(header.AsSpan(4));
            if (version < 0x00040000)
            {
                var id = new StringBuilder();
                for (var i = 8; i < 24; i++)
                    id.Append(header[i].ToString("x2", CultureInfo.InvariantCulture));
                directory.Set(X3fDirectory.TagImageUniqueId, id.ToString());
            }

            // Version 4 has a longer header with the size further on.
            var sizeOffset = version >= 0x00040000 ? 40 : 28;
            if (length >= sizeOffset + 8)
            {
                var width = BinaryPrimitives.ReadUInt32LittleEndian(header.AsSpan(sizeOffset));
                var height = BinaryPrimitives.ReadUInt32LittleEndian(header.AsSpan(sizeOffset + 4));
                if (width is > 0 and < int.MaxValue && height is > 0 and < int.MaxValue)
                {
                    directory.Set(X3fDirectory.TagImageWidth, (int)width);
                    directory.Set(X3fDirectory.TagImageHeight, (int)height);
                }
            }

            foreach (var (offset, size, type) in ReadDirectory(stream))
            {
                if (type == "PROP")
                    ReadProperties(stream, offset, size, directory);
                else if (type is "IMAG" or "IMA2")
                    directories.AddRange(ReadEmbeddedJpegExif(stream, offset, size));
            }
        }
        catch (Exception ex) when (StreamHelper.IsCorruption(ex))
        {
            directory.AddError("Unable to read the X3F file: " + ex.Message);
        }

        return directories;
    }

    private static List<(long Offset, long Size, string Type)> ReadDirectory(Stream stream)
    {
        var entries = new List<(long, long, string)>();
        if (stream.Length < 24)
            return entries;

        var buffer = new byte[12];
        stream.Position = stream.Length - 4;
        stream.ReadFully(buffer, 0, 4);
        long position = BinaryPrimitives.ReadUInt32LittleEndian(buffer);
        if (position + 12 > stream.Length)
            return entries;

        stream.Position = position;
        stream.ReadFully(buffer, 0, 12);
        if (Encoding.ASCII.GetString(buffer, 0, 4) != "SECd")
            return entries;

        var count = (int)Math.Min(BinaryPrimitives.ReadUInt32LittleEndian(buffer.AsSpan(8)), MaxDirectoryEntries);
        for (var i = 0; i < count; i++)
        {
            if (stream.Position + 12 > stream.Length)
                break;

            stream.ReadFully(buffer, 0, 12);
            long offset = BinaryPrimitives.ReadUInt32LittleEndian(buffer);
            long size = BinaryPrimitives.ReadUInt32LittleEndian(buffer.AsSpan(4));
            if (offset + size <= stream.Length)
                entries.Add((offset, size, Encoding.ASCII.GetString(buffer, 8, 4)));
        }

        return entries;
    }

    private static void ReadProperties(Stream stream, long offset, long size, X3fDirectory directory)
    {
        if (size < 24 || size > MaxPropertiesBytes)
            return;

        var data = stream.ReadBytesAt(offset, size);
        if (Encoding.ASCII.GetString(data, 0, 4) != "SECp" || BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(12)) != 0)
            return;

        long entries = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(8));
        long characters = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(20));
        var charactersStart = 24 + 8 * entries;
        if (entries > MaxProperties || charactersStart + 2 * characters > size)
            return;

        for (var i = 0; i < entries; i++)
        {
            long namePosition = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(24 + i * 8));
            long valuePosition = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(28 + i * 8));
            if (namePosition >= characters || valuePosition >= characters)
                return;

            SetProperty(directory,
                ReadString(data, charactersStart, characters, namePosition),
                ReadString(data, charactersStart, characters, valuePosition));
        }
    }

    private static void SetProperty(X3fDirectory directory, string name, string value)
    {
        if (value.Length == 0)
            return;

        switch (name)
        {
            case "CAMMANUF":
                directory.Set(X3fDirectory.TagMake, value);
                break;
            case "CAMMODEL":
                directory.Set(X3fDirectory.TagModel, value);
                break;
            case "CAMSERIAL":
                directory.Set(X3fDirectory.TagSerialNumber, value);
                break;
            case "FIRMVERS":
                directory.Set(X3fDirectory.TagFirmwareVersion, value);
                break;
            case "TIME" when long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var seconds) && seconds is > 0 and < 253402300799:
                directory.Set(X3fDirectory.TagDateTimeOriginal, new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(seconds));
                break;
        }
    }

    private static string ReadString(byte[] data, long charactersStart, long characters, long position)
    {
        var end = position;
        while (end < characters && BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan((int)(charactersStart + 2 * end))) != 0)
            end++;

        return Encoding.Unicode.GetString(data, (int)(charactersStart + 2 * position), (int)(2 * (end - position)));
    }

    // The Exif data of an embedded JPEG image (all models but the SD9 and SD10 have one).
    // The size of the JPEG itself is the size of the preview, not of the image, so its directory is left out.
    private static IEnumerable<Directory> ReadEmbeddedJpegExif(Stream stream, long offset, long size)
    {
        if (size <= ImageSectionHeaderSize + 2)
            return [];

        var sectionHeader = stream.ReadBytesAt(offset, ImageSectionHeaderSize);
        if (Encoding.ASCII.GetString(sectionHeader, 0, 3) != "SEC")
            return [];

        var data = stream.ReadBytesAt(offset + ImageSectionHeaderSize, Math.Min(size - ImageSectionHeaderSize, MaxExifBytes));
        if (data[0] != 0xFF || data[1] != 0xD8)
            return [];

        try
        {
            return JpegMetadataReader.ReadMetadata(new MemoryStream(data)).Where(d => d is not JpegDirectory).ToList();
        }
        catch (Exception ex) when (ex is ImageProcessingException or MetadataException or NotSupportedException or OverflowException or ArgumentException or IndexOutOfRangeException or EndOfStreamException)
        {
            // The JPEG is cut off, no Exif data.
            return [];
        }
    }
}
