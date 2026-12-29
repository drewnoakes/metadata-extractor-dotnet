// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using MetadataExtractor.Formats.Exif.Makernotes;
using CameraSettings = MetadataExtractor.Formats.Exif.Makernotes.CanonMakernoteDirectory.CameraSettings;
using FocalLength = MetadataExtractor.Formats.Exif.Makernotes.CanonMakernoteDirectory.FocalLength;

namespace MetadataExtractor.Formats.Exif;

/// <summary>Unit tests for <see cref="CanonMakernoteDescriptor"/>.</summary>
/// <author>Drew Noakes https://drewnoakes.com</author>
public sealed class CanonMakernoteDescriptorTest
{
    [Fact, UseCulture("en-GB")]
    public void GetFlashBiasDescription()
    {
        var directory = new CanonMakernoteDirectory();
        var descriptor = new CanonMakernoteDescriptor(directory);
        // set and check values
        directory.Set(FocalLength.TagFlashBias, 0xFFC0);
        Assert.Equal("-2.0 EV", descriptor.GetDescription(FocalLength.TagFlashBias));
        directory.Set(FocalLength.TagFlashBias, 0xffd4);
        Assert.Equal("-1.375 EV", descriptor.GetDescription(FocalLength.TagFlashBias));
        directory.Set(FocalLength.TagFlashBias, 0x0000);
        Assert.Equal("0.0 EV", descriptor.GetDescription(FocalLength.TagFlashBias));
        directory.Set(FocalLength.TagFlashBias, 0x000c);
        Assert.Equal("0.375 EV", descriptor.GetDescription(FocalLength.TagFlashBias));
        directory.Set(FocalLength.TagFlashBias, 0x0010);
        Assert.Equal("0.5 EV", descriptor.GetDescription(FocalLength.TagFlashBias));
        directory.Set(FocalLength.TagFlashBias, 0x0014);
        Assert.Equal("0.625 EV", descriptor.GetDescription(FocalLength.TagFlashBias));
        directory.Set(FocalLength.TagFlashBias, 0x0020);
        Assert.Equal("1.0 EV", descriptor.GetDescription(FocalLength.TagFlashBias));
        directory.Set(FocalLength.TagFlashBias, 0x0030);
        Assert.Equal("1.5 EV", descriptor.GetDescription(FocalLength.TagFlashBias));
        directory.Set(FocalLength.TagFlashBias, 0x0034);
        Assert.Equal("1.625 EV", descriptor.GetDescription(FocalLength.TagFlashBias));
        directory.Set(FocalLength.TagFlashBias, 0x0040);
        Assert.Equal("2.0 EV", descriptor.GetDescription(FocalLength.TagFlashBias));
    }

    [Fact]
    public void DecodesNewCameraSettingsAndFocalArraySlots()
    {
        var settings = new ushort[0x35];
        settings[0x2F] = 0; // This is not the focus-bracketing slot.
        settings[0x32] = 1;
        settings[0x33] = 0xFFFE;
        settings[0x34] = 1;
        var directory = new CanonMakernoteDirectory();
        directory.Set(0x0001, settings);
        directory.Set(0x0002, new ushort[] { 2, 50, 0, 0 });
        var descriptor = new CanonMakernoteDescriptor(directory);

        Assert.Equal(0xC132, CameraSettings.TagFocusBracketing);
        Assert.Equal(0xC133, CameraSettings.TagClarity);
        Assert.Equal(0xC134, CameraSettings.TagHdrPq);
        Assert.Equal(0xC200, FocalLength.TagFocalType);
        Assert.Equal("Focus Bracketing", directory.GetTagName(CameraSettings.TagFocusBracketing));
        Assert.Equal("Clarity", directory.GetTagName(CameraSettings.TagClarity));
        Assert.Equal("HDR PQ", directory.GetTagName(CameraSettings.TagHdrPq));
        Assert.Equal("Focal Type", directory.GetTagName(FocalLength.TagFocalType));
        Assert.Equal("Enable", descriptor.GetFocusBracketingDescription());
        Assert.Equal("-2", descriptor.GetClarityDescription());
        Assert.Equal("On", descriptor.GetHdrPqDescription());
        Assert.Equal("Zoom", descriptor.GetFocalTypeDescription());
        Assert.Equal("Enable", descriptor.GetDescription(0xC132));
        Assert.Equal("-2", descriptor.GetDescription(0xC133));
        Assert.Equal("On", descriptor.GetDescription(0xC134));
        Assert.Equal("Zoom", descriptor.GetDescription(0xC200));
        Assert.False(directory.ContainsTag(0x0001));
        Assert.False(directory.ContainsTag(0x0002));
    }

    [Theory]
    [InlineData(0, "Disable")]
    [InlineData(1, "Enable")]
    [InlineData(2, "Unknown (2)")]
    public void DescribesFocusBracketing(ushort value, string expected)
    {
        var descriptor = new CanonMakernoteDescriptor(CameraSettingsDirectory(CameraSettings.TagFocusBracketing, value));

        Assert.Equal(expected, descriptor.GetFocusBracketingDescription());
        Assert.Equal(expected, descriptor.GetDescription(CameraSettings.TagFocusBracketing));
    }

    [Theory, UseCulture("fr-FR")]
    [InlineData(0, "0")]
    [InlineData(1, "1")]
    [InlineData(0x7FFE, "32766")]
    [InlineData(0x7FFF, "n/a")]
    [InlineData(0x8000, "-32768")]
    [InlineData(0xFFFE, "-2")]
    [InlineData(0xFFFF, "-1")]
    public void DescribesSignedClarityWithoutPositivePrefix(ushort value, string expected)
    {
        var descriptor = new CanonMakernoteDescriptor(CameraSettingsDirectory(CameraSettings.TagClarity, value));

        Assert.Equal(expected, descriptor.GetClarityDescription());
        Assert.Equal(expected, descriptor.GetDescription(CameraSettings.TagClarity));
    }

    [Theory]
    [InlineData(0, "Off")]
    [InlineData(1, "On")]
    [InlineData(2, "Unknown (2)")]
    public void DescribesHdrPq(ushort value, string expected)
    {
        var descriptor = new CanonMakernoteDescriptor(CameraSettingsDirectory(CameraSettings.TagHdrPq, value));

        Assert.Equal(expected, descriptor.GetHdrPqDescription());
        Assert.Equal(expected, descriptor.GetDescription(CameraSettings.TagHdrPq));
    }

    [Theory]
    [InlineData(0, "Unknown (0)")]
    [InlineData(1, "Fixed")]
    [InlineData(2, "Zoom")]
    [InlineData(3, "Unknown (3)")]
    public void DescribesFocalTypeFromFirstArrayElement(ushort value, string expected)
    {
        var directory = new CanonMakernoteDirectory();
        directory.Set(0x0002, new ushort[] { value, 50, 0, 0 });
        var descriptor = new CanonMakernoteDescriptor(directory);

        Assert.Equal(expected, descriptor.GetFocalTypeDescription());
        Assert.Equal(expected, descriptor.GetDescription(FocalLength.TagFocalType));
    }

    [Theory]
    [InlineData(1, "Manual")]
    [InlineData(2, "TTL")]
    [InlineData(4, "A-TTL")]
    [InlineData(8, "E-TTL")]
    [InlineData(16, "FP sync enabled")]
    [InlineData(128, "External")]
    [InlineData(2048, "FP sync used")]
    [InlineData(8192, "Internal flash")]
    [InlineData(16384, "External E-TTL")]
    [InlineData(0x689F, "Manual, TTL, A-TTL, E-TTL, FP sync enabled, External, FP sync used, Internal flash, External E-TTL")]
    [InlineData(0x8088, "E-TTL, External")]
    [InlineData(0, "Unknown (0)")]
    [InlineData(32, "Unknown (32)")]
    [InlineData(0x8000, "Unknown (32768)")]
    public void DescribesAllRecognizedFlashBitsInBitOrder(ushort value, string expected)
    {
        var descriptor = new CanonMakernoteDescriptor(CameraSettingsDirectory(CameraSettings.TagFlashDetails, value));

        Assert.Equal(expected, descriptor.GetFlashDetailsDescription());
        Assert.Equal(expected, descriptor.GetDescription(CameraSettings.TagFlashDetails));
    }

    [Theory, UseCulture("fr-FR")]
    [InlineData(0xFFFF, "Low")]
    [InlineData(0, "Normal")]
    [InlineData(1, "High")]
    [InlineData(0x7FFF, "n/a")]
    [InlineData(2, "+2")]
    [InlineData(0x7FFE, "+32766")]
    [InlineData(0x8000, "-32768")]
    [InlineData(0xFFFE, "-2")]
    public void DescribesSignedAdjustmentsAndPreservesLegacyLabels(ushort value, string expected)
    {
        foreach (var tag in new[] { CameraSettings.TagContrast, CameraSettings.TagSaturation, CameraSettings.TagSharpness })
        {
            var descriptor = new CanonMakernoteDescriptor(CameraSettingsDirectory(tag, value));
            var direct = tag switch
            {
                CameraSettings.TagContrast => descriptor.GetContrastDescription(),
                CameraSettings.TagSaturation => descriptor.GetSaturationDescription(),
                _ => descriptor.GetSharpnessDescription()
            };

            Assert.Equal(expected, direct);
            Assert.Equal(expected, descriptor.GetDescription(tag));
        }
    }

    [Theory]
    [InlineData(1, "Continuous")]
    [InlineData(2, "Movie")]
    [InlineData(3, "Continuous, Speed Priority")]
    [InlineData(4, "Continuous, Low")]
    [InlineData(5, "Continuous, High")]
    [InlineData(6, "Silent Single")]
    [InlineData(7, "Unknown (7)")]
    [InlineData(8, "Continuous, High+")]
    [InlineData(9, "Single, Silent")]
    [InlineData(10, "Continuous, Silent")]
    [InlineData(11, "Unknown (11)")]
    public void DescribesExpandedContinuousDriveModes(ushort value, string expected)
    {
        var descriptor = new CanonMakernoteDescriptor(CameraSettingsDirectory(CameraSettings.TagContinuousDriveMode, value));

        Assert.Equal(expected, descriptor.GetContinuousDriveModeDescription());
        Assert.Equal(expected, descriptor.GetDescription(CameraSettings.TagContinuousDriveMode));
    }

    [Theory]
    [InlineData(null, "Continuous")]
    [InlineData(0, "Single shot")]
    [InlineData(10, "Single shot with self-timer")]
    public void PreservesSingleShotSelfTimerBehavior(int? delay, string expected)
    {
        var directory = new CanonMakernoteDirectory();
        directory.Set(CameraSettings.TagContinuousDriveMode, 0);
        if (delay is { } value)
            directory.Set(CameraSettings.TagSelfTimerDelay, value);
        var descriptor = new CanonMakernoteDescriptor(directory);

        Assert.Equal(expected, descriptor.GetContinuousDriveModeDescription());
        Assert.Equal(expected, descriptor.GetDescription(CameraSettings.TagContinuousDriveMode));
    }

    [Theory]
    [InlineData(0, "Large")]
    [InlineData(1, "Medium")]
    [InlineData(2, "Small")]
    [InlineData(3, "Unknown (3)")]
    [InlineData(4, "Unknown (4)")]
    [InlineData(5, "Medium 1")]
    [InlineData(6, "Medium 2")]
    [InlineData(7, "Small 1")]
    [InlineData(8, "Small 2")]
    [InlineData(9, "Small 3")]
    [InlineData(10, "Unknown (10)")]
    [InlineData(0xFFFF, "n/a")]
    public void DescribesImageSizes(ushort value, string expected)
    {
        var descriptor = new CanonMakernoteDescriptor(CameraSettingsDirectory(CameraSettings.TagImageSize, value));

        Assert.Equal(expected, descriptor.GetImageSizeDescription());
        Assert.Equal(expected, descriptor.GetDescription(CameraSettings.TagImageSize));
    }

    [Theory]
    [InlineData(0, "n/a")]
    [InlineData(1, "sRAW1 (mRAW)")]
    [InlineData(2, "sRAW2 (sRAW)")]
    [InlineData(3, "Unknown (3)")]
    [InlineData(0xFFFF, "n/a")]
    public void DescribesSRawQuality(ushort value, string expected)
    {
        var descriptor = new CanonMakernoteDescriptor(CameraSettingsDirectory(CameraSettings.TagSRawQuality, value));

        Assert.Equal(expected, descriptor.GetSRawQualityDescription());
        Assert.Equal(expected, descriptor.GetDescription(CameraSettings.TagSRawQuality));
    }

    [Theory]
    [InlineData(61182, "Canon RF Lens")]
    [InlineData(61183, "Unknown (61183)")]
    public void DoesNotInventRfLensModels(ushort value, string expected)
    {
        var descriptor = new CanonMakernoteDescriptor(CameraSettingsDirectory(CameraSettings.TagLensType, value));

        Assert.Equal(expected, descriptor.GetLensTypeDescription());
        Assert.Equal(expected, descriptor.GetDescription(CameraSettings.TagLensType));
    }

    [Theory]
    [InlineData(11, "CRM")]
    [InlineData(12, "CR3")]
    [InlineData(13, "CR3+JPEG")]
    public void PreservesCr3RecordModes(ushort value, string expected)
    {
        var descriptor = new CanonMakernoteDescriptor(CameraSettingsDirectory(CameraSettings.TagRecordMode, value));

        Assert.Equal(expected, descriptor.GetRecordModeDescription());
        Assert.Equal(expected, descriptor.GetDescription(CameraSettings.TagRecordMode));
    }

    [Theory]
    [InlineData(CanonMakernoteDirectory.TagMultiExposureArray, 0x4021, "Multi Exposure Array")]
    [InlineData(CanonMakernoteDirectory.TagHdrInfoArray, 0x4025, "HDR Info Array")]
    [InlineData(CanonMakernoteDirectory.TagAfConfigArray, 0x4028, "AF Config Array")]
    [InlineData(CanonMakernoteDirectory.TagRawBurstModeRoll, 0x403F, "Raw Burst Mode Roll")]
    [InlineData(CanonMakernoteDirectory.TagLevelInfoArray, 0x4059, "Level Info Array")]
    public void NamesNewArraysWithoutDecodingTheirElements(int tag, int expectedTag, string name)
    {
        var directory = new CanonMakernoteDirectory();
        directory.Set(tag, new ushort[] { 1, 2, 3 });

        Assert.Equal(expectedTag, tag);
        Assert.Equal(name, directory.GetTagName(tag));
        Assert.Equal("1 2 3", directory.GetDescription(tag));
        Assert.Equal(1, directory.TagCount);
    }

    [Fact]
    public void MissingValuesHaveNoDescription()
    {
        var descriptor = new CanonMakernoteDescriptor(new CanonMakernoteDirectory());
        var descriptions = new (int Tag, Func<string?> Describe)[]
        {
            (CameraSettings.TagFocusBracketing, descriptor.GetFocusBracketingDescription),
            (CameraSettings.TagClarity, descriptor.GetClarityDescription),
            (CameraSettings.TagHdrPq, descriptor.GetHdrPqDescription),
            (FocalLength.TagFocalType, descriptor.GetFocalTypeDescription),
            (CameraSettings.TagFlashDetails, descriptor.GetFlashDetailsDescription),
            (CameraSettings.TagContrast, descriptor.GetContrastDescription),
            (CameraSettings.TagSaturation, descriptor.GetSaturationDescription),
            (CameraSettings.TagSharpness, descriptor.GetSharpnessDescription),
            (CameraSettings.TagContinuousDriveMode, descriptor.GetContinuousDriveModeDescription),
            (CameraSettings.TagImageSize, descriptor.GetImageSizeDescription),
            (CameraSettings.TagSRawQuality, descriptor.GetSRawQualityDescription)
        };

        foreach (var (tag, describe) in descriptions)
        {
            Assert.Null(describe());
            Assert.Null(descriptor.GetDescription(tag));
        }
    }

    private static CanonMakernoteDirectory CameraSettingsDirectory(int tag, ushort value)
    {
        var settings = new ushort[0x35];
        settings[tag - 0xC100] = value;
        var directory = new CanonMakernoteDirectory();
        directory.Set(0x0001, settings);
        return directory;
    }

    [Fact]
    public void GetModelIdDescription()
    {
        var directory = new CanonMakernoteDirectory();
        var descriptor = new CanonMakernoteDescriptor(directory);

        directory.Set(CanonMakernoteDirectory.TagModelId, 0x80000170u);
        Assert.Equal("EOS Digital Rebel / 300D / Kiss Digital", descriptor.GetDescription(CanonMakernoteDirectory.TagModelId));

        directory.Set(CanonMakernoteDirectory.TagModelId, 0x12345678u);
        Assert.Equal("Unknown (0x12345678)", descriptor.GetDescription(CanonMakernoteDirectory.TagModelId));
    }
}
