// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using MetadataExtractor.Formats.Cr3;
using MetadataExtractor.Formats.Exif;
using MetadataExtractor.Formats.Exif.Makernotes;
using MetadataExtractor.Formats.FileType;
using MetadataExtractor.Formats.Xmp;

namespace MetadataExtractor.Formats.QuickTime;

public sealed class Cr3MetadataReaderTest
{
    private static readonly byte[] _canonUuid = [0x85, 0xC0, 0xB6, 0x87, 0x82, 0x0F, 0x11, 0xE0, 0x81, 0x11, 0xF4, 0xCE, 0x46, 0x2B, 0x6A, 0x48];
    private static readonly byte[] _previewUuid = [0xEA, 0xF4, 0x2B, 0x5E, 0x1C, 0x98, 0x4B, 0x88, 0xB9, 0xFB, 0xB7, 0xDC, 0x40, 0x6E, 0x4D, 0x16];
    private static readonly byte[] _xmpUuid = [0xBE, 0x7A, 0xCF, 0xCB, 0x97, 0xA9, 0x42, 0xE8, 0x9C, 0x71, 0x99, 0x94, 0x91, 0xE3, 0xAF, 0xAC];

    [Theory]
    [CombinatorialData]
    public void AutoDetectsCr3AndReadsAllMetadata(
        bool littleEndian, bool bigTiff, [CombinatorialValues(0, 1, 2)] int layout)
    {
        var extendedContainers = layout == 1;
        var extendedChildren = layout == 2;
        var payloads = CmtPayloads(littleEndian, bigTiff);
        var children = payloads.Select((payload, i) => Box($"CMT{i + 1}", payload, extendedChildren)).ToList();
        children.Add(Box("CNCV", Encoding.ASCII.GetBytes("CanonCR3 1.0\0ignored"), extendedChildren));
        children.Add(Box("THMB", Thumbnail(160, 120), extendedChildren));
        var movie = CanonMovie(Concat(children.ToArray()), extendedContainers);
        var preview = Box("uuid", Concat(_previewUuid, new byte[8],
            Box("PRVW", Preview(1620, 1080), !extendedContainers)), extendedContainers);
        using var stream = new MemoryStream(Concat(FileTypeBox(), movie, preview,
            XmpBox(extended: layout == 2, toEnd: layout == 1)));

        var directories = ImageMetadataReader.ReadMetadata(stream);

        AssertCmtMetadata(directories);
        var cr3 = Assert.Single(directories.OfType<Cr3Directory>());
        Assert.Equal("CR3", cr3.Name);
        Assert.Equal("CanonCR3 1.0", cr3.GetDescription(Cr3Directory.TagCompressorVersion));
        Assert.Equal(160, cr3.GetInt32(Cr3Directory.TagThumbnailWidth));
        Assert.Equal(120, cr3.GetInt32(Cr3Directory.TagThumbnailHeight));
        Assert.Equal(1620, cr3.GetInt32(Cr3Directory.TagPreviewWidth));
        Assert.Equal(1080, cr3.GetInt32(Cr3Directory.TagPreviewHeight));
        Assert.Equal(new[] { 1, 2, 3, 4, 5 }, cr3.Tags.Select(tag => tag.Type).OrderBy(tag => tag));
        Assert.Equal("Compressor Version", cr3.GetTagName(1));
        Assert.Equal("Thumbnail Width", cr3.GetTagName(2));
        Assert.Equal("Thumbnail Height", cr3.GetTagName(3));
        Assert.Equal("Preview Width", cr3.GetTagName(4));
        Assert.Equal("Preview Height", cr3.GetTagName(5));
        var fileType = Assert.Single(directories.OfType<QuickTimeFileTypeDirectory>());
        Assert.Equal("crx ", fileType.GetString(QuickTimeFileTypeDirectory.TagMajorBrand));
        Assert.Equal(1, fileType.GetInt32(QuickTimeFileTypeDirectory.TagMinorVersion));
        Assert.Equal(new[] { "crx ", "isom" }, fileType.GetStringArray(QuickTimeFileTypeDirectory.TagCompatibleBrands));
        Assert.Equal("CRX",
            Assert.Single(directories.OfType<FileTypeDirectory>()).GetString(FileTypeDirectory.TagDetectedFileTypeName));
        AssertXmp(directories);
        Assert.All(directories, directory => Assert.False(directory.HasError));
        Assert.Equal(stream.Length, stream.Position);
    }

    [Theory]
    [CombinatorialData]
    public void ReadsExtendedFileTypeBoxAndEofSizedPreview(bool extendedFileType, bool eofUuid)
    {
        // An EOF-sized PRVW really is the final box, including outside its UUID.
        using var stream = new MemoryStream(Concat(FileTypeBox(extended: extendedFileType), XmpBox(),
            Box("uuid", Concat(_previewUuid, new byte[8], Box("PRVW", Preview(2048, 1365), toEnd: true)), toEnd: eofUuid)));

        var directories = ImageMetadataReader.ReadMetadata(stream);

        var cr3 = Assert.Single(directories.OfType<Cr3Directory>());
        Assert.Equal(2048, cr3.GetInt32(Cr3Directory.TagPreviewWidth));
        Assert.Equal(1365, cr3.GetInt32(Cr3Directory.TagPreviewHeight));
        Assert.Equal("crx ", Assert.Single(directories.OfType<QuickTimeFileTypeDirectory>())
            .GetString(QuickTimeFileTypeDirectory.TagMajorBrand));
        AssertXmp(directories);
        Assert.All(directories, directory => Assert.False(directory.HasError));
        Assert.Equal(stream.Length, stream.Position);
    }

    [Theory]
    [CombinatorialData]
    public void MalformedCmtDoesNotConsumeGoodCmtOrTopLevelXmp(
        [CombinatorialValues(1, 2, 3, 4)] int cmt,
        [CombinatorialValues("byte-order", "marker", "truncated")] string corruption)
    {
        var payloads = CmtPayloads();
        payloads[cmt - 1] = corruption switch
        {
            "byte-order" => [(byte)'X', (byte)'X', 42, 0, 8, 0, 0, 0],
            "marker" => [(byte)'I', (byte)'I', 41, 0, 8, 0, 0, 0],
            _ => [(byte)'I', (byte)'I', 42, 0, 8, 0, 0]
        };
        var children = payloads.Select((payload, i) => Box($"CMT{i + 1}", payload)).ToArray();
        using var stream = new MemoryStream(Concat(CanonMovie(Concat(
            Concat(children), Box("CNCV", Encoding.ASCII.GetBytes("Following compressor\0")))), XmpBox()));

        var directories = QuickTimeMetadataReader.ReadMetadata(stream);

        var cr3 = Assert.Single(directories.OfType<Cr3Directory>());
        var error = Assert.Single(cr3.Errors);
        Assert.StartsWith(corruption == "truncated" ? $"Error reading CR3 CMT{cmt}:" : $"Error processing CR3 CMT{cmt}:", error);
        Assert.Equal("Following compressor", cr3.GetString(Cr3Directory.TagCompressorVersion));
        AssertCmtMetadata(directories, exceptCmt: cmt);
        AssertXmp(directories);
        Assert.Equal(stream.Length, stream.Position);
    }

    [Theory]
    [CombinatorialData]
    public void EmptyCanonAfInfoDoesNotAbortFollowingMetadata(bool littleEndian, bool bigTiff)
    {
        byte[][] payloads = CmtPayloads(littleEndian, bigTiff);
        payloads[2] = Tiff(littleEndian, bigTiff, (0x0012, []));
        using var stream = new MemoryStream(Concat(CanonMovie(Concat(payloads
            .Select((payload, i) => Box($"CMT{i + 1}", payload)).ToArray())), XmpBox()));

        IReadOnlyList<Directory> directories = QuickTimeMetadataReader.ReadMetadata(stream);

        var canon = Assert.Single(directories.OfType<CanonMakernoteDirectory>());
        Assert.Equal("Canon AF Info array is empty.", Assert.Single(canon.Errors));
        AssertCmtMetadata(directories, exceptCmt: 3);
        AssertXmp(directories);
        Assert.Equal(stream.Length, stream.Position);
    }

    [Theory]
    [InlineData(false, 0x80000000UL)]
    [InlineData(true, 0x80000000UL)]
    [InlineData(true, ulong.MaxValue)]
    public void UnsignedIfdOffsetOverflowRecordsCr3ErrorAndPreservesSiblings(bool bigTiff, ulong offset)
    {
        var payloads = CmtPayloads(bigTiff: bigTiff);
        WriteInteger(payloads[0], bigTiff ? 8 : 4, offset, bigTiff ? 8 : 4, littleEndian: true);
        using var stream = new MemoryStream(Concat(CanonMovie(Concat(payloads
            .Select((payload, i) => Box($"CMT{i + 1}", payload)).ToArray())), XmpBox()));

        var directories = QuickTimeMetadataReader.ReadMetadata(stream);

        var cr3 = Assert.Single(directories.OfType<Cr3Directory>());
        Assert.StartsWith("Error processing CR3 CMT1:", Assert.Single(cr3.Errors));
        Assert.False(Assert.Single(directories.OfType<ExifIfd0Directory>()).ContainsTag(ExifDirectoryBase.TagImageWidth));
        AssertCmtMetadata(directories, exceptCmt: 1);
        AssertXmp(directories);
        Assert.Equal(stream.Length, stream.Position);
    }

    [Theory]
    [CombinatorialData]
    public void FirstIfdOffsetCannotEscapeCmtIntoFollowingCmt(bool littleEndian, bool bigTiff)
    {
        var headerLength = bigTiff ? 16 : 8;
        var payload = Tiff(littleEndian, bigTiff, (0x0100, [640])).Take(headerLength).ToArray();
        // Without a bounded reader this points at CMT2's IFD, not an IFD in CMT1.
        WriteInteger(payload, bigTiff ? 8 : 4, (ulong)(headerLength + 8 + headerLength),
            bigTiff ? 8 : 4, littleEndian);
        using var stream = new MemoryStream(Concat(CanonMovie(Concat(Box("CMT1", payload),
            Box("CMT2", CmtPayloads(littleEndian, bigTiff)[1]))), XmpBox()));

        var directories = QuickTimeMetadataReader.ReadMetadata(stream);

        var ifd0 = Assert.Single(directories.OfType<ExifIfd0Directory>());
        Assert.False(ifd0.ContainsTag(ExifDirectoryBase.TagIsoEquivalent));
        Assert.False(ifd0.ContainsTag(ExifDirectoryBase.TagImageWidth));
        Assert.Contains(directories, directory => directory.HasError);
        Assert.Equal(320, Assert.Single(directories.OfType<ExifSubIfdDirectory>()).GetInt32(ExifDirectoryBase.TagIsoEquivalent));
        AssertXmp(directories);
        Assert.Equal(stream.Length, stream.Position);
    }

    [Theory]
    [CombinatorialData]
    public void ValuePointerCannotEscapeCmtIntoFollowingCmt(bool littleEndian, bool bigTiff)
    {
        var headerLength = bigTiff ? 16 : 8;
        var countLength = bigTiff ? 8 : 2;
        var entryLength = bigTiff ? 20 : 12;
        var pointerLength = bigTiff ? 8 : 4;
        var valueOffset = headerLength + countLength + (bigTiff ? 12 : 8);
        var payload = Tiff(littleEndian, bigTiff, (0x0100, [10, 20, 30, 40, 50]))
            .Take(headerLength + countLength + entryLength + pointerLength).ToArray();
        // The bogus external value begins in CMT2's inline ISO value.
        WriteInteger(payload, valueOffset, (ulong)(payload.Length + 8 + valueOffset), pointerLength, littleEndian);
        using var stream = new MemoryStream(Concat(CanonMovie(Concat(Box("CMT1", payload),
            Box("CMT2", CmtPayloads(littleEndian, bigTiff)[1]))), XmpBox()));

        var directories = QuickTimeMetadataReader.ReadMetadata(stream);

        var ifd0 = Assert.Single(directories.OfType<ExifIfd0Directory>());
        Assert.False(ifd0.ContainsTag(ExifDirectoryBase.TagImageWidth));
        Assert.Contains("Illegal TIFF tag pointer offset", ifd0.Errors);
        Assert.Equal(320, Assert.Single(directories.OfType<ExifSubIfdDirectory>()).GetInt32(ExifDirectoryBase.TagIsoEquivalent));
        AssertXmp(directories);
        Assert.Equal(stream.Length, stream.Position);
    }

    [Theory]
    [CombinatorialData]
    public void ShortThumbnailHeaderDoesNotConsumeFollowingCompressor(
        [CombinatorialValues(0, 4, 7)] int payloadLength, bool extended)
    {
        using var stream = new MemoryStream(Concat(CanonMovie(Concat(
            Box("THMB", new byte[payloadLength], extended),
            Box("CNCV", Encoding.ASCII.GetBytes("Following compressor\0"), extended)), extended), XmpBox()));

        var directories = QuickTimeMetadataReader.ReadMetadata(stream);

        var cr3 = Assert.Single(directories.OfType<Cr3Directory>());
        Assert.Equal("Invalid CR3 thumbnail header size.", Assert.Single(cr3.Errors));
        Assert.Equal("Following compressor", cr3.GetString(Cr3Directory.TagCompressorVersion));
        Assert.False(cr3.ContainsTag(Cr3Directory.TagThumbnailWidth));
        Assert.False(cr3.ContainsTag(Cr3Directory.TagThumbnailHeight));
        AssertXmp(directories);
        Assert.Equal(stream.Length, stream.Position);
    }

    [Fact]
    public void ReadsDimensionsAsUnsignedSixteenBitValuesIncludingZero()
    {
        using var stream = new MemoryStream(Concat(CanonMovie(Box("THMB", Thumbnail(0xFFFF, 0x8000))),
            Box("uuid", Concat(_previewUuid, new byte[8], Box("PRVW", Preview(0, 0xFFFF))))));

        var directories = QuickTimeMetadataReader.ReadMetadata(stream);

        var cr3 = Assert.Single(directories.OfType<Cr3Directory>());
        Assert.Equal(65535, cr3.GetInt32(Cr3Directory.TagThumbnailWidth));
        Assert.Equal(32768, cr3.GetInt32(Cr3Directory.TagThumbnailHeight));
        Assert.Equal(0, cr3.GetInt32(Cr3Directory.TagPreviewWidth));
        Assert.Equal(65535, cr3.GetInt32(Cr3Directory.TagPreviewHeight));
        Assert.False(cr3.HasError);
        Assert.Equal(stream.Length, stream.Position);
    }

    [Theory]
    [InlineData("", "")]
    [InlineData("A", "A")]
    [InlineData("\0ignored", "")]
    [InlineData("CanonCR3\0ignored", "CanonCR3")]
    [InlineData("\u00E9\0", "?")]
    public void CompressorIsBoundedNullTerminatedAscii(string payload, string expected)
    {
        using var stream = new MemoryStream(CanonMovie(Concat(
            Box("CNCV", Encoding.GetEncoding("iso-8859-1").GetBytes(payload)),
            Box("THMB", Thumbnail(160, 120)))));

        var directories = QuickTimeMetadataReader.ReadMetadata(stream);

        var cr3 = Assert.Single(directories.OfType<Cr3Directory>());
        Assert.Equal(expected, cr3.GetString(Cr3Directory.TagCompressorVersion));
        Assert.Equal(160, cr3.GetInt32(Cr3Directory.TagThumbnailWidth));
        Assert.Equal(120, cr3.GetInt32(Cr3Directory.TagThumbnailHeight));
        Assert.False(cr3.HasError);
        Assert.Equal(stream.Length, stream.Position);
    }

    [Theory]
    [CombinatorialData]
    public void CompressorUsesChunkedReadsAndPreservesFollowingMetadata(
        [CombinatorialValues(255, 256, 257, 65536)] int versionLength, bool terminated)
    {
        string version = new('V', versionLength);
        byte[] payload = Encoding.ASCII.GetBytes(version + (terminated ? "\0ignored" : ""));
        using var stream = new CountingReadStream(Concat(
            CanonMovie(Box("CNCV", payload)), XmpBox()),
            payloadStart: 8 + 8 + 16 + 8, payloadLength: payload.Length);

        IReadOnlyList<Directory> directories = QuickTimeMetadataReader.ReadMetadata(stream);

        var cr3 = Assert.Single(directories.OfType<Cr3Directory>());
        Assert.Equal(version, cr3.GetString(Cr3Directory.TagCompressorVersion));
        Assert.InRange(stream.SingleByteReads, 0, 64);
        Assert.InRange(stream.BufferedReads, 1, versionLength / 128 + 64);
        Assert.All(directories, directory => Assert.False(directory.HasError));
        AssertXmp(directories);
        Assert.Equal(stream.Length, stream.Position);
    }

#if NET8_0_OR_GREATER
    [Fact]
    public void EarlyCompressorTerminatorDoesNotAllocateForTheWholePayload()
    {
        byte[] payload = new byte[16 * 1024 * 1024];
        using var stream = new MemoryStream(CanonMovie(Concat(
            Box("CNCV", payload), Box("THMB", Thumbnail(160, 120)))));
        long before = GC.GetAllocatedBytesForCurrentThread();

        IReadOnlyList<Directory> directories = QuickTimeMetadataReader.ReadMetadata(stream);

        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        var cr3 = Assert.Single(directories.OfType<Cr3Directory>());
        Assert.Equal("", cr3.GetString(Cr3Directory.TagCompressorVersion));
        Assert.Equal(160, cr3.GetInt32(Cr3Directory.TagThumbnailWidth));
        Assert.Equal(120, cr3.GetInt32(Cr3Directory.TagThumbnailHeight));
        Assert.InRange(allocated, 0, 256 * 1024);
        Assert.False(cr3.HasError);
        Assert.Equal(stream.Length, stream.Position);
    }
#endif

    [Theory]
    [CombinatorialData]
    public void ShortPreviewPreambleDoesNotConsumeFollowingTopLevelMetadata(
        [CombinatorialValues(0, 7)] int payloadLength, bool extended)
    {
        using var stream = new MemoryStream(Concat(
            Box("uuid", Concat(_previewUuid, new byte[payloadLength]), extended),
            CanonMovie(Box("CNCV", Encoding.ASCII.GetBytes("Following compressor\0"))), XmpBox()));

        var directories = QuickTimeMetadataReader.ReadMetadata(stream);

        var cr3 = Assert.Single(directories.OfType<Cr3Directory>());
        Assert.Equal("Invalid CR3 preview preamble size.", Assert.Single(cr3.Errors));
        Assert.Equal("Following compressor", cr3.GetString(Cr3Directory.TagCompressorVersion));
        Assert.False(cr3.ContainsTag(Cr3Directory.TagPreviewWidth));
        Assert.False(cr3.ContainsTag(Cr3Directory.TagPreviewHeight));
        AssertXmp(directories);
        Assert.Equal(stream.Length, stream.Position);
    }

    [Theory]
    [CombinatorialData]
    public void ShortPreviewHeaderDoesNotConsumeFollowingPreview(
        [CombinatorialValues(0, 5, 9)] int payloadLength, bool extended)
    {
        using var stream = new MemoryStream(Concat(Box("uuid", Concat(_previewUuid, new byte[8],
            Box("PRVW", new byte[payloadLength], extended),
            Box("PRVW", Preview(1234, 567), extended)), extended), XmpBox()));

        var directories = QuickTimeMetadataReader.ReadMetadata(stream);

        var cr3 = Assert.Single(directories.OfType<Cr3Directory>());
        Assert.Equal("Invalid CR3 preview header size.", Assert.Single(cr3.Errors));
        Assert.Equal(1234, cr3.GetInt32(Cr3Directory.TagPreviewWidth));
        Assert.Equal(567, cr3.GetInt32(Cr3Directory.TagPreviewHeight));
        AssertXmp(directories);
        Assert.Equal(stream.Length, stream.Position);
    }

    [Fact]
    public void SkipsUnknownPreviewChildrenBeforeReadingPrvw()
    {
        using var stream = new MemoryStream(Concat(Box("uuid", Concat(_previewUuid, new byte[8],
            Box("JUNK", Preview(1, 2)), Box("PRVW", Preview(1620, 1080), extended: true))), XmpBox()));

        var directories = QuickTimeMetadataReader.ReadMetadata(stream);

        var cr3 = Assert.Single(directories.OfType<Cr3Directory>());
        Assert.Equal(1620, cr3.GetInt32(Cr3Directory.TagPreviewWidth));
        Assert.Equal(1080, cr3.GetInt32(Cr3Directory.TagPreviewHeight));
        Assert.False(cr3.HasError);
        AssertXmp(directories);
    }

    [Theory]
    [InlineData("no-children")]
    [InlineData("unknown-type")]
    [InlineData("small")]
    [InlineData("overrun")]
    [InlineData("extended-small")]
    [InlineData("extended-overrun")]
    [InlineData("truncated-extended")]
    [InlineData("truncated-header")]
    public void InvalidPreviewBoxIsBoundedAndPreservesFollowingXmp(string corruption)
    {
        var extended = corruption.StartsWith("extended", StringComparison.Ordinal);
        var child = Box(corruption == "unknown-type" ? "JUNK" : "PRVW", Preview(1, 2), extended);
        switch (corruption)
        {
            case "no-children":
                child = [];
                break;
            case "small":
                WriteInteger(child, 0, 7, 4);
                break;
            case "overrun":
                WriteInteger(child, 0, (ulong)child.Length + 1, 4);
                break;
            case "extended-small":
                WriteInteger(child, 8, 15, 8);
                break;
            case "extended-overrun":
                WriteInteger(child, 8, (ulong)child.Length + 1, 8);
                break;
            case "truncated-extended":
                child = Box("PRVW", [], extended: true).Take(8).ToArray();
                break;
            case "truncated-header":
                child = child.Take(7).ToArray();
                break;
        }
        using var stream = new MemoryStream(Concat(Box("uuid", Concat(_previewUuid, new byte[8], child)), XmpBox()));

        var directories = QuickTimeMetadataReader.ReadMetadata(stream);

        var cr3 = Assert.Single(directories.OfType<Cr3Directory>());
        Assert.Equal("CR3 preview UUID does not contain a valid PRVW box.", Assert.Single(cr3.Errors));
        Assert.False(cr3.ContainsTag(Cr3Directory.TagPreviewWidth));
        Assert.False(cr3.ContainsTag(Cr3Directory.TagPreviewHeight));
        AssertXmp(directories);
        Assert.Equal(stream.Length, stream.Position);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(15)]
    public void ShortCanonUuidHeaderDoesNotConsumeFollowingUuid(int payloadLength)
    {
        using var stream = new MemoryStream(Concat(Box("moov", Concat(
            Box("uuid", new byte[payloadLength]),
            Box("uuid", Concat(_canonUuid, Box("CNCV", Encoding.ASCII.GetBytes("Following compressor\0")))))), XmpBox()));

        var directories = QuickTimeMetadataReader.ReadMetadata(stream);

        Assert.Equal("Invalid UUID atom size.",
            Assert.Single(Assert.Single(directories.OfType<QuickTimeMetadataHeaderDirectory>()).Errors));
        var cr3 = Assert.Single(directories.OfType<Cr3Directory>());
        Assert.Equal("Following compressor", cr3.GetString(Cr3Directory.TagCompressorVersion));
        Assert.False(cr3.HasError);
        AssertXmp(directories);
        Assert.Equal(stream.Length, stream.Position);
    }

    [Theory]
    [CombinatorialData]
    public void SkipsThumbnailAndPreviewJpegBytesWithoutReadingThem(bool extended)
    {
        const int JpegLength = 128 * 1024;
        var headerLength = extended ? 16 : 8;
        var movie = CanonMovie(Concat(
            Box("THMB", Concat(Thumbnail(160, 120, JpegLength), new byte[JpegLength]), extended),
            Box("CNCV", Encoding.ASCII.GetBytes("Following compressor\0"), extended)), extended);
        var preview = Box("uuid", Concat(_previewUuid, new byte[8],
            Box("PRVW", Concat(Preview(1620, 1080, JpegLength), new byte[JpegLength]), extended)), extended);
        using var stream = new PayloadGuardStream(Concat(movie, preview, XmpBox()),
            (3 * headerLength + 16 + 16, JpegLength),
            (movie.Length + 2 * headerLength + 16 + 8 + 16, JpegLength));

        var directories = QuickTimeMetadataReader.ReadMetadata(stream);

        var cr3 = Assert.Single(directories.OfType<Cr3Directory>());
        Assert.Equal(160, cr3.GetInt32(Cr3Directory.TagThumbnailWidth));
        Assert.Equal(120, cr3.GetInt32(Cr3Directory.TagThumbnailHeight));
        Assert.Equal(1620, cr3.GetInt32(Cr3Directory.TagPreviewWidth));
        Assert.Equal(1080, cr3.GetInt32(Cr3Directory.TagPreviewHeight));
        Assert.Equal("Following compressor", cr3.GetString(Cr3Directory.TagCompressorVersion));
        Assert.False(cr3.HasError);
        AssertXmp(directories);
        Assert.Equal(stream.Length, stream.Position);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void OrdinaryQuickTimeAndUnknownUuidsDoNotCreateCr3Directory(int scenario)
    {
        // Matching only a prefix of either known UUID must not enable CR3 parsing.
        var unknownUuid = (byte[])(scenario == 1 ? _previewUuid : _canonUuid).Clone();
        unknownUuid[15] ^= 1;
        var unknown = Box("uuid", Concat(unknownUuid, Box("THMB", Thumbnail(1, 2)), Box("CMT1", CmtPayloads()[0])));
        var metadata = scenario switch
        {
            1 => unknown,
            2 => Box("moov", unknown),
            3 => CanonMovie([]),
            _ => Box("free", [])
        };
        using var stream = new MemoryStream(Concat(FileTypeBox(majorBrand: "qt  "), metadata, XmpBox()));

        var directories = QuickTimeMetadataReader.ReadMetadata(stream);

        Assert.Empty(directories.OfType<Cr3Directory>());
        Assert.Empty(directories.OfType<ExifIfd0Directory>());
        Assert.Equal("qt  ", Assert.Single(directories.OfType<QuickTimeFileTypeDirectory>())
            .GetString(QuickTimeFileTypeDirectory.TagMajorBrand));
        AssertXmp(directories);
        Assert.All(directories, directory => Assert.False(directory.HasError));
        Assert.Equal(stream.Length, stream.Position);
    }

    [Fact]
    public void ValidCmtAloneDoesNotEagerlyCreateCr3Directory()
    {
        using var stream = new MemoryStream(CanonMovie(Box("CMT1", CmtPayloads()[0])));

        var directories = QuickTimeMetadataReader.ReadMetadata(stream);

        Assert.Equal(640, Assert.Single(directories.OfType<ExifIfd0Directory>()).GetInt32(ExifDirectoryBase.TagImageWidth));
        Assert.Empty(directories.OfType<Cr3Directory>());
        Assert.All(directories, directory => Assert.False(directory.HasError));
    }

    [Theory]
    [CombinatorialData]
    public void OversizedPayloadIsSkippedWithoutBufferingOrLosingSiblings(
        [CombinatorialValues("CMT1", "CMT2", "CMT3", "CMT4", "CNCV")] string type,
        [CombinatorialValues(16L * 1024 * 1024 + 1, (long)int.MaxValue + 1)] long payloadLength)
    {
        var following = Box("CNCV", Encoding.ASCII.GetBytes("Following compressor\0"));
        var movie = Box("moov", [], extended: true);
        var uuid = Box("uuid", [], extended: true);
        var oversized = Box(type, [], extended: true);
        WriteInteger(oversized, 8, (ulong)payloadLength + 16, 8);
        var containerLength = (ulong)(movie.Length + uuid.Length + _canonUuid.Length
            + oversized.Length + payloadLength + following.Length);
        WriteInteger(movie, 8, containerLength, 8);
        WriteInteger(uuid, 8, containerLength - (ulong)movie.Length, 8);
        using var stream = new SparsePayloadStream(Concat(movie, uuid, _canonUuid, oversized),
            payloadLength, Concat(following, XmpBox()));

        var directories = QuickTimeMetadataReader.ReadMetadata(stream);

        var cr3 = Assert.Single(directories.OfType<Cr3Directory>());
        Assert.Equal(type == "CNCV" ? "CR3 compressor version exceeds the 16 MiB limit."
            : $"CR3 {type} payload exceeds the 16 MiB limit.", Assert.Single(cr3.Errors));
        Assert.Equal("Following compressor", cr3.GetString(Cr3Directory.TagCompressorVersion));
        AssertXmp(directories);
        Assert.Equal(stream.Length, stream.Position);
    }

    [Theory]
    [CombinatorialData]
    public void ReadsPayloadAtMetadataLimit(
        [CombinatorialValues("CMT1", "CNCV")] string type)
    {
        const int PayloadLength = 16 * 1024 * 1024;
        var payload = new byte[PayloadLength];
        var prefix = type == "CMT1" ? CmtPayloads()[0] : Encoding.ASCII.GetBytes("CanonCR3\0");
        prefix.CopyTo(payload, 0);
        using var stream = new MemoryStream(Concat(CanonMovie(Box(type, payload)), XmpBox()));

        var directories = QuickTimeMetadataReader.ReadMetadata(stream);

        if (type == "CMT1")
            Assert.Equal(640, Assert.Single(directories.OfType<ExifIfd0Directory>()).GetInt32(ExifDirectoryBase.TagImageWidth));
        else
            Assert.Equal("CanonCR3", Assert.Single(directories.OfType<Cr3Directory>()).GetString(Cr3Directory.TagCompressorVersion));
        Assert.All(directories, directory => Assert.False(directory.HasError));
        AssertXmp(directories);
        Assert.Equal(stream.Length, stream.Position);
    }

    private static void AssertCmtMetadata(IReadOnlyList<Directory> directories, int exceptCmt = 0)
    {
        if (exceptCmt != 1)
        {
            var ifd0 = Assert.Single(directories.OfType<ExifIfd0Directory>());
            Assert.Equal(640, ifd0.GetInt32(ExifDirectoryBase.TagImageWidth));
            Assert.Equal(480, ifd0.GetInt32(ExifDirectoryBase.TagImageHeight));
            Assert.Null(ifd0.Parent);
            Assert.False(ifd0.HasError);
        }
        if (exceptCmt != 2)
        {
            var subIfd = Assert.Single(directories.OfType<ExifSubIfdDirectory>());
            Assert.Equal(320, subIfd.GetInt32(ExifDirectoryBase.TagIsoEquivalent));
            Assert.Same(directories.OfType<ExifIfd0Directory>().SingleOrDefault(), subIfd.Parent);
            Assert.False(subIfd.HasError);
        }
        if (exceptCmt != 3)
        {
            var canon = Assert.Single(directories.OfType<CanonMakernoteDirectory>());
            Assert.Equal("CR3+JPEG", canon.GetDescription(CanonMakernoteDirectory.CameraSettings.TagRecordMode));
            Assert.Equal("Enable", canon.GetDescription(CanonMakernoteDirectory.CameraSettings.TagFocusBracketing));
            Assert.Equal("-2", canon.GetDescription(CanonMakernoteDirectory.CameraSettings.TagClarity));
            Assert.Equal("On", canon.GetDescription(CanonMakernoteDirectory.CameraSettings.TagHdrPq));
            Assert.Equal("Zoom", canon.GetDescription(CanonMakernoteDirectory.FocalLength.TagFocalType));
            Assert.Same(directories.OfType<ExifSubIfdDirectory>().SingleOrDefault(), canon.Parent);
            Assert.False(canon.HasError);
        }
        if (exceptCmt != 4)
        {
            var gps = Assert.Single(directories.OfType<GpsDirectory>());
            Assert.Equal("Sea level", gps.GetDescription(GpsDirectory.TagAltitudeRef));
            Assert.Same(directories.OfType<ExifIfd0Directory>().SingleOrDefault(), gps.Parent);
            Assert.False(gps.HasError);
        }
    }

    private static void AssertXmp(IReadOnlyList<Directory> directories)
    {
        var xmp = Assert.Single(directories.OfType<XmpDirectory>());
        Assert.Equal("3", xmp.GetXmpProperties()["xmp:Rating"]);
        Assert.Equal(1, xmp.GetInt32(XmpDirectory.TagXmpValueCount));
        Assert.False(xmp.HasError);
    }

    private static byte[][] CmtPayloads(bool littleEndian = true, bool bigTiff = false)
    {
        var settings = new ushort[0x35];
        settings[9] = 13;
        settings[0x32] = 1;
        settings[0x33] = 0xFFFE;
        settings[0x34] = 1;
        return
        [
            Tiff(littleEndian, bigTiff, (0x0100, [640]), (0x0101, [480])),
            Tiff(littleEndian, bigTiff, (0x8827, [320])),
            Tiff(littleEndian, bigTiff, (0x0001, settings), (0x0002, [2, 50, 0, 0])),
            Tiff(littleEndian, bigTiff, (0x0005, [0]))
        ];
    }

    private static byte[] Tiff(bool littleEndian, bool bigTiff, params (ushort Tag, ushort[] Values)[] entries)
    {
        var headerLength = bigTiff ? 16 : 8;
        var countLength = bigTiff ? 8 : 2;
        var entryLength = bigTiff ? 20 : 12;
        var pointerLength = bigTiff ? 8 : 4;
        var inlineLength = bigTiff ? 8 : 4;
        var dataOffset = headerLength + countLength + entries.Length * entryLength + pointerLength;
        var externalLength = entries.Sum(entry => entry.Values.Length * 2 > inlineLength ? entry.Values.Length * 2 : 0);
        var bytes = new byte[dataOffset + externalLength];
        bytes[0] = bytes[1] = (byte)(littleEndian ? 'I' : 'M');
        WriteInteger(bytes, 2, bigTiff ? 43UL : 42UL, 2, littleEndian);
        if (bigTiff)
            WriteInteger(bytes, 4, 8, 2, littleEndian);
        WriteInteger(bytes, bigTiff ? 8 : 4, (ulong)headerLength, pointerLength, littleEndian);
        WriteInteger(bytes, headerLength, (ulong)entries.Length, countLength, littleEndian);
        for (var i = 0; i < entries.Length; i++)
        {
            var entryOffset = headerLength + countLength + i * entryLength;
            var (tag, values) = entries[i];
            WriteInteger(bytes, entryOffset, tag, 2, littleEndian);
            WriteInteger(bytes, entryOffset + 2, 3, 2, littleEndian); // SHORT
            WriteInteger(bytes, entryOffset + 4, (ulong)values.Length, bigTiff ? 8 : 4, littleEndian);
            var valueOffset = entryOffset + (bigTiff ? 12 : 8);
            if (values.Length * 2 > inlineLength)
            {
                WriteInteger(bytes, valueOffset, (ulong)dataOffset, pointerLength, littleEndian);
                valueOffset = dataOffset;
                dataOffset += values.Length * 2;
            }
            for (var j = 0; j < values.Length; j++)
                WriteInteger(bytes, valueOffset + j * 2, values[j], 2, littleEndian);
        }
        return bytes;
    }

    private static byte[] Thumbnail(ushort width, ushort height, uint jpegLength = 0)
    {
        var bytes = new byte[16];
        WriteInteger(bytes, 0, 0x01020304, 4);
        WriteInteger(bytes, 4, width, 2);
        WriteInteger(bytes, 6, height, 2);
        WriteInteger(bytes, 8, jpegLength, 4);
        return bytes;
    }

    private static byte[] Preview(ushort width, ushort height, uint jpegLength = 0)
    {
        var bytes = new byte[16];
        WriteInteger(bytes, 0, 0x01020304, 4);
        WriteInteger(bytes, 4, 0x0506, 2);
        WriteInteger(bytes, 6, width, 2);
        WriteInteger(bytes, 8, height, 2);
        WriteInteger(bytes, 12, jpegLength, 4);
        return bytes;
    }

    private static byte[] CanonMovie(byte[] children, bool extended = false) =>
        Box("moov", Box("uuid", Concat(_canonUuid, children), extended), extended);

    private static byte[] FileTypeBox(bool extended = false, string majorBrand = "crx ") =>
        Box("ftyp", Concat(Encoding.ASCII.GetBytes(majorBrand), [0, 0, 0, 1], Encoding.ASCII.GetBytes("crx isom")), extended);

    private static byte[] XmpBox(bool extended = false, bool toEnd = false) =>
        Box("uuid", Concat(_xmpUuid, Encoding.UTF8.GetBytes(
            "<x:xmpmeta xmlns:x='adobe:ns:meta/'><rdf:RDF xmlns:rdf='http://www.w3.org/1999/02/22-rdf-syntax-ns#'>" +
            "<rdf:Description rdf:about='' xmlns:xmp='http://ns.adobe.com/xap/1.0/' xmp:Rating='3'/>" +
            "</rdf:RDF></x:xmpmeta>")), extended, toEnd);

    private static byte[] Box(string type, byte[] payload, bool extended = false, bool toEnd = false)
    {
        var headerLength = extended ? 16 : 8;
        var bytes = new byte[headerLength + payload.Length];
        WriteInteger(bytes, 0, extended ? 1UL : toEnd ? 0UL : (ulong)bytes.Length, 4);
        Encoding.ASCII.GetBytes(type).CopyTo(bytes, 4);
        if (extended)
            WriteInteger(bytes, 8, (ulong)bytes.Length, 8);
        payload.CopyTo(bytes, headerLength);
        return bytes;
    }

    private static byte[] Concat(params byte[][] arrays) => arrays.SelectMany(array => array).ToArray();

    private static void WriteInteger(byte[] bytes, int offset, ulong value, int length, bool littleEndian = false)
    {
        for (var i = 0; i < length; i++)
            bytes[offset + i] = (byte)(value >> ((littleEndian ? i : length - i - 1) * 8));
    }

    private sealed class SparsePayloadStream(byte[] prefix, long payloadLength, byte[] suffix) : Stream
    {
        public override bool CanRead => true;
        public override bool CanSeek => true;
        public override bool CanWrite => false;
        public override long Length => prefix.Length + payloadLength + suffix.Length;
        public override long Position { get; set; }

        public override int Read(byte[] buffer, int offset, int count)
        {
            if (Position >= Length)
                return 0;

            byte[] source;
            int sourceOffset;
            if (Position < prefix.Length)
            {
                source = prefix;
                sourceOffset = (int)Position;
            }
            else
            {
                Assert.True(Position >= prefix.Length + payloadLength, "Oversized payload must be skipped, not read.");
                source = suffix;
                sourceOffset = (int)(Position - prefix.Length - payloadLength);
            }

            count = Math.Min(count, source.Length - sourceOffset);
            Array.Copy(source, sourceOffset, buffer, offset, count);
            Position += count;
            return count;
        }

        public override long Seek(long offset, SeekOrigin origin)
        {
            Position = origin switch
            {
                SeekOrigin.Begin => offset,
                SeekOrigin.Current => Position + offset,
                SeekOrigin.End => Length + offset,
                _ => throw new ArgumentOutOfRangeException(nameof(origin))
            };
            return Position;
        }

        public override void Flush() => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }

    private sealed class CountingReadStream(byte[] bytes, long payloadStart, int payloadLength) : MemoryStream(bytes)
    {
        public int SingleByteReads { get; private set; }
        public int BufferedReads { get; private set; }

        private bool InPayload => Position >= payloadStart && Position < payloadStart + payloadLength;

        public override int ReadByte()
        {
            if (InPayload)
                SingleByteReads++;
            return base.ReadByte();
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            if (InPayload)
                BufferedReads++;
            return base.Read(buffer, offset, count);
        }

#if NET8_0_OR_GREATER
        public override int Read(Span<byte> buffer)
        {
            if (InPayload)
                BufferedReads++;
            return base.Read(buffer);
        }
#endif
    }

    private sealed class PayloadGuardStream(byte[] bytes, params (long Start, int Length)[] guarded) : MemoryStream(bytes)
    {
        private void AssertReadable(int count)
        {
            foreach (var (start, length) in guarded)
                Assert.False(Position < start + length && Position + count > start, "JPEG payload must be skipped, not read.");
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            AssertReadable(count);
            return base.Read(buffer, offset, count);
        }

        public override int ReadByte()
        {
            AssertReadable(1);
            return base.ReadByte();
        }

#if NET8_0_OR_GREATER
        public override int Read(Span<byte> buffer)
        {
            AssertReadable(buffer.Length);
            return base.Read(buffer);
        }
#endif
    }
}
