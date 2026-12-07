// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using MetadataExtractor.Formats.Exif.Makernotes;

namespace MetadataExtractor.Formats.Exif;

/// <summary>Unit tests for <see cref="PentaxType2MakernoteDescriptor"/>.</summary>
public sealed class PentaxType2MakernoteDescriptorTest
{
    private static (PentaxType2MakernoteDirectory, PentaxType2MakernoteDescriptor) Create()
    {
        var directory = new PentaxType2MakernoteDirectory();
        return (directory, new PentaxType2MakernoteDescriptor(directory));
    }

    [Theory]
    [InlineData(PentaxType2MakernoteDirectory.TagQuality, 2, "Best")]
    [InlineData(PentaxType2MakernoteDirectory.TagQuality, 99, "Unknown (99)")]
    [InlineData(PentaxType2MakernoteDirectory.TagMeteringMode, 2, "Spot")]
    [InlineData(PentaxType2MakernoteDirectory.TagWhiteBalance, 0xffff, "User-Selected")]
    [InlineData(PentaxType2MakernoteDirectory.TagWhiteBalanceMode, 10, "Auto (Cloudy)")]
    [InlineData(PentaxType2MakernoteDirectory.TagColorSpace, 1, "Adobe RGB")]
    [InlineData(PentaxType2MakernoteDirectory.TagAELock, 1, "On")]
    [InlineData(PentaxType2MakernoteDirectory.TagSaturation, 4, "+1 (medium high)")]
    [InlineData(PentaxType2MakernoteDirectory.TagBlueBalance, 512, "2")]
    [InlineData(PentaxType2MakernoteDirectory.TagDigitalZoom, 150, "1.5")]
    [InlineData(PentaxType2MakernoteDirectory.TagExposureCompensation, 53, "+0.3")]
    [InlineData(PentaxType2MakernoteDirectory.TagExposureCompensation, 50, "0")]
    [InlineData(PentaxType2MakernoteDirectory.TagSensitivityAdjust, 45, "-0.5")]
    [InlineData(PentaxType2MakernoteDirectory.TagCameraTemperature, 0xfb, "-5 C")]
    [InlineData(PentaxType2MakernoteDirectory.TagPentaxModelId, 76830, "K10D")]
    [InlineData(PentaxType2MakernoteDirectory.TagIso, 12, "400")]
    [InlineData(PentaxType2MakernoteDirectory.TagIso, 65535, "Auto")]
    [InlineData(PentaxType2MakernoteDirectory.TagImageTone, 4, "Vibrant")]
    [InlineData(PentaxType2MakernoteDirectory.TagHometownCity, 56, "Tokyo")]
    [InlineData(PentaxType2MakernoteDirectory.TagPentaxImageSize, 10, "3264x2448")]
    [InlineData(PentaxType2MakernoteDirectory.TagHDF, 2, "Red Filter")]
    [InlineData(PentaxType2MakernoteDirectory.TagAspectRatio, 99, "Unknown (99)")]
    public void ScalarDescriptions(int tag, int value, string expected)
    {
        var (directory, descriptor) = Create();
        directory.Set(tag, value);
        Assert.Equal(expected, descriptor.GetDescription(tag));
    }

    [Fact]
    public void ArrayDescriptions()
    {
        var (directory, descriptor) = Create();
        directory.Set(PentaxType2MakernoteDirectory.TagPentaxVersion, new byte[] { 12, 3, 2, 0 });
        directory.Set(PentaxType2MakernoteDirectory.TagPreviewImageSize, new ushort[] { 640, 480 });
        directory.Set(PentaxType2MakernoteDirectory.TagContrast, new ushort[] { 2, 0 });

        directory.Set(PentaxType2MakernoteDirectory.TagCropMode, new ushort[] { 0, 5, 0 });
        directory.Set(PentaxType2MakernoteDirectory.TagSnapFocusDistance, new byte[] { 3, 0, 2 });

        Assert.Equal("Medium", descriptor.GetDescription(PentaxType2MakernoteDirectory.TagCropMode));
        Assert.Equal("2 m - DOF2", descriptor.GetDescription(PentaxType2MakernoteDirectory.TagSnapFocusDistance));
        Assert.Equal("12.3.2.0", descriptor.GetDescription(PentaxType2MakernoteDirectory.TagPentaxVersion));
        Assert.Equal("640x480", descriptor.GetDescription(PentaxType2MakernoteDirectory.TagPreviewImageSize));
        Assert.Equal("+2 (high)", descriptor.GetDescription(PentaxType2MakernoteDirectory.TagContrast));
    }
}
