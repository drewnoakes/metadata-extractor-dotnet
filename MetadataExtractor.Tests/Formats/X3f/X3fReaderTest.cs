// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using System.Buffers.Binary;
using System.Text;
using MetadataExtractor.Formats.Exif;
using MetadataExtractor.Formats.X3f;
using MetadataExtractor.Util;

namespace MetadataExtractor.Tests.Formats.X3f;

// The files in this suite are generated here, so they only exercise the layout as understood from the specification and ExifTool.
public sealed class X3fReaderTest
{
    private static IReadOnlyList<Directory> Read(byte[] bytes, FileType expected)
    {
        using var stream = new MemoryStream(bytes);
        Assert.Equal(expected, FileTypeDetector.DetectFileType(stream));
        return ImageMetadataReader.ReadMetadata(stream);
    }

    private static byte[] Concat(params byte[][] parts) => parts.SelectMany(p => p).ToArray();

    private static byte[] Ascii(string text) => Encoding.ASCII.GetBytes(text);

    private static byte[] UInt16Be(int value)
    {
        var bytes = new byte[2];
        BinaryPrimitives.WriteUInt16BigEndian(bytes, (ushort)value);
        return bytes;
    }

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

    // A little-endian TIFF with a single Software tag
    private static byte[] Tiff(string software)
    {
        var text = Ascii(software + "\0");
        return Concat(
            Ascii("II"), UInt16Le(42), UInt32Le(8),
            UInt16Le(1), UInt16Le(0x0131), UInt16Le(2), UInt32Le((uint)text.Length), UInt32Le(8 + 2 + 12 + 4),
            UInt32Le(0), text);
    }

    [Fact]
    public void ReadsX3fPropertiesAndEmbeddedExif()
    {
        var characters = new StringBuilder();
        int Add(string text)
        {
            var position = characters.Length;
            characters.Append(text).Append('\0');
            return position;
        }

        var makeName = Add("CAMMANUF");
        var makeValue = Add("SIGMA");
        var modelName = Add("CAMMODEL");
        var modelValue = Add("SD1");

        var prop = Concat(
            Ascii("SECp"), UInt32Le(0x00020000), UInt32Le(2), UInt32Le(0), UInt32Le(0), UInt32Le((uint)characters.Length),
            UInt32Le((uint)makeName), UInt32Le((uint)makeValue), UInt32Le((uint)modelName), UInt32Le((uint)modelValue),
            Encoding.Unicode.GetBytes(characters.ToString()));

        // A JPEG that only holds an Exif segment
        var exif = Concat(Ascii("Exif\0\0"), Tiff("SIGMA Photo"));
        var jpeg = Concat([0xFF, 0xD8, 0xFF, 0xE1], UInt16Be(exif.Length + 2), exif, [0xFF, 0xD9]);
        var image = Concat(Ascii("SECi"), [0, 0, 2, 0, 2, 0, 0, 0, 0x12, 0, 0, 0], new byte[12], jpeg);

        var header = Concat(Ascii("FOVb"), UInt32Le(0x00020000), Enumerable.Range(1, 16).Select(i => (byte)i).ToArray(), UInt32Le(0), UInt32Le(2640), UInt32Le(1760), UInt32Le(0), UInt32Le(0));
        var propOffset = (uint)header.Length;
        var imageOffset = propOffset + (uint)prop.Length;
        var directoryOffset = imageOffset + (uint)image.Length;
        var directorySection = Concat(
            Ascii("SECd"), UInt32Le(0x00020000), UInt32Le(2),
            UInt32Le(propOffset), UInt32Le((uint)prop.Length), Ascii("PROP"),
            UInt32Le(imageOffset), UInt32Le((uint)image.Length), Ascii("IMAG"));
        var x3f = Concat(header, prop, image, directorySection, UInt32Le(directoryOffset));

        var directories = Read(x3f, FileType.X3f);

        var directory = Assert.Single(directories.OfType<X3fDirectory>());
        Assert.Equal("0102030405060708090a0b0c0d0e0f10", directory.GetString(X3fDirectory.TagImageUniqueId));
        Assert.Equal(2640, directory.GetInt32(X3fDirectory.TagImageWidth));
        Assert.Equal(1760, directory.GetInt32(X3fDirectory.TagImageHeight));
        Assert.Equal("SIGMA", directory.GetString(X3fDirectory.TagMake));
        Assert.Equal("SD1", directory.GetString(X3fDirectory.TagModel));
        var jpegOffset = directory.GetInt64(X3fDirectory.TagJpgFromRawOffset);
        Assert.Equal(jpeg.Length, directory.GetInt64(X3fDirectory.TagJpgFromRawLength));
        Assert.Equal(jpeg, x3f.AsSpan((int)jpegOffset, jpeg.Length).ToArray());
        Assert.Equal("SIGMA Photo", Assert.Single(directories.OfType<ExifIfd0Directory>()).GetString(ExifDirectoryBase.TagSoftware));
    }

    [Fact]
    public void ReadsExtendedHeaderAndTypedProperties()
    {
        var characters = new StringBuilder();
        int Add(string text)
        {
            var position = characters.Length;
            characters.Append(text).Append('\0');
            return position;
        }

        var names = new[] { "EXPTIME", "APERTURE", "EXPCOMP", "DRIVE", "LENSMODEL", "FLASH", "IMAGERTEMP" };
        var values = new[] { "100000", "2.8", "0.333333", "SINGLE", "145", "OFF", "20" };
        var entries = Concat(names.Zip(values, (n, v) => Concat(UInt32Le((uint)Add(n)), UInt32Le((uint)Add(v)))).ToArray());
        var prop = Concat(
            Ascii("SECp"), UInt32Le(0x00020000), UInt32Le((uint)names.Length), UInt32Le(0), UInt32Le(0), UInt32Le((uint)characters.Length),
            entries, Encoding.Unicode.GetBytes(characters.ToString()));

        static byte[] Padded(string text) => Concat(Ascii(text), new byte[32 - text.Length]);
        static byte[] Float(float value) => BitConverter.GetBytes(value);

        // Version 2.2: 72 byte header, then 32 tag numbers and 32 floats
        var tagNumbers = new byte[32];
        tagNumbers[0] = 1;
        tagNumbers[1] = 4;
        var floats = new byte[128];
        Float(0.5f).CopyTo(floats, 0);
        Float(-2.0f).CopyTo(floats, 4);
        var header = Concat(
            Ascii("FOVb"), UInt32Le(0x00020002), new byte[16], UInt32Le(0), UInt32Le(2268), UInt32Le(1512), UInt32Le(90), Padded("Sunlight"),
            tagNumbers, floats);
        var directoryOffset = (uint)(header.Length + prop.Length);
        var x3f = Concat(
            header, prop,
            Ascii("SECd"), UInt32Le(0x00020000), UInt32Le(1), UInt32Le((uint)header.Length), UInt32Le((uint)prop.Length), Ascii("PROP"),
            UInt32Le(directoryOffset));

        var directory = Assert.Single(Read(x3f, FileType.X3f).OfType<X3fDirectory>());

        Assert.Equal("2.2", directory.GetDescription(X3fDirectory.TagFileVersion));
        Assert.Equal("(none)", directory.GetDescription(X3fDirectory.TagMarkBits));
        Assert.Equal("90", directory.GetDescription(X3fDirectory.TagRotation));
        Assert.Equal("Sunlight", directory.GetDescription(X3fDirectory.TagWhiteBalance));
        Assert.Equal("0.5", directory.GetDescription(X3fDirectory.TagExposureAdjust));
        Assert.Equal("-2.0", directory.GetDescription(X3fDirectory.TagHighlight));
        Assert.Equal("1/10", directory.GetDescription(X3fDirectory.TagIntegrationTime));
        Assert.Equal("2.8", directory.GetDescription(X3fDirectory.TagFNumber));
        Assert.Equal("+1/3", directory.GetDescription(X3fDirectory.TagExposureCompensation));
        Assert.Equal("Single Shot", directory.GetDescription(X3fDirectory.TagDriveMode));
        Assert.Equal("Sigma Lens (0x145)", directory.GetDescription(X3fDirectory.TagLensType));
        Assert.Equal("Off", directory.GetDescription(X3fDirectory.TagFlashMode));
        Assert.Equal("20 C", directory.GetDescription(X3fDirectory.TagSensorTemperature));
    }

    [Fact]
    public void TruncatedFilesDoNotThrow()
    {
        var (bytes, type) = (Concat(Ascii("FOVb"), new byte[10]), FileType.X3f);

        Assert.NotEmpty(Read(bytes, type));
    }

    [Theory]
    [InlineData(new byte[] { 0xFF, 0xD8, 0xFF })]
    [InlineData(new byte[] { 0xFF, 0xD8, 0xFF, 0xE1, 0x00, 0x10 })]
    public void DamagedEmbeddedJpegDoesNotAbortExtraction(byte[] jpeg)
    {
        var image = Concat(Ascii("SECi"), [0, 0, 2, 0, 2, 0, 0, 0, 0x12, 0, 0, 0], new byte[12], jpeg);
        var header = Concat(Ascii("FOVb"), UInt32Le(0x00020000), new byte[16], UInt32Le(0), UInt32Le(2640), UInt32Le(1760), UInt32Le(0), UInt32Le(0));
        var imageOffset = (uint)header.Length;
        var directoryOffset = imageOffset + (uint)image.Length;
        var directorySection = Concat(
            Ascii("SECd"), UInt32Le(0x00020000), UInt32Le(1),
            UInt32Le(imageOffset), UInt32Le((uint)image.Length), Ascii("IMAG"));
        var x3f = Concat(header, image, directorySection, UInt32Le(directoryOffset));

        var directories = Read(x3f, FileType.X3f);

        Assert.Single(directories.OfType<X3fDirectory>());
        Assert.Empty(directories.OfType<ExifIfd0Directory>());
    }

    private static byte[] X3fWithImages(byte[] jpeg, int references)
    {
        var image = Concat(Ascii("SECi"), [0, 0, 2, 0, 2, 0, 0, 0, 0x12, 0, 0, 0], new byte[12], jpeg);
        var header = Concat(Ascii("FOVb"), UInt32Le(0x00020000), new byte[16], UInt32Le(0), UInt32Le(2640), UInt32Le(1760), UInt32Le(0), UInt32Le(0));
        var imageOffset = (uint)header.Length;
        var directoryOffset = imageOffset + (uint)image.Length;
        var entries = Enumerable.Range(0, references)
            .Select(_ => Concat(UInt32Le(imageOffset), UInt32Le((uint)image.Length), Ascii("IMAG")))
            .SelectMany(e => e).ToArray();
        var directorySection = Concat(Ascii("SECd"), UInt32Le(0x00020000), UInt32Le((uint)references), entries);
        return Concat(header, image, directorySection, UInt32Le(directoryOffset));
    }

    [Fact]
    public void ReadsExifThatFollowsApp0()
    {
        var exif = Concat(Ascii("Exif\0\0"), Tiff("SIGMA Photo"));
        var jfif = Concat(Ascii("JFIF\0"), [1, 1, 0, 0, 1, 0, 1, 0, 0]);
        var jpeg = Concat([0xFF, 0xD8, 0xFF, 0xE0], UInt16Be(jfif.Length + 2), jfif, [0xFF, 0xE1], UInt16Be(exif.Length + 2), exif, [0xFF, 0xD9]);

        var directories = Read(X3fWithImages(jpeg, 1), FileType.X3f);

        Assert.Equal("SIGMA Photo", Assert.Single(directories.OfType<ExifIfd0Directory>()).GetString(ExifDirectoryBase.TagSoftware));
        Assert.True(Assert.Single(directories.OfType<X3fDirectory>()).ContainsTag(X3fDirectory.TagJpgFromRawOffset));
    }

    [Fact]
    public void ReadsExifOfAJpegLargerThanItIsReasonableToLoad()
    {
        var exif = Concat(Ascii("Exif\0\0"), Tiff("SIGMA Photo"));
        var jpeg = Concat([0xFF, 0xD8, 0xFF, 0xE1], UInt16Be(exif.Length + 2), exif, [0xFF, 0xDA, 0, 2], new byte[20 * 1024 * 1024], [0xFF, 0xD9]);

        var directories = Read(X3fWithImages(jpeg, 1), FileType.X3f);

        Assert.Equal("SIGMA Photo", Assert.Single(directories.OfType<ExifIfd0Directory>()).GetString(ExifDirectoryBase.TagSoftware));
        Assert.Equal(jpeg.Length, Assert.Single(directories.OfType<X3fDirectory>()).GetInt64(X3fDirectory.TagJpgFromRawLength));
    }

    [Fact]
    public void App1WithoutExifIsAPreview()
    {
        var xmp = Ascii("http://ns.adobe.com/xap/1.0/\0<x/>");
        var jpeg = Concat([0xFF, 0xD8, 0xFF, 0xE1], UInt16Be(xmp.Length + 2), xmp, [0xFF, 0xD9]);

        var directories = Read(X3fWithImages(jpeg, 1), FileType.X3f);

        var directory = Assert.Single(directories.OfType<X3fDirectory>());
        Assert.True(directory.ContainsTag(X3fDirectory.TagPreviewImageOffset));
        Assert.False(directory.ContainsTag(X3fDirectory.TagJpgFromRawOffset));
    }

    [Fact]
    public void RepeatedImageReferencesAreReadOnce()
    {
        var exif = Concat(Ascii("Exif\0\0"), Tiff("SIGMA Photo"));
        var jpeg = Concat([0xFF, 0xD8, 0xFF, 0xE1], UInt16Be(exif.Length + 2), exif, [0xFF, 0xD9]);

        var directories = Read(X3fWithImages(jpeg, 50), FileType.X3f);

        Assert.Single(directories.OfType<ExifIfd0Directory>());
    }

    [Fact]
    public void RejectedRawSectionsDoNotUseUpTheBudget()
    {
        var exif = Concat(Ascii("Exif\0\0"), Tiff("SIGMA Photo"));
        var jpeg = Concat([0xFF, 0xD8, 0xFF, 0xE1], UInt16Be(exif.Length + 2), exif, [0xFF, 0xD9], new byte[3 * 1024 * 1024]);
        var jpegSection = Concat(Ascii("SECi"), [0, 0, 2, 0, 2, 0, 0, 0, 0x12, 0, 0, 0], new byte[12], jpeg);

        // Two raw (format 3) sections of 15 MiB, which leave too little of the total that is read for the JPEG that follows
        var rawSection = Concat(Ascii("SECi"), [0, 0, 2, 0, 1, 0, 0, 0, 3, 0, 0, 0], new byte[12], new byte[15 * 1024 * 1024 - 28]);
        var header = Concat(Ascii("FOVb"), UInt32Le(0x00020000), new byte[16], UInt32Le(0), UInt32Le(2640), UInt32Le(1760), UInt32Le(0), UInt32Le(0));
        var sections = new[] { rawSection, rawSection, jpegSection };
        var entries = new List<byte[]>();
        var offset = (uint)header.Length;
        foreach (var section in sections)
        {
            entries.Add(Concat(UInt32Le(offset), UInt32Le((uint)section.Length), Ascii("IMAG")));
            offset += (uint)section.Length;
        }

        var body = Concat(sections);
        var directorySection = Concat(Ascii("SECd"), UInt32Le(0x00020000), UInt32Le((uint)sections.Length), Concat(entries.ToArray()));
        var x3f = Concat(header, body, directorySection, UInt32Le(offset));

        var directories = Read(x3f, FileType.X3f);

        Assert.Equal("SIGMA Photo", Assert.Single(directories.OfType<ExifIfd0Directory>()).GetString(ExifDirectoryBase.TagSoftware));
    }

    [Fact]
    public void ReadsAFileThatStartsAfterTheInitialStreamPosition()
    {
        var exif = Concat(Ascii("Exif\0\0"), Tiff("SIGMA Photo"));
        var jpeg = Concat([0xFF, 0xD8, 0xFF, 0xE1], UInt16Be(exif.Length + 2), exif, [0xFF, 0xD9]);
        var prefix = Ascii("not part of the file, ignored by the caller");
        using var stream = new MemoryStream(Concat(prefix, X3fWithImages(jpeg, 1)));
        stream.Position = prefix.Length;

        var directories = ImageMetadataReader.ReadMetadata(stream);

        var directory = Assert.Single(directories.OfType<X3fDirectory>());
        Assert.Equal(2640, directory.GetInt32(X3fDirectory.TagImageWidth));
        Assert.Equal("SIGMA Photo", Assert.Single(directories.OfType<ExifIfd0Directory>()).GetString(ExifDirectoryBase.TagSoftware));
    }

    [Fact]
    public void RepeatedLongPropertyStringsDoNotThrow()
    {
        // 1000 properties that all point into the same long, unterminated string
        var characters = new string('A', 100_000);
        var entries = Enumerable.Range(0, 1000).SelectMany(_ => Concat(UInt32Le(0), UInt32Le(0))).ToArray();
        var prop = Concat(
            Ascii("SECp"), UInt32Le(0x00020000), UInt32Le(1000), UInt32Le(0), UInt32Le(0), UInt32Le((uint)characters.Length),
            entries, Encoding.Unicode.GetBytes(characters));
        var header = Concat(Ascii("FOVb"), UInt32Le(0x00020000), new byte[16], UInt32Le(0), UInt32Le(2640), UInt32Le(1760), UInt32Le(0), UInt32Le(0));
        var directoryOffset = (uint)(header.Length + prop.Length);
        var directorySection = Concat(
            Ascii("SECd"), UInt32Le(0x00020000), UInt32Le(1),
            UInt32Le((uint)header.Length), UInt32Le((uint)prop.Length), Ascii("PROP"));

        var directories = Read(Concat(header, prop, directorySection, UInt32Le(directoryOffset)), FileType.X3f);

        Assert.Single(directories.OfType<X3fDirectory>());
    }

    [Fact]
    public void RepeatedPropertySectionsAreReadOnce()
    {
        // The second reference to the same section would turn SD1 into the version of the second "CAMMODEL"; it must be ignored
        var characters = "CAMMODEL\0SD1\0";
        var prop = Concat(
            Ascii("SECp"), UInt32Le(0x00020000), UInt32Le(1), UInt32Le(0), UInt32Le(0), UInt32Le((uint)characters.Length),
            UInt32Le(0), UInt32Le(9), Encoding.Unicode.GetBytes(characters));
        var header = Concat(Ascii("FOVb"), UInt32Le(0x00020000), new byte[16], UInt32Le(0), UInt32Le(2640), UInt32Le(1760), UInt32Le(0), UInt32Le(0));
        var entry = Concat(UInt32Le((uint)header.Length), UInt32Le((uint)prop.Length), Ascii("PROP"));
        var directorySection = Concat(Ascii("SECd"), UInt32Le(0x00020000), UInt32Le(50), Concat(Enumerable.Repeat(entry, 50).ToArray()));

        var directories = Read(Concat(header, prop, directorySection, UInt32Le((uint)(header.Length + prop.Length))), FileType.X3f);

        Assert.Equal("SD1", Assert.Single(directories.OfType<X3fDirectory>()).GetString(X3fDirectory.TagModel));
    }

    [Fact]
    public void MultiplePropertyTablesKeepTheOriginalHeaderWhiteBalance()
    {
        static byte[] Prop(string value)
        {
            var characters = "WB_DESC\0" + value + "\0";
            return Concat(
                Ascii("SECp"), UInt32Le(0x00020000), UInt32Le(1), UInt32Le(0), UInt32Le(0), UInt32Le((uint)characters.Length),
                UInt32Le(0), UInt32Le(8), Encoding.Unicode.GetBytes(characters));
        }

        var first = Prop("Cloudy");
        var second = Prop("Shade");
        var header = Concat(
            Ascii("FOVb"), UInt32Le(0x00020001), new byte[16], UInt32Le(0), UInt32Le(2268), UInt32Le(1512), UInt32Le(0),
            Concat(Ascii("Sunlight"), new byte[24]), new byte[32], new byte[128]);
        var firstOffset = (uint)header.Length;
        var secondOffset = firstOffset + (uint)first.Length;
        var directoryOffset = secondOffset + (uint)second.Length;
        var x3f = Concat(
            header, first, second,
            Ascii("SECd"), UInt32Le(0x00020000), UInt32Le(2),
            UInt32Le(firstOffset), UInt32Le((uint)first.Length), Ascii("PROP"),
            UInt32Le(secondOffset), UInt32Le((uint)second.Length), Ascii("PROP"),
            UInt32Le(directoryOffset));

        var directory = Assert.Single(Read(x3f, FileType.X3f).OfType<X3fDirectory>());

        Assert.Equal("Shade", directory.GetString(X3fDirectory.TagWhiteBalance));
        Assert.Equal("Sunlight", directory.GetString(X3fDirectory.TagHeaderWhiteBalance));
    }

    [Fact]
    public void RejectsAStreamThatCannotSeek()
    {
        using var stream = new NonSeekableStream(new MemoryStream(Concat(Ascii("FOVb"), new byte[36])));

        Assert.Throws<ArgumentException>(() => X3fMetadataReader.ReadMetadata(stream));
    }

    private sealed class NonSeekableStream(Stream inner) : Stream
    {
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override int Read(byte[] buffer, int offset, int count) => inner.Read(buffer, offset, count);
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }

    [Fact]
    public void TruncatedExtendedHeaderKeepsEarlierTags()
    {
        // Truncated right after the fixed header of a version 2.1 file
        var bytes = Concat(Ascii("FOVb"), UInt32Le(0x00020001), new byte[16], UInt32Le(0), UInt32Le(2640), UInt32Le(1760), UInt32Le(0), new byte[10]);

        var directory = Assert.Single(Read(bytes, FileType.X3f).OfType<X3fDirectory>());

        Assert.Equal(2640, directory.GetInt32(X3fDirectory.TagImageWidth));
    }
}
