// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using MetadataExtractor.Formats.Exif.Makernotes;
using MetadataExtractor.Formats.Jpeg;

namespace MetadataExtractor.Formats.Exif;

/// <summary>Unit tests for <see cref="ExifReader"/>.</summary>
/// <author>Drew Noakes https://drewnoakes.com</author>
public sealed class ExifReaderTest
{
    #region Helpers

    public static IList<Directory> ProcessSegmentBytes(string filePath, JpegSegmentType type)
    {
        var segment = new JpegSegment(type, TestDataUtil.GetBytes(filePath), 0);

        return new ExifReader().ReadJpegSegments([segment]).ToList();
    }

    public static T ProcessSegmentBytes<T>(string filePath, JpegSegmentType type) where T : Directory
    {
        return ProcessSegmentBytes(filePath, type).OfType<T>().First();
    }

    #endregion

    [Fact]
    public void UnicodeUserCommentInBigEndianTiffPreservesNonLatinText()
    {
        byte[] comment = [.. "UNICODE\0"u8, 0xAC, 0, 0xAC, 0];
        byte[] tiff =
        [
            (byte)'M', (byte)'M', 0, 42, 0, 0, 0, 8,
            0, 1,
            0x87, 0x69, 0, 4, 0, 0, 0, 1, 0, 0, 0, 26, // Exif SubIFD
            0, 0, 0, 0,
            0, 1,
            0x92, 0x86, 0, 7, 0, 0, 0, (byte)comment.Length, 0, 0, 0, 44, // UserComment
            0, 0, 0, 0,
            .. comment
        ];

        var directories = new ExifReader().Extract(new ByteArrayReader(tiff), exifStartOffset: 0);
        var directory = Assert.Single(directories.OfType<ExifSubIfdDirectory>());

        Assert.Empty(directory.Errors);
        Assert.Equal("가가", directory.GetDescription(ExifDirectoryBase.TagUserComment));
        Assert.Equal(comment, directory.GetByteArray(ExifDirectoryBase.TagUserComment));
    }

    [Theory]
    [InlineData("Hårig sak", false)] // #313
    [InlineData("Rådjur", false)] // #313
    [InlineData("가가", false)] // 00 AC 00 AC is not a big-endian ASCII prefix.
    [InlineData("Diffusers ☛ YamerMIX NihilMania", true)] // metadata-extractor#699
    [InlineData("{\"a\":1}", false)] // #423
    [InlineData("中文", false)]
    [InlineData(" AB ", true)] // Some writers ignore the TIFF byte order.
    [InlineData("\uFEFF中文", true)]
    [InlineData("\uFEFF中文", false)]
    public void UnicodeUserCommentInLittleEndianTiff(string text, bool bigEndian)
    {
        var encoding = bigEndian ? Encoding.BigEndianUnicode : Encoding.Unicode;
        byte[] comment = [.. "UNICODE\0"u8, .. encoding.GetBytes(text)];
        byte[] tiff =
        [
            (byte)'I', (byte)'I', 42, 0, 8, 0, 0, 0,
            1, 0,
            0x69, 0x87, 4, 0, 1, 0, 0, 0, 26, 0, 0, 0, // Exif SubIFD
            0, 0, 0, 0,
            1, 0,
            0x86, 0x92, 7, 0, (byte)comment.Length, 0, 0, 0, 44, 0, 0, 0, // UserComment
            0, 0, 0, 0,
            .. comment
        ];
        var directories = new ExifReader().Extract(new ByteArrayReader(tiff), exifStartOffset: 0);
        var directory = Assert.Single(directories.OfType<ExifSubIfdDirectory>());

        Assert.Empty(directory.Errors);
        Assert.Equal(text.TrimStart('\uFEFF'), directory.GetDescription(ExifDirectoryBase.TagUserComment));
        Assert.Equal(comment, directory.GetByteArray(ExifDirectoryBase.TagUserComment));
    }

    [Theory]
    [InlineData(2, "A")] // ASCII
    [InlineData(7, "A\0B\0")] // Undefined
    public void OlympusCameraIdDescribesTiffFieldByType(int type, string expected)
    {
        byte[] tiff =
        [
            (byte)'I', (byte)'I', 42, 0, 8, 0, 0, 0,
            1, 0,
            0x69, 0x87, 4, 0, 1, 0, 0, 0, 26, 0, 0, 0, // Exif SubIFD
            0, 0, 0, 0,
            1, 0,
            0x7c, 0x92, 7, 0, 26, 0, 0, 0, 44, 0, 0, 0, // Makernote
            0, 0, 0, 0,
            .. "OLYMP\0\x01\0"u8,
            1, 0,
            0x09, 0x02, (byte)type, 0, 4, 0, 0, 0, (byte)'A', 0, (byte)'B', 0, // Camera ID
            0, 0, 0, 0
        ];
        var directories = new ExifReader().Extract(new ByteArrayReader(tiff), exifStartOffset: 0);
        var directory = Assert.Single(directories.OfType<OlympusMakernoteDirectory>());
        Assert.Empty(directory.Errors);
        Assert.Equal(expected, directory.GetDescription(OlympusMakernoteDirectory.TagCameraId));
    }

    [Theory]
    [InlineData("42\0other\0", "42", 42)]
    [InlineData("A\0other\0", "A", 65)]
    [InlineData("\0other\0", "", 0)]
    [InlineData("12345", "12345", 12345)]
    public void TiffAsciiRetainsAllBytesButConvertsOnlyTheFirstString(string field, string text, int number)
    {
        byte[] bytes = Encoding.ASCII.GetBytes(field);
        byte[] tiff =
        [
            (byte)'I', (byte)'I', 42, 0, 8, 0, 0, 0,
            1, 0,
            0x0e, 0x01, 2, 0, (byte)bytes.Length, 0, 0, 0, 26, 0, 0, 0, // ImageDescription, ASCII
            0, 0, 0, 0,
            .. bytes
        ];
        var directories = new ExifReader().Extract(new ByteArrayReader(tiff), exifStartOffset: 0);
        var directory = Assert.Single(directories.OfType<ExifIfd0Directory>());
        const int tag = ExifDirectoryBase.TagImageDescription;

        Assert.Empty(directory.Errors);
        Assert.Equal(bytes, directory.GetStringValue(tag).Bytes);
        Assert.Equal(bytes, directory.GetByteArray(tag));
        Assert.Equal(text, directory.GetString(tag));
        Assert.Equal(text, directory.GetString(tag, Encoding.ASCII));
        Assert.Equal(number, directory.GetInt32(tag));
        Assert.Equal((uint)number, directory.GetUInt32(tag));
    }

    [Fact]
    public void ReadJpegSegmentsWithNullDataThrows()
    {
        // ReSharper disable once AssignNullToNotNullAttribute
        Assert.Throws<ArgumentNullException>(() => new ExifReader().ReadJpegSegments(null!));
    }

    [Fact]
    public void LoadFujifilmJpeg()
    {
        var directory = ProcessSegmentBytes<ExifSubIfdDirectory>("Data/withExif.jpg.app1", JpegSegmentType.App1);

        Assert.Equal("80", directory.GetDescription(ExifDirectoryBase.TagIsoEquivalent));
    }

    [Fact]
    public void ReadJpegSegmentWithNoExifData()
    {
        var badExifSegment = new JpegSegment(JpegSegmentType.App1, [1, 2, 3, 4, 5, 6, 7, 8, 9, 10], offset: 0);
        var directories = new ExifReader().ReadJpegSegments([badExifSegment]);
        Assert.Empty(directories);
    }

    [Fact]
    public void CrashRegressionTest()
    {
        // This image was created via a resize in ACDSee.
        // It seems to have a reference to an IFD starting outside the data segment.
        // I've noticed that ACDSee reports a Comment for this image, yet ExifReader doesn't report one.
        var directory = ProcessSegmentBytes<ExifSubIfdDirectory>("Data/crash01.jpg.app1", JpegSegmentType.App1);
        Assert.True(directory.TagCount > 0);
    }

    [Fact]
    public void DateTime()
    {
        var directory = ProcessSegmentBytes<ExifIfd0Directory>("Data/manuallyAddedThumbnail.jpg.app1", JpegSegmentType.App1);
        Assert.Equal("2002:11:27 18:00:35", directory.GetString(ExifDirectoryBase.TagDateTime));
    }

    [Fact]
    public void ThumbnailXResolution()
    {
        var directory = ProcessSegmentBytes<ExifThumbnailDirectory>("Data/manuallyAddedThumbnail.jpg.app1", JpegSegmentType.App1);
        var rational = directory.GetRational(ExifDirectoryBase.TagXResolution);
        Assert.Equal(72, rational.Numerator);
        Assert.Equal(1, rational.Denominator);
    }

    [Fact]
    public void ThumbnailYResolution()
    {
        var directory = ProcessSegmentBytes<ExifThumbnailDirectory>("Data/manuallyAddedThumbnail.jpg.app1", JpegSegmentType.App1);
        var rational = directory.GetRational(ExifDirectoryBase.TagYResolution);
        Assert.Equal(72, rational.Numerator);
        Assert.Equal(1, rational.Denominator);
    }

    [Fact]
    public void ThumbnailOffset()
    {
        var directory = ProcessSegmentBytes<ExifThumbnailDirectory>("Data/manuallyAddedThumbnail.jpg.app1", JpegSegmentType.App1);
        Assert.Equal(192, directory.GetInt32(ExifThumbnailDirectory.TagThumbnailOffset));
    }

    [Fact]
    public void ThumbnailLength()
    {
        var directory = ProcessSegmentBytes<ExifThumbnailDirectory>("Data/manuallyAddedThumbnail.jpg.app1", JpegSegmentType.App1);
        Assert.Equal(2970, directory.GetInt32(ExifThumbnailDirectory.TagThumbnailLength));
    }

    [Fact]
    public void ThumbnailCompression()
    {
        var directory = ProcessSegmentBytes<ExifThumbnailDirectory>("Data/manuallyAddedThumbnail.jpg.app1", JpegSegmentType.App1);
        // 6 means JPEG compression
        Assert.Equal(6, directory.GetInt32(ExifDirectoryBase.TagCompression));
    }

    [Fact]
    public void StackOverflowOnRevisitationOfSameDirectory()
    {
        // An error has been discovered in Exif data segments where a directory is referenced
        // repeatedly.  Thanks to Alistair Dickie for providing the sample data used in this
        // unit test.
        var directories = ProcessSegmentBytes("Data/recursiveDirectories.jpg.app1", JpegSegmentType.App1);

        // Mostly we're just happy at this point that we didn't get stuck in an infinite loop.
        Assert.Equal(5, directories.Count);
    }

    [Fact]
    public void DifferenceImageAndThumbnailOrientations()
    {
        // This metadata contains different orientations for the thumbnail and the main image.
        // These values used to be merged into a single directory, causing errors.
        // This unit test demonstrates correct behavior.
        var directories = ProcessSegmentBytes("Data/repeatedOrientationTagWithDifferentValues.jpg.app1", JpegSegmentType.App1).ToList();

        var ifd0Directory = directories.OfType<ExifIfd0Directory>().First();
        var thumbnailDirectory = directories.OfType<ExifThumbnailDirectory>().First();
        Assert.NotNull(ifd0Directory);
        Assert.NotNull(thumbnailDirectory);
        Assert.Equal(1, ifd0Directory.GetInt32(ExifDirectoryBase.TagOrientation));
        Assert.Equal(8, thumbnailDirectory.GetInt32(ExifDirectoryBase.TagOrientation));
    }

    /*
    public void testUncompressedYCbCrThumbnail() throws Exception
    {
        String fileName = "withUncompressedYCbCrThumbnail.jpg";
        String thumbnailFileName = "withUncompressedYCbCrThumbnail.bmp";
        Metadata metadata = new ExifReader(new File(fileName)).extract();
        ExifSubIFDDirectory directory = (ExifSubIFDDirectory)metadata.getOrCreateDirectory(ExifSubIFDDirectory.class);
        directory.writeThumbnail(thumbnailFileName);

        fileName = "withUncompressedYCbCrThumbnail2.jpg";
        thumbnailFileName = "withUncompressedYCbCrThumbnail2.bmp";
        metadata = new ExifReader(new File(fileName)).extract();
        directory = (ExifSubIFDDirectory)metadata.getOrCreateDirectory(ExifSubIFDDirectory.class);
        directory.writeThumbnail(thumbnailFileName);
        fileName = "withUncompressedYCbCrThumbnail3.jpg";
        thumbnailFileName = "withUncompressedYCbCrThumbnail3.bmp";
        metadata = new ExifReader(new File(fileName)).extract();
        directory = (ExifSubIFDDirectory)metadata.getOrCreateDirectory(ExifSubIFDDirectory.class);
        directory.writeThumbnail(thumbnailFileName);
        fileName = "withUncompressedYCbCrThumbnail4.jpg";
        thumbnailFileName = "withUncompressedYCbCrThumbnail4.bmp";
        metadata = new ExifReader(new File(fileName)).extract();
        directory = (ExifSubIFDDirectory)metadata.getOrCreateDirectory(ExifSubIFDDirectory.class);
        directory.writeThumbnail(thumbnailFileName);
    }

    public void testUncompressedRGBThumbnail() throws Exception
    {
        String fileName = "withUncompressedRGBThumbnail.jpg";
        String thumbnailFileName = "withUncompressedRGBThumbnail.bmp";
        Metadata metadata = new ExifReader(new File(fileName)).extract();
        ExifSubIFDDirectory directory = (ExifSubIFDDirectory)metadata.getOrCreateDirectory(ExifSubIFDDirectory.class);
        directory.writeThumbnail(thumbnailFileName);
    }
    */
}
