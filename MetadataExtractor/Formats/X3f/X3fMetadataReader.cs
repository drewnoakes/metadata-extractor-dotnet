// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using System.Buffers.Binary;
using System.Globalization;
using System.Text;
using MetadataExtractor.Formats.Exif;
using MetadataExtractor.Formats.Jpeg;
using MetadataExtractor.IO;
using MetadataExtractor.Util;

namespace MetadataExtractor.Formats.X3f;

/// <summary>Reads Sigma and Foveon raw files (X3F, "FOVb").</summary>
/// <remarks>
/// Reads the header (unique id, image size, rotation, white balance and the extended adjustments of versions 2.1 and later),
/// the properties section (camera, exposure and lens settings), where the embedded JPEG images are, and the Exif data of the one that has it, like ExifTool does.
/// </remarks>
public static class X3fMetadataReader
{
    private const int ImageSectionHeaderSize = 28;
    private const int MaxDirectoryEntries = 100;
    private static readonly byte[] _jpegImageHeader = [(byte)'S', (byte)'E', (byte)'C', (byte)'i', 0, 0, 2, 0, 2, 0, 0, 0, 0x12, 0, 0, 0];
    private const int MaxPropertiesBytes = 1024 * 1024;
    private const int MaxProperties = 1000;
    private const long MaxTotalPropertiesBytes = 32L * 1024 * 1024;

    // The JPEG directory is left out, because the size of the JPEG is the size of the preview, not of the image
    private static readonly IReadOnlyList<IJpegSegmentMetadataReader> _jpegReaders = JpegMetadataReader.AllReaders.Where(r => r is not JpegReader).ToList();
    private static readonly HashSet<JpegSegmentType> _jpegSegmentTypes = new(_jpegReaders.SelectMany(r => r.SegmentTypes));

    /// <exception cref="IOException"/>
    /// <exception cref="ArgumentException">Stream does not support seeking.</exception>
    public static IReadOnlyList<Directory> ReadMetadata(Stream stream)
    {
        if (!stream.CanSeek)
            throw new ArgumentException("Must support seek", nameof(stream));

        var directory = new X3fDirectory();
        var directories = new List<Directory> { directory };

        try
        {
            var reader = new SequentialStreamReader(stream, isMotorolaByteOrder: false);

            // Offsets in the file are relative to where it starts in the stream
            var origin = stream.Position;
            if (stream.Length - origin < 40)
                return directories;

            var header = reader.GetBytes(40);
            if (Encoding.ASCII.GetString(header, 0, 4) != "FOVb")
                return directories;

            var version = BinaryPrimitives.ReadUInt32LittleEndian(header.AsSpan(4));
            ReadHeader(reader, stream, origin, header, version, directory);

            // The values of the header, which the values of the properties are compared with however many tables there are
            var headerValues = new Dictionary<int, string>();
            foreach (var tag in (int[])[X3fDirectory.TagWhiteBalance, X3fDirectory.TagSceneCaptureType])
            {
                if (directory.GetString(tag) is { } headerValue)
                    headerValues[tag] = headerValue;
            }

            var ranges = new List<(long Start, long End)>();
            long totalPropertiesBytes = 0;
            foreach (var (offset, size, type) in ReadDirectory(reader, stream, origin))
            {
                if (type is not ("PROP" or "IMAG" or "IMA2"))
                    continue;

                // Skip sections that overlap one already read, so that a small file can't make us parse the same bytes
                // many times. The properties are read into memory, so their total is bounded too; images are read from the
                // stream, up to the start of the compressed data.
                var end = offset + size;
                if (ranges.Exists(r => offset < r.End && r.Start < end))
                    continue;

                // Sections that will be rejected anyway must not use up the budget meant for the ones that are read
                var isProperties = type == "PROP";
                if (isProperties ? !IsReadableProperties(size) : !IsJpegImage(reader, stream, origin, offset, size))
                    continue;

                if (isProperties)
                {
                    if (totalPropertiesBytes + size > MaxTotalPropertiesBytes)
                        continue;
                    totalPropertiesBytes += size;
                }
                ranges.Add((offset, end));

                if (isProperties)
                    ReadProperties(reader, stream, origin, offset, size, directory, headerValues);
                else
                    directories.AddRange(ReadImage(reader, stream, origin, offset, size, directory));
            }
        }
        catch (Exception ex) when (ex is EndOfStreamException or ArgumentException or OverflowException or IndexOutOfRangeException or InvalidDataException or IOException)
        {
            directory.AddError("Unable to read the X3F file: " + ex.Message);
        }

        return directories;
    }

    private static void ReadHeader(SequentialStreamReader reader, Stream stream, long origin, byte[] fixedHeader, uint version, X3fDirectory directory)
    {
        var major = version >> 16;
        var minor = version & 0xFFFF;
        directory.Set(X3fDirectory.TagFileVersion, major.ToString(CultureInfo.InvariantCulture) + "." + minor.ToString(CultureInfo.InvariantCulture));

        // Version 4 has a longer header with the size further on. Versions 2.1 and later are followed by an extended header
        // (the scene capture type was added to the header in 2.3).
        var isVersion4 = major >= 4;
        var hasExtended = !isVersion4 && version > 0x00020000;
        var headerLength = isVersion4 ? 0x300 : version > 0x00020002 ? 104 : hasExtended ? 72 : 40;
        var length = (int)Math.Min(stream.Length - origin, headerLength + (hasExtended ? 160 : 0));
        var header = new byte[length];
        Buffer.BlockCopy(fixedHeader, 0, header, 0, fixedHeader.Length);
        if (length > fixedHeader.Length)
            reader.GetBytes(header, fixedHeader.Length, length - fixedHeader.Length);

        if (!isVersion4)
        {
            var id = new StringBuilder();
            for (var i = 8; i < 24; i++)
                id.Append(header[i].ToString("x2", CultureInfo.InvariantCulture));
            directory.Set(X3fDirectory.TagImageUniqueId, id.ToString());
            directory.Set(X3fDirectory.TagMarkBits, BinaryPrimitives.ReadUInt32LittleEndian(header.AsSpan(24)));
        }

        var sizeOffset = isVersion4 ? 40 : 28;
        if (length >= sizeOffset + 12)
        {
            var width = BinaryPrimitives.ReadUInt32LittleEndian(header.AsSpan(sizeOffset));
            var height = BinaryPrimitives.ReadUInt32LittleEndian(header.AsSpan(sizeOffset + 4));
            if (width is > 0 and < int.MaxValue && height is > 0 and < int.MaxValue)
            {
                directory.Set(X3fDirectory.TagImageWidth, (int)width);
                directory.Set(X3fDirectory.TagImageHeight, (int)height);
            }

            directory.Set(X3fDirectory.TagRotation, BinaryPrimitives.ReadUInt32LittleEndian(header.AsSpan(sizeOffset + 8)));
        }

        if (hasExtended && length >= 72)
            SetText(directory, X3fDirectory.TagWhiteBalance, ReadFixedString(header, 40));
        if (headerLength == 104 && length >= 104)
            SetText(directory, X3fDirectory.TagSceneCaptureType, ReadFixedString(header, 72));

        // 32 tag numbers followed by 32 floats
        if (hasExtended && length - headerLength >= 160)
        {
            for (var i = 0; i < 32; i++)
            {
                var tag = header[headerLength + i] switch
                {
                    1 => X3fDirectory.TagExposureAdjust,
                    2 => X3fDirectory.TagContrast,
                    3 => X3fDirectory.TagShadow,
                    4 => X3fDirectory.TagHighlight,
                    5 => X3fDirectory.TagSaturation,
                    6 => X3fDirectory.TagSharpness,
                    7 => X3fDirectory.TagRedAdjust,
                    8 => X3fDirectory.TagGreenAdjust,
                    9 => X3fDirectory.TagBlueAdjust,
                    10 => X3fDirectory.TagX3FillLight,
                    _ => 0,
                };
                if (tag == 0)
                    continue;

                var bits = BinaryPrimitives.ReadInt32LittleEndian(header.AsSpan(headerLength + 32 + 4 * i));
                var value = BitConverter.ToSingle(BitConverter.GetBytes(bits), 0);
                if (!float.IsNaN(value) && !float.IsInfinity(value))
                    directory.Set(tag, (double)value);
            }
        }
    }

    // A zero terminated string in a field of 32 bytes
    private static string ReadFixedString(byte[] data, int offset)
    {
        var end = offset;
        while (end < offset + 32 && end < data.Length && data[end] != 0)
            end++;
        return Encoding.ASCII.GetString(data, offset, end - offset);
    }

    private static void SetText(X3fDirectory directory, int tag, string value)
    {
        if (value.Length != 0)
            directory.Set(tag, value);
    }

    private static List<(long Offset, long Size, string Type)> ReadDirectory(SequentialStreamReader reader, Stream stream, long origin)
    {
        var entries = new List<(long, long, string)>();
        var length = stream.Length - origin;
        if (length < 24)
            return entries;

        stream.Position = stream.Length - 4;
        long position = reader.GetUInt32();
        if (position + 12 > length)
            return entries;

        stream.Position = origin + position;
        var buffer = reader.GetBytes(12);
        if (Encoding.ASCII.GetString(buffer, 0, 4) != "SECd")
            return entries;

        var count = (int)Math.Min(BinaryPrimitives.ReadUInt32LittleEndian(buffer.AsSpan(8)), MaxDirectoryEntries);
        for (var i = 0; i < count; i++)
        {
            if (stream.Position + 12 > stream.Length)
                break;

            buffer = reader.GetBytes(12);
            long offset = BinaryPrimitives.ReadUInt32LittleEndian(buffer);
            long size = BinaryPrimitives.ReadUInt32LittleEndian(buffer.AsSpan(4));
            if (offset + size <= length)
                entries.Add((offset, size, Encoding.ASCII.GetString(buffer, 8, 4)));
        }

        return entries;
    }

    private static bool IsReadableProperties(long size) => size >= 24 && size <= MaxPropertiesBytes;

    private static void ReadProperties(SequentialStreamReader reader, Stream stream, long origin, long offset, long size, X3fDirectory directory, Dictionary<int, string> headerValues)
    {
        if (!IsReadableProperties(size))
            return;

        stream.Position = origin + offset;
        var data = reader.GetBytes((int)size);
        if (Encoding.ASCII.GetString(data, 0, 4) != "SECp" || BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(12)) != 0)
            return;

        long entries = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(8));
        long characters = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(20));
        var charactersStart = 24 + 8 * entries;
        if (entries > MaxProperties || charactersStart + 2 * characters > size)
            return;

        // The total number of characters that may be scanned for the strings of all properties
        var budget = 2 * characters + 1024;
        for (var i = 0; i < entries; i++)
        {
            long namePosition = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(24 + i * 8));
            long valuePosition = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(28 + i * 8));
            if (namePosition >= characters || valuePosition >= characters)
                return;

            var name = ReadString(data, charactersStart, characters, namePosition, ref budget);
            var value = ReadString(data, charactersStart, characters, valuePosition, ref budget);
            if (budget < 0)
                return;

            SetProperty(directory, name, value, headerValues);
        }
    }

    private static readonly Dictionary<string, int> _textProperties = new()
    {
        { "AEMODE", X3fDirectory.TagMeteringMode },
        { "AFAREA", X3fDirectory.TagAFArea },
        { "AFINFOCUS", X3fDirectory.TagAFInFocus },
        { "AFMODE", X3fDirectory.TagFocusMode },
        { "AP_DESC", X3fDirectory.TagApertureDisplayed },
        { "BRACKET", X3fDirectory.TagBracketShot },
        { "BURST", X3fDirectory.TagBurstShot },
        { "CAMMANUF", X3fDirectory.TagMake },
        { "CAMMODEL", X3fDirectory.TagModel },
        { "CAMNAME", X3fDirectory.TagCameraName },
        { "CAMSERIAL", X3fDirectory.TagSerialNumber },
        { "CM_DESC", X3fDirectory.TagSceneCaptureType },
        { "COLORSPACE", X3fDirectory.TagColorSpace },
        { "DRIVE", X3fDirectory.TagDriveMode },
        { "EVAL_STATE", X3fDirectory.TagEvalState },
        { "FIRMVERS", X3fDirectory.TagFirmwareVersion },
        { "FLASH", X3fDirectory.TagFlashMode },
        { "FLASHEXPCOMP", X3fDirectory.TagFlashExpComp },
        { "FLASHPOWER", X3fDirectory.TagFlashPower },
        { "FLASHTTLMODE", X3fDirectory.TagFlashTtlMode },
        { "FLASHTYPE", X3fDirectory.TagFlashType },
        { "FOCUS", X3fDirectory.TagFocus },
        { "IMAGERBOARDID", X3fDirectory.TagImagerBoardId },
        { "IMAGERTEMP", X3fDirectory.TagSensorTemperature },
        { "IMAGEBOARDID", X3fDirectory.TagImageBoardId },
        { "ISO", X3fDirectory.TagIso },
        { "LENSARANGE", X3fDirectory.TagLensApertureRange },
        { "LENSFRANGE", X3fDirectory.TagLensFocalRange },
        { "PMODE", X3fDirectory.TagExposureProgram },
        { "RESOLUTION", X3fDirectory.TagQuality },
        { "SENSORID", X3fDirectory.TagSensorId },
        { "SH_DESC", X3fDirectory.TagShutterSpeedDisplayed },
        { "VERSION_BF", X3fDirectory.TagVersionBf },
        { "WB_DESC", X3fDirectory.TagWhiteBalance },
    };

    // The values that are numbers, with the factor to convert them (the integration time is in microseconds)
    private static readonly Dictionary<string, (int Tag, double Factor)> _numericProperties = new()
    {
        { "APERTURE", (X3fDirectory.TagFNumber, 1) },
        { "EXPCOMP", (X3fDirectory.TagExposureCompensation, 1) },
        { "EXPNET", (X3fDirectory.TagNetExposureCompensation, 1) },
        { "EXPTIME", (X3fDirectory.TagIntegrationTime, 1e-6) },
        { "FLENGTH", (X3fDirectory.TagFocalLength, 1) },
        { "FLEQ35MM", (X3fDirectory.TagFocalLengthIn35mmFormat, 1) },
        { "SHUTTER", (X3fDirectory.TagExposureTime, 1) },
    };

    private static void SetProperty(X3fDirectory directory, string name, string value, Dictionary<int, string> headerValues)
    {
        if (value.Length == 0)
            return;

        if (_textProperties.TryGetValue(name, out var textTag))
        {
            // Like ExifTool, trim the padding. The white balance and scene capture type of the header and of the properties
            // use the same tag in ExifTool; here the header value is kept in a tag of its own when it differs.
            value = value.TrimEnd(' ', '\0');
            var headerTag = textTag switch
            {
                X3fDirectory.TagWhiteBalance => X3fDirectory.TagHeaderWhiteBalance,
                X3fDirectory.TagSceneCaptureType => X3fDirectory.TagHeaderSceneCaptureType,
                _ => 0
            };
            if (headerTag != 0 && headerValues.TryGetValue(textTag, out var headerValue))
            {
                if (headerValue != value)
                    directory.Set(headerTag, headerValue);
                else
                    directory.RemoveTag(headerTag);
            }
            directory.Set(textTag, value);
        }
        else if (_numericProperties.TryGetValue(name, out var numeric))
        {
            if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) && !double.IsNaN(number) && !double.IsInfinity(number))
                directory.Set(numeric.Tag, number * numeric.Factor);
            else
                directory.Set(numeric.Tag, value);
        }
        else if (name == "LENSMODEL")
        {
            // A hexadecimal number as text
            if (value.Length <= 15 && long.TryParse(value, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var lens))
                directory.Set(X3fDirectory.TagLensType, lens);
            else
                directory.Set(X3fDirectory.TagLensType, value);
        }
        else if (name == "TIME" && long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var seconds) && seconds is > 0 and < 253402300799)
        {
            directory.Set(X3fDirectory.TagDateTimeOriginal, new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(seconds));
        }
    }

    private static string ReadString(byte[] data, long charactersStart, long characters, long position, ref long budget)
    {
        var end = position;
        while (end < characters && budget >= 0 && BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan((int)(charactersStart + 2 * end))) != 0)
        {
            end++;
            budget--;
        }

        if (budget < 0)
            return "";

        return Encoding.Unicode.GetString(data, (int)(charactersStart + 2 * position), (int)(2 * (end - position)));
    }

    // The JPEG compressed image of an IMAG or IMA2 section (version 2.0, type 2, format 18), like ExifTool.
    // One that has Exif data (all models but the SD9 and SD10) is the JpgFromRaw: its Exif directories are added, but not the
    // JPEG directory, because the size of the JPEG is the size of the preview, not of the image.
    // The segments are read from the stream up to the start of the compressed data, so the image itself is not loaded;
    // where it is in the file is recorded instead.
    private static IEnumerable<Directory> ReadImage(SequentialStreamReader reader, Stream stream, long origin, long offset, long size, X3fDirectory directory)
    {
        if (!IsJpegImage(reader, stream, origin, offset, size))
            return [];

        var jpegOffset = offset + ImageSectionHeaderSize;
        var jpegLength = size - ImageSectionHeaderSize;

        var segments = new List<JpegSegment>();
        try
        {
            var window = new SectionStream(stream, origin + jpegOffset, jpegLength);
            foreach (var segment in JpegSegmentReader.ReadSegments(new SequentialStreamReader(window), _jpegSegmentTypes))
                segments.Add(segment);
        }
        catch (Exception ex) when (ex is ImageProcessingException or IOException)
        {
            // The JPEG is cut off or damaged; use the segments read before that
        }

        var hasExif = segments.Exists(s => s.Type == JpegSegmentType.App1 && ExifReader.StartsWithJpegExifPreamble(s.Bytes));
        var (offsetTag, lengthTag) = hasExif
            ? (X3fDirectory.TagJpgFromRawOffset, X3fDirectory.TagJpgFromRawLength)
            : (X3fDirectory.TagPreviewImageOffset, X3fDirectory.TagPreviewImageLength);
        if (!directory.ContainsTag(offsetTag))
        {
            directory.Set(offsetTag, jpegOffset);
            directory.Set(lengthTag, jpegLength);
        }

        if (!hasExif)
            return [];

        try
        {
            return JpegMetadataReader.ProcessJpegSegments(_jpegReaders, segments);
        }
        catch (Exception ex) when (ex is ImageProcessingException or MetadataException or NotSupportedException or OverflowException or ArgumentException or IndexOutOfRangeException or IOException)
        {
            return [];
        }
    }

    private static bool IsJpegImage(SequentialStreamReader reader, Stream stream, long origin, long offset, long size)
    {
        if (size <= ImageSectionHeaderSize + 3)
            return false;

        stream.Position = origin + offset;
        var sectionHeader = reader.GetBytes(ImageSectionHeaderSize);
        return sectionHeader.AsSpan(0, _jpegImageHeader.Length).SequenceEqual(_jpegImageHeader);
    }

    // A read-only view of part of a stream, so that a damaged JPEG can't be read beyond its section
    private sealed class SectionStream(Stream stream, long start, long length) : Stream
    {
        private long _position;

        public override bool CanRead => true;
        public override bool CanSeek => true;
        public override bool CanWrite => false;
        public override long Length => length;

        public override long Position
        {
            get => _position;
            set => _position = value >= 0 ? value : throw new ArgumentOutOfRangeException(nameof(value));
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            var remaining = length - _position;
            if (remaining <= 0)
                return 0;

            stream.Position = start + _position;
            var read = stream.Read(buffer, offset, (int)Math.Min(count, remaining));
            _position += read;
            return read;
        }

        public override long Seek(long offset, SeekOrigin origin)
        {
            Position = origin switch
            {
                SeekOrigin.Begin => offset,
                SeekOrigin.Current => _position + offset,
                _ => length + offset
            };
            return _position;
        }

        public override void Flush() { }
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
