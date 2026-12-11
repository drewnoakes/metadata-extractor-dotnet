// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using System.Buffers.Binary;
using MetadataExtractor.Formats.Asf;

namespace MetadataExtractor.Tests.Formats.Asf;

// The files in this suite are generated here, so they only exercise the layout as understood from the specification and ExifTool.
public sealed class AsfReaderTest
{
    private static IReadOnlyList<Directory> Read(byte[] bytes, FileType expected)
    {
        using var stream = new MemoryStream(bytes);
        Assert.Equal(expected, FileTypeDetector.DetectFileType(stream));
        return ImageMetadataReader.ReadMetadata(stream);
    }

    private static byte[] Concat(params byte[][] parts) => parts.SelectMany(p => p).ToArray();

    private static byte[] UInt32Le(uint value)
    {
        var bytes = new byte[4];
        BinaryPrimitives.WriteUInt32LittleEndian(bytes, value);
        return bytes;
    }

    private static byte[] UInt16Le(int value)
    {
        var bytes = new byte[2];
        BinaryPrimitives.WriteUInt16LittleEndian(bytes, (ushort)value);
        return bytes;
    }

    private static readonly byte[] _asfHeaderGuid = [0x30, 0x26, 0xB2, 0x75, 0x8E, 0x66, 0xCF, 0x11, 0xA6, 0xD9, 0x00, 0xAA, 0x00, 0x62, 0xCE, 0x6C];

    [Fact]
    public void ReadsSampleFile()
    {
        using var stream = TestDataUtil.OpenRead("Data/sample_640x360.asf");

        Assert.Equal(FileType.Asf, FileTypeDetector.DetectFileType(stream));

        var directory = Assert.Single(ImageMetadataReader.ReadMetadata(stream).OfType<AsfDirectory>());
        Assert.Equal(640, directory.GetInt32(AsfDirectory.TagImageWidth));
        Assert.Equal(360, directory.GetInt32(AsfDirectory.TagImageHeight));
    }

    [Fact]
    public void ReadsAsfHeader()
    {
        static byte[] Utf16(string text) => Encoding.Unicode.GetBytes(text + "\0");
        static byte[] Object(byte[] guid, byte[] body)
        {
            var size = new byte[8];
            BinaryPrimitives.WriteInt64LittleEndian(size, body.Length + 24);
            return Concat(guid, size, body);
        }

        var title = Utf16("Movie");
        var author = Utf16("Someone");
        var none = Utf16("");
        var description = Concat(
            UInt16Le(title.Length), UInt16Le(author.Length), UInt16Le(none.Length), UInt16Le(none.Length), UInt16Le(none.Length),
            title, author, none, none, none);

        var created = new byte[8];
        BinaryPrimitives.WriteInt64LittleEndian(created, (new DateTime(2005, 7, 18, 0, 0, 0, DateTimeKind.Utc) - new DateTime(1601, 1, 1, 0, 0, 0, DateTimeKind.Utc)).Ticks);
        var fileProperties = Object(
            [0xA1, 0xDC, 0xAB, 0x8C, 0x47, 0xA9, 0xCF, 0x11, 0x8E, 0xE4, 0x00, 0xC0, 0x0C, 0x20, 0x53, 0x65],
            Concat(new byte[24], created, new byte[8]));

        var video = Concat([0xC0, 0xEF, 0x19, 0xBC, 0x4D, 0x5B, 0xCF, 0x11, 0xA8, 0xFD, 0x00, 0x80, 0x5F, 0x5C, 0x44, 0x2B], new byte[38], UInt32Le(720), UInt32Le(576));
        var streamProperties = Object([0x91, 0x07, 0xDC, 0xB7, 0xB7, 0xA9, 0xCF, 0x11, 0x8E, 0xE6, 0x00, 0xC0, 0x0C, 0x20, 0x53, 0x65], video);

        var objects = Concat(
            fileProperties,
            Object([0x33, 0x26, 0xB2, 0x75, 0x8E, 0x66, 0xCF, 0x11, 0xA6, 0xD9, 0x00, 0xAA, 0x00, 0x62, 0xCE, 0x6C], description),
            streamProperties);
        var size = new byte[8];
        BinaryPrimitives.WriteInt64LittleEndian(size, objects.Length + 30);
        var asf = Concat(_asfHeaderGuid, size, UInt32Le(3), [1, 2], objects);

        var directory = Assert.Single(Read(asf, FileType.Asf).OfType<AsfDirectory>());

        Assert.Equal("Movie", directory.GetString(AsfDirectory.TagTitle));
        Assert.Equal("Someone", directory.GetString(AsfDirectory.TagAuthor));
        Assert.False(directory.ContainsTag(AsfDirectory.TagCopyright));
        Assert.Equal(new DateTimeOffset(2005, 7, 18, 0, 0, 0, TimeSpan.Zero), directory.GetDateTimeOffset(AsfDirectory.TagCreationDate));
        Assert.Equal(720, directory.GetInt32(AsfDirectory.TagImageWidth));
        Assert.Equal(576, directory.GetInt32(AsfDirectory.TagImageHeight));
    }

    [Theory]
    [InlineData(1_000_000_000_5L, 1_000_000_000L)] // 1000000000.5 rounds down to the even second
    [InlineData(1_000_000_001_5L, 1_000_000_002L)] // 1000000001.5 rounds up to the even second
    [InlineData(1_000_000_002_4L, 1_000_000_002L)]
    [InlineData(1_000_000_002_6L, 1_000_000_003L)]
    public void RoundsAsfCreationDateHalfToEven(long tenthsOfSeconds, long expectedUnixSeconds)
    {
        const long SecondsFrom1601To1970 = 11_644_473_600;
        var created = new byte[8];
        BinaryPrimitives.WriteInt64LittleEndian(created, SecondsFrom1601To1970 * 10_000_000 + tenthsOfSeconds * 1_000_000);
        var body = Concat(new byte[24], created, new byte[8]);
        var size = new byte[8];
        BinaryPrimitives.WriteInt64LittleEndian(size, body.Length + 24);
        var fileProperties = Concat([0xA1, 0xDC, 0xAB, 0x8C, 0x47, 0xA9, 0xCF, 0x11, 0x8E, 0xE4, 0x00, 0xC0, 0x0C, 0x20, 0x53, 0x65], size, body);
        var headerSize = new byte[8];
        BinaryPrimitives.WriteInt64LittleEndian(headerSize, fileProperties.Length + 30);
        var asf = Concat(_asfHeaderGuid, headerSize, UInt32Le(1), [1, 2], fileProperties);

        var directory = Assert.Single(Read(asf, FileType.Asf).OfType<AsfDirectory>());

        Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(expectedUnixSeconds), directory.GetDateTimeOffset(AsfDirectory.TagCreationDate));
    }

    [Fact]
    public void TruncatedFilesDoNotThrow()
    {
        var (bytes, type) = (Concat(_asfHeaderGuid, new byte[8]), FileType.Asf);

        Assert.NotEmpty(Read(bytes, type));
    }
}
