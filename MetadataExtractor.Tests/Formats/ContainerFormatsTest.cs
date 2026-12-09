// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using System.Buffers.Binary;
using System.Text;
using System.Threading.Tasks;
using MetadataExtractor.Formats.Asf;
using MetadataExtractor.Formats.Crw;
using MetadataExtractor.Formats.Exif;
using MetadataExtractor.Formats.Flv;
using MetadataExtractor.Formats.Jpeg2000;
using MetadataExtractor.Formats.Jxl;
using MetadataExtractor.Formats.Mpeg;
using MetadataExtractor.Formats.Pdf;
using MetadataExtractor.Formats.RealMedia;
using MetadataExtractor.Formats.X3f;
using MetadataExtractor.Formats.Xmp;
using MetadataExtractor.Util;

namespace MetadataExtractor.Tests.Formats;

// All files in this suite are generated here, so they only exercise the layouts as understood from the specifications and ExifTool.
public sealed class ContainerFormatsTest
{
    private static IReadOnlyList<Directory> Read(byte[] bytes, FileType expected)
    {
        using var stream = new MemoryStream(bytes);
        Assert.Equal(expected, FileTypeDetector.DetectFileType(stream));
        return ImageMetadataReader.ReadMetadata(stream);
    }

    private static byte[] Concat(params byte[][] parts) => parts.SelectMany(p => p).ToArray();

    private static byte[] Spaces(int length)
    {
        var bytes = new byte[length];
        for (var i = 0; i < bytes.Length; i++)
            bytes[i] = (byte)' ';
        return bytes;
    }

    private static byte[] Ascii(string text) => Encoding.ASCII.GetBytes(text);

    private static byte[] UInt32Be(uint value)
    {
        var bytes = new byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(bytes, value);
        return bytes;
    }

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

    private static byte[] Box(string type, params byte[][] content)
    {
        var body = Concat(content);
        return Concat(UInt32Be((uint)(body.Length + 8)), Ascii(type), body);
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

    // PDF

    [Fact]
    public void ReadsPdfInformationDictionary()
    {
        var pdf = Ascii("%PDF-1.4\n1 0 obj\n<< /Title (Hello \\(world\\)) /Author <FEFF00420043> /Producer (Test) /CreationDate (D:20050718143045-04'00') /ModDate (D:20060102) >>\nendobj\ntrailer\n<< /Info 1 0 R >>\n%%EOF\n");

        var directories = Read(pdf, FileType.Pdf);

        var directory = Assert.Single(directories.OfType<PdfDirectory>());
        Assert.Equal("Hello (world)", directory.GetString(PdfDirectory.TagTitle));
        Assert.Equal("BC", directory.GetString(PdfDirectory.TagAuthor));
        Assert.Equal("Test", directory.GetString(PdfDirectory.TagProducer));
        Assert.Equal(new DateTimeOffset(2005, 7, 18, 14, 30, 45, TimeSpan.FromHours(-4)), directory.GetDateTimeOffset(PdfDirectory.TagCreationDate));
        Assert.Equal(new DateTime(2006, 1, 2), directory.GetObject(PdfDirectory.TagModifyDate));
    }

    [Fact]
    public void IgnoresCommentsInPdfInformationDictionary()
    {
        var pdf = Ascii("%PDF-1.4\n1 0 obj\n<< /Title (Real) % /Title (Ignored)\n /Author (Someone) % >>\n /Producer (Test) >>\nendobj\ntrailer\n<< /Info 1 0 R >>\n%%EOF\n");

        var directory = Assert.Single(Read(pdf, FileType.Pdf).OfType<PdfDirectory>());

        Assert.Equal("Real", directory.GetString(PdfDirectory.TagTitle));
        Assert.Equal("Someone", directory.GetString(PdfDirectory.TagAuthor));
        Assert.Equal("Test", directory.GetString(PdfDirectory.TagProducer));
    }

    [Fact]
    public void DecodesPdfStringsWithPdfDocEncoding()
    {
        var pdf = Ascii("%PDF-1.4\n1 0 obj\n<< /Title <80A0> /Author (\\200\\240 caf\\351) >>\nendobj\ntrailer\n<< /Info 1 0 R >>\n%%EOF\n");

        var directory = Assert.Single(Read(pdf, FileType.Pdf).OfType<PdfDirectory>());

        Assert.Equal("\u2022\u20AC", directory.GetString(PdfDirectory.TagTitle));
        Assert.Equal("\u2022\u20AC caf\u00E9", directory.GetString(PdfDirectory.TagAuthor));
    }

    [Fact]
    public void ResolvesPdfInfoReferenceAcrossScanWindows()
    {
        // The Info object is in the first scan window and the trailer is in the last one.
        var padding = Spaces(17 * 1024 * 1024);
        var pdf = Concat(
            Ascii("%PDF-1.4\n1 0 obj\n<< /Title (Far away) >>\nendobj\n"),
            padding,
            Ascii("trailer\n<< /Info 1 0 R >>\n%%EOF\n"));

        var directory = Assert.Single(Read(pdf, FileType.Pdf).OfType<PdfDirectory>());

        Assert.Equal("Far away", directory.GetString(PdfDirectory.TagTitle));
    }

    [Fact]
    public void IgnoresEncryptedPdf()
    {
        var pdf = Ascii("%PDF-1.4\n1 0 obj << /Title (Secret) >> endobj\ntrailer << /Info 1 0 R /Encrypt 2 0 R >>\n");

        var directory = Assert.Single(Read(pdf, FileType.Pdf).OfType<PdfDirectory>());

        Assert.False(directory.ContainsTag(PdfDirectory.TagTitle));
    }

    // MPEG

    [Fact]
    public void ReadsMpegFrameSize()
    {
        var word = (320u << 20) | (240u << 8) | (1u << 4) | 4u;
        var mpeg = Concat([0, 0, 1, 0xBA], new byte[10], [0, 0, 1, 0xB3], UInt32Be(word), new byte[8]);

        var directory = Assert.Single(Read(mpeg, FileType.Mpeg).OfType<MpegVideoDirectory>());

        Assert.Equal(320, directory.GetInt32(MpegVideoDirectory.TagImageWidth));
        Assert.Equal(240, directory.GetInt32(MpegVideoDirectory.TagImageHeight));
    }

    // FLV

    [Fact]
    public void ReadsFlvFrameSize()
    {
        static byte[] Number(string name, double value)
        {
            var bits = new byte[8];
            BinaryPrimitives.WriteInt64BigEndian(bits, BitConverter.DoubleToInt64Bits(value));
            return Concat(UInt16Be(name.Length), Ascii(name), [0], bits);
        }

        var script = Concat(
            [2], UInt16Be(10), Ascii("onMetaData"),
            [8], UInt32Be(2), Number("width", 640), Number("height", 360), [0, 0, 9]);
        var tag = Concat([18, (byte)(script.Length >> 16), (byte)(script.Length >> 8), (byte)script.Length], new byte[7], script, UInt32Be((uint)script.Length + 11));
        var flv = Concat(Ascii("FLV"), [1, 5], UInt32Be(9), UInt32Be(0), tag);

        var directory = Assert.Single(Read(flv, FileType.Flv).OfType<FlvDirectory>());

        Assert.Equal(640, directory.GetInt32(FlvDirectory.TagImageWidth));
        Assert.Equal(360, directory.GetInt32(FlvDirectory.TagImageHeight));
    }

    [Fact]
    public void ReadsFlvFrameSizeAfterOtherScriptTags()
    {
        static byte[] ScriptTag(byte[] script) => Concat([18, (byte)(script.Length >> 16), (byte)(script.Length >> 8), (byte)script.Length], new byte[7], script, UInt32Be((uint)script.Length + 11));
        static byte[] Number(string name, double value)
        {
            var bits = new byte[8];
            BinaryPrimitives.WriteInt64BigEndian(bits, BitConverter.DoubleToInt64Bits(value));
            return Concat(UInt16Be(name.Length), Ascii(name), [0], bits);
        }

        var cuePoint = ScriptTag(Concat([2], UInt16Be(10), Ascii("onCuePoint"), [8], UInt32Be(0), [0, 0, 9]));
        var metaData = ScriptTag(Concat([2], UInt16Be(10), Ascii("onMetaData"), [8], UInt32Be(2), Number("width", 320), Number("height", 200), [0, 0, 9]));
        var flv = Concat(Ascii("FLV"), [1, 5], UInt32Be(9), UInt32Be(0), cuePoint, metaData);

        var directory = Assert.Single(Read(flv, FileType.Flv).OfType<FlvDirectory>());

        Assert.Equal(320, directory.GetInt32(FlvDirectory.TagImageWidth));
        Assert.Equal(200, directory.GetInt32(FlvDirectory.TagImageHeight));
    }

    // RealMedia

    [Fact]
    public void ReadsRealMediaContentDescription()
    {
        static byte[] Field(string text) => Concat(UInt16Be(text.Length), Ascii(text));

        var content = Concat(UInt16Be(0), Field("Title"), Field("Author"), Field("(c) Someone"), Field("Comment"));
        var real = Concat(Ascii(".RMF"), UInt32Be(8), Ascii("CONT"), UInt32Be((uint)content.Length + 8), content);

        var directory = Assert.Single(Read(real, FileType.RealMedia).OfType<RealMediaDirectory>());

        Assert.Equal("Title", directory.GetString(RealMediaDirectory.TagTitle));
        Assert.Equal("Author", directory.GetString(RealMediaDirectory.TagAuthor));
        Assert.Equal("(c) Someone", directory.GetString(RealMediaDirectory.TagCopyright));
        Assert.Equal("Comment", directory.GetString(RealMediaDirectory.TagComment));
    }

    // ASF

    private static readonly byte[] _asfHeaderGuid = [0x30, 0x26, 0xB2, 0x75, 0x8E, 0x66, 0xCF, 0x11, 0xA6, 0xD9, 0x00, 0xAA, 0x00, 0x62, 0xCE, 0x6C];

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

    // CRW

    [Fact]
    public void ReadsCrwRecords()
    {
        // The heap holds the data of the records, then the record table, then the offset of the table.
        var makeModel = Ascii("Canon\0Canon EOS D60\0");
        var timestamp = Concat(UInt32Le(1_121_697_045), new byte[8]);
        var serial = UInt32Le(1234567);

        var data = Concat(makeModel, timestamp, serial);
        var tableOffset = (uint)data.Length;
        byte[] Entry(int tag, uint size, uint offset) => Concat(UInt16Le(tag), UInt32Le(size), UInt32Le(offset));
        var table = Concat(
            UInt16Le(3),
            Entry(0x080A, (uint)makeModel.Length, 0),
            Entry(0x180E, (uint)timestamp.Length, (uint)makeModel.Length),
            Entry(0x180B, 4, (uint)(makeModel.Length + timestamp.Length)));

        var header = Concat(Ascii("II"), UInt32Le(26), Ascii("HEAPCCDR"), new byte[12]);
        var crw = Concat(header, data, table, UInt32Le(tableOffset));

        var directory = Assert.Single(Read(crw, FileType.Crw).OfType<CrwDirectory>());

        Assert.Equal("Canon", directory.GetString(CrwDirectory.TagMake));
        Assert.Equal("Canon EOS D60", directory.GetString(CrwDirectory.TagModel));
        Assert.Equal("0001234567", directory.GetString(CrwDirectory.TagSerialNumber));
        Assert.Equal(new DateTime(2005, 7, 18, 14, 30, 45, DateTimeKind.Utc), directory.GetObject(CrwDirectory.TagDateTimeOriginal));
    }

    private static byte[] CrwEntry(int tag, int size, int offset) => Concat(UInt16Le(tag), UInt32Le((uint)size), UInt32Le((uint)offset));

    // A heap holds the data of the records, then the record table, then the offset of the table.
    private static byte[] CrwHeap(byte[] data, params byte[][] entries) => Concat(data, UInt16Le(entries.Length), Concat(entries), UInt32Le((uint)data.Length));

    [Fact]
    public void ReadsCrwInlineUserComment()
    {
        // Records with the storage type 0x4000 hold their 8 bytes of data in the table entry, in place of the size and offset.
        var heap = CrwHeap([], Concat(UInt16Le(0x4805), Ascii("inline\0\0")));
        var crw = Concat(Ascii("II"), UInt32Le(26), Ascii("HEAPCCDR"), new byte[12], heap);

        var directory = Assert.Single(Read(crw, FileType.Crw).OfType<CrwDirectory>());

        Assert.Equal("inline", directory.GetString(CrwDirectory.TagUserComment));
    }

    [Fact]
    public async Task ReadsCrwWithRepeatedChildHeapReferences()
    {
        // Every level references the heap of the level below 500 times, which is more than 10^13 visits unless heaps are only read once.
        var heap = CrwHeap(Ascii("Canon\0Canon EOS D60\0"), CrwEntry(0x080A, 20, 0));
        for (var level = 0; level < 4; level++)
            heap = CrwHeap(heap, Enumerable.Repeat(CrwEntry(0x2800, heap.Length, 0), 500).ToArray());

        var crw = Concat(Ascii("II"), UInt32Le(26), Ascii("HEAPCCDR"), new byte[12], heap);

        var task = Task.Run(() => Read(crw, FileType.Crw));

        Assert.Same(task, await Task.WhenAny(task, Task.Delay(TimeSpan.FromSeconds(10))));
        Assert.Equal("Canon EOS D60", Assert.Single((await task).OfType<CrwDirectory>()).GetString(CrwDirectory.TagModel));
    }

    // X3F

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
        var image = Concat(Ascii("SECi"), new byte[24], jpeg);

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
        Assert.Equal("SIGMA Photo", Assert.Single(directories.OfType<ExifIfd0Directory>()).GetString(ExifDirectoryBase.TagSoftware));
    }

    // JPEG 2000

    [Fact]
    public void ReadsJpeg2000SizeAndExif()
    {
        var signature = Box("jP  ", [0x0D, 0x0A, 0x87, 0x0A]);
        var header = Box("jp2h", Box("ihdr", UInt32Be(480), UInt32Be(640), UInt16Be(3), [7, 7, 0, 0]));
        var exif = Box("uuid", Ascii("JpgTiffExif->JP2"), Ascii("Exif\0\0"), Tiff("jp2 writer"));
        var jp2 = Concat(signature, header, exif);

        var directories = Read(jp2, FileType.Jp2);

        var directory = Assert.Single(directories.OfType<Jpeg2000Directory>());
        Assert.Equal(640, directory.GetInt32(Jpeg2000Directory.TagImageWidth));
        Assert.Equal(480, directory.GetInt32(Jpeg2000Directory.TagImageHeight));
        Assert.Equal("jp2 writer", Assert.Single(directories.OfType<ExifIfd0Directory>()).GetString(ExifDirectoryBase.TagSoftware));
    }

    [Fact]
    public void ReadsJpeg2000CodestreamSizeAndComment()
    {
        var comment = Ascii("made by test");
        var siz = Concat(UInt16Be(41), UInt16Be(0), UInt32Be(1032), UInt32Be(776), UInt32Be(8), UInt32Be(8), new byte[21]);
        var com = Concat([0xFF, 0x64], UInt16Be(comment.Length + 4), UInt16Be(1), comment);
        var j2k = Concat([0xFF, 0x4F, 0xFF, 0x51], siz, com, [0xFF, 0x90, 0, 10]);

        var directory = Assert.Single(Read(j2k, FileType.Jp2).OfType<Jpeg2000Directory>());

        Assert.Equal(1024, directory.GetInt32(Jpeg2000Directory.TagImageWidth));
        Assert.Equal(768, directory.GetInt32(Jpeg2000Directory.TagImageHeight));
        Assert.Equal("made by test", directory.GetString(Jpeg2000Directory.TagComment));
    }

    // Returns at most one byte for every read
    private sealed class OneByteAtATimeStream(byte[] bytes) : MemoryStream(bytes)
    {
        public override int Read(byte[] buffer, int offset, int count) => base.Read(buffer, offset, Math.Min(count, 1));
    }

    [Fact]
    public void ReadsJpeg2000CommentFromStreamThatReturnsPartialReads()
    {
        var comment = Ascii("made by test");
        var siz = Concat(UInt16Be(41), UInt16Be(0), UInt32Be(1032), UInt32Be(776), UInt32Be(8), UInt32Be(8), new byte[21]);
        var com = Concat([0xFF, 0x64], UInt16Be(comment.Length + 4), UInt16Be(1), comment);
        var j2k = Concat([0xFF, 0x4F, 0xFF, 0x51], siz, com, [0xFF, 0x90, 0, 10]);

        using var stream = new OneByteAtATimeStream(j2k);
        var directory = Assert.Single(Jpeg2000MetadataReader.ReadMetadata(stream).OfType<Jpeg2000Directory>());

        Assert.Equal("made by test", directory.GetString(Jpeg2000Directory.TagComment));
    }

    // JPEG XL

    // 64x64, ratio 1:1, with an orientation of 6
    private static byte[] JxlCodestream()
    {
        var bits = new List<int>();
        void Write(int value, int count)
        {
            for (var i = 0; i < count; i++)
                bits.Add((value >> i) & 1);
        }

        Write(1, 1); // small
        Write(64 / 8 - 1, 5); // height
        Write(1, 3); // ratio 1:1
        Write(0, 1); // all_default
        Write(1, 1); // extra_fields
        Write(6 - 1, 3); // orientation
        var bytes = new byte[(bits.Count + 7) / 8 + 4];
        for (var i = 0; i < bits.Count; i++)
            bytes[i / 8] |= (byte)(bits[i] << (i % 8));
        return Concat([0xFF, 0x0A], bytes);
    }

    [Fact]
    public void ReadsBareJxlCodestream()
    {
        var directory = Assert.Single(Read(JxlCodestream(), FileType.Jxl).OfType<JxlDirectory>());

        Assert.Equal(64, directory.GetInt32(JxlDirectory.TagImageWidth));
        Assert.Equal(64, directory.GetInt32(JxlDirectory.TagImageHeight));
        Assert.Equal(6, directory.GetInt32(JxlDirectory.TagOrientation));
    }

    [Fact]
    public void ReadsJxlContainerWithExifAndXmp()
    {
        const string Xmp = "<x:xmpmeta xmlns:x=\"adobe:ns:meta/\"><rdf:RDF xmlns:rdf=\"http://www.w3.org/1999/02/22-rdf-syntax-ns#\"><rdf:Description xmlns:dc=\"http://purl.org/dc/elements/1.1/\"><dc:format>image/jxl</dc:format></rdf:Description></rdf:RDF></x:xmpmeta>";
        var jxl = Concat(
            [0x00, 0x00, 0x00, 0x0C, 0x4A, 0x58, 0x4C, 0x20, 0x0D, 0x0A, 0x87, 0x0A],
            Box("ftyp", Ascii("jxl "), new byte[8]),
            Box("Exif", UInt32Be(0), Tiff("jxl writer")),
            Box("xml ", Ascii(Xmp)),
            Box("jxlc", JxlCodestream()));

        var directories = Read(jxl, FileType.Jxl);

        var directory = Assert.Single(directories.OfType<JxlDirectory>());
        Assert.Equal(64, directory.GetInt32(JxlDirectory.TagImageWidth));
        Assert.Equal(6, directory.GetInt32(JxlDirectory.TagOrientation));
        Assert.Equal("jxl writer", Assert.Single(directories.OfType<ExifIfd0Directory>()).GetString(ExifDirectoryBase.TagSoftware));
        Assert.Single(directories.OfType<XmpDirectory>());
    }

    [Fact]
    public void LimitsTheTotalSizeOfJxlMetadataBoxes()
    {
        const string Xmp = "<x:xmpmeta xmlns:x=\"adobe:ns:meta/\"><rdf:RDF xmlns:rdf=\"http://www.w3.org/1999/02/22-rdf-syntax-ns#\"><rdf:Description xmlns:dc=\"http://purl.org/dc/elements/1.1/\"><dc:format>image/jxl</dc:format></rdf:Description></rdf:RDF></x:xmpmeta>";
        var xmp = Ascii(Xmp);
        var padded = Spaces(40 * 1024 * 1024);
        xmp.CopyTo(padded, 0);

        // Each box is within the limit, but the two together are not.
        var signature = new byte[] { 0x00, 0x00, 0x00, 0x0C, 0x4A, 0x58, 0x4C, 0x20, 0x0D, 0x0A, 0x87, 0x0A };
        var jxl = Concat(signature, Box("xml ", padded), Box("xml ", padded), Box("jxlc", JxlCodestream()));

        var directories = Read(jxl, FileType.Jxl);

        Assert.Single(directories.OfType<XmpDirectory>());
    }

    [Fact]
    public void ReadsJxlCodestreamHeaderSplitOverPartialBoxes()
    {
        var codestream = JxlCodestream();
        var jxl = Concat(
            [0x00, 0x00, 0x00, 0x0C, 0x4A, 0x58, 0x4C, 0x20, 0x0D, 0x0A, 0x87, 0x0A],
            Box("ftyp", Ascii("jxl "), new byte[8]),
            Box("jxlp", UInt32Be(0), codestream.Take(2).ToArray()),
            Box("jxlp", UInt32Be(0x80000001), codestream.Skip(2).ToArray()));

        var directory = Assert.Single(Read(jxl, FileType.Jxl).OfType<JxlDirectory>());

        Assert.Equal(64, directory.GetInt32(JxlDirectory.TagImageWidth));
        Assert.Equal(64, directory.GetInt32(JxlDirectory.TagImageHeight));
        Assert.Equal(6, directory.GetInt32(JxlDirectory.TagOrientation));
    }

    [Fact]
    public void TruncatedFilesDoNotThrow()
    {
        foreach (var (bytes, type) in new (byte[], FileType)[]
        {
            (Concat(Ascii("FLV"), [1, 5], UInt32Be(9), UInt32Be(0), [18, 0, 1, 0]), FileType.Flv),
            (Concat(Ascii(".RMF"), UInt32Be(8), Ascii("CONT"), UInt32Be(100)), FileType.RealMedia),
            (Concat([0xFF, 0x4F, 0xFF, 0x51], new byte[6]), FileType.Jp2),
            (Concat(Ascii("FOVb"), new byte[10]), FileType.X3f),
            (Concat(Ascii("II"), UInt32Le(26), Ascii("HEAPCCDR"), new byte[12], UInt32Le(100)), FileType.Crw),
            (Concat(_asfHeaderGuid, new byte[8]), FileType.Asf),
        })
        {
            Assert.NotEmpty(Read(bytes, type));
        }
    }
}
