// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using MetadataExtractor.Formats.Exif.Makernotes;

namespace MetadataExtractor.Formats.Exif;

/// <summary>Checks the binary sub-directories of Pentax maker notes, which are built from synthetic files.</summary>
public sealed class PentaxSubDirectoryTest
{
    private const int TagShakeReductionInfo = 0x005C;
    private const int TagLensRec = 0x003F;
    private const int TagCameraSettings = 0x0205;
    private const int TagAEInfo = 0x0206;
    private const int TagLensInfo = 0x0207;
    private const int TagFlashInfo = 0x0208;
    private const int TagBatteryInfo = 0x0216;
    private const int TagAFInfo = 0x021F;
    private const int TagKelvinWB = 0x0221;
    private const int TagColorInfo = 0x0222;
    private const int TagEVStepInfo = 0x0224;
    private const int TagShotInfo = 0x0226;
    private const int TagLevelInfo = 0x022B;
    private const int TagPixelShiftInfo = 0x0243;
    private const int TagTempInfo = 0x03FF;

    [Theory]
    [CombinatorialData]
    public void ReadsShakeReductionInfo(bool bigEndian)
    {
        // Four bytes are stored inline
        var sr = Single<PentaxSRInfoDirectory>(bigEndian, "PENTAX K10D", (TagShakeReductionInfo, [1, 1, 120, 36]));

        Assert.Equal("Stabilized", sr.GetDescription(PentaxSRInfoDirectory.TagSRResult));
        Assert.Equal("On", sr.GetDescription(PentaxSRInfoDirectory.TagShakeReduction));
        Assert.Equal("2.00 s", sr.GetDescription(PentaxSRInfoDirectory.TagSRHalfPressTime));
        Assert.Equal("18 mm", sr.GetDescription(PentaxSRInfoDirectory.TagSRFocalLength));
    }

    [Fact]
    public void ReadsShakeReductionInfoOfK3()
    {
        var sr = Single<PentaxSRInfoDirectory>(false, "PENTAX K-3", (TagShakeReductionInfo, [0, 15]));

        Assert.Equal("On (AA simulation type 1)", sr.GetDescription(PentaxSRInfoDirectory.TagShakeReduction));
        Assert.False(sr.ContainsTag(PentaxSRInfoDirectory.TagSRHalfPressTime));
    }

    [Theory]
    [CombinatorialData]
    public void ReadsCameraSettingsOfK10D(bool bigEndian)
    {
        var data = new byte[22];
        data[0] = 2;
        data[1] = 0x21;
        data[2] = 0x21;
        data[3] = 0x12;
        data[4] = 0x00; // (big endian)
        data[5] = 0x20;
        data[6] = 32;
        data[13] = 0x05;
        data[14] = 1;
        data[17] = 0x84;
        data[18] = 68;
        data[19] = 68;
        data[21] = 64;

        var settings = Single<PentaxCameraSettingsDirectory>(bigEndian, "PENTAX K10D", (TagCameraSettings, data));

        Assert.Equal("Program AE", settings.GetDescription(PentaxCameraSettingsDirectory.TagPictureMode2));
        Assert.Equal("Hi Speed", settings.GetDescription(PentaxCameraSettingsDirectory.TagProgramLine));
        Assert.Equal("1/3 EV Steps", settings.GetDescription(PentaxCameraSettingsDirectory.TagEvSteps));
        Assert.Equal("Auto", settings.GetDescription(PentaxCameraSettingsDirectory.TagFlashOptions));
        Assert.Equal("Center-weighted average", settings.GetDescription(PentaxCameraSettingsDirectory.TagMeteringMode2));
        Assert.Equal("Select", settings.GetDescription(PentaxCameraSettingsDirectory.TagAFPointMode));
        Assert.Equal("AF-C", settings.GetDescription(PentaxCameraSettingsDirectory.TagFocusMode2));
        Assert.Equal("Center", settings.GetDescription(PentaxCameraSettingsDirectory.TagAFPointSelected2));
        Assert.Equal("100", settings.GetDescription(PentaxCameraSettingsDirectory.TagIsoFloor));
        Assert.Equal("Single-frame", settings.GetDescription(PentaxCameraSettingsDirectory.TagDriveMode2));
        Assert.Equal("RAW+JPEG (PEF, Best)", settings.GetDescription(PentaxCameraSettingsDirectory.TagRawAndJpgRecording));
        Assert.Equal("6 MP", settings.GetDescription(PentaxCameraSettingsDirectory.TagJpgRecordedPixels));
        Assert.Equal("Yes", settings.GetDescription(PentaxCameraSettingsDirectory.TagSrActive));
        Assert.Equal("Auto", settings.GetDescription(PentaxCameraSettingsDirectory.TagIsoSetting));
        Assert.Equal("1", settings.GetDescription(PentaxCameraSettingsDirectory.TagTvExposureTimeSetting));
        Assert.Equal("1.0", settings.GetDescription(PentaxCameraSettingsDirectory.TagAvApertureSetting));
        Assert.Equal("0", settings.GetDescription(PentaxCameraSettingsDirectory.TagBaseExposureCompensation));
    }

    [Fact]
    public void ReadsOnlyDecodedCameraSettingsOfOtherModels()
    {
        // K-5 settings are decoded, those of the K10D are not
        var data = new byte[20];
        data[14] = 0x05;
        var settings = Single<PentaxCameraSettingsDirectory>(false, "PENTAX K-5", (TagCameraSettings, data));

        Assert.Equal("On", settings.GetDescription(PentaxCameraSettingsDirectory.TagLinkAEToAFPoint));
        Assert.Equal("1 EV Steps", settings.GetDescription(PentaxCameraSettingsDirectory.TagSensitivitySteps));
        Assert.Equal("On", settings.GetDescription(PentaxCameraSettingsDirectory.TagIsoAuto));
        Assert.False(settings.ContainsTag(PentaxCameraSettingsDirectory.TagRawAndJpgRecording));
    }

    [Theory]
    [CombinatorialData]
    public void ReadsAEInfoOfK7(bool bigEndian)
    {
        var data = new byte[24];
        data[0] = 128;
        data[1] = 100;
        data[2] = 56;
        data[3] = 72;
        data[4] = 0xf8; // -1
        data[6] = 35;
        data[9] = 255;
        data[14] = 0x13;
        data[15] = 8;
        data[22] = 90;

        var ae = Single<PentaxAEInfoDirectory>(bigEndian, "PENTAX K-7", (TagAEInfo, data));

        Assert.Equal("1/171", ae.GetDescription(PentaxAEInfoDirectory.TagAEExposureTime));
        Assert.Equal("4.0", ae.GetDescription(PentaxAEInfoDirectory.TagAEAperture));
        Assert.Equal("800", ae.GetDescription(PentaxAEInfoDirectory.TagAEIso));
        Assert.Equal("1", ae.GetDescription(PentaxAEInfoDirectory.TagAEXv));
        Assert.Equal("-1", ae.GetDescription(PentaxAEInfoDirectory.TagAEBXv));
        Assert.Equal("Standard", ae.GetDescription(PentaxAEInfoDirectory.TagAEProgramMode));
        Assert.Equal("n/a", ae.GetDescription(PentaxAEInfoDirectory.TagAEApertureSteps));
        Assert.Equal("Daylight", ae.GetDescription(PentaxAEInfoDirectory.TagAEWhiteBalance));
        Assert.Equal("Center-weighted average, Spot", ae.GetDescription(PentaxAEInfoDirectory.TagAEMeteringMode2));
        Assert.Equal("+1.0", ae.GetDescription(PentaxAEInfoDirectory.TagFlashExposureCompSet));
        Assert.Equal("n/a", ae.GetDescription(PentaxAEInfoDirectory.TagLevelIndicator));
    }

    [Fact]
    public void ReadsAEInfoOfK30()
    {
        var data = new byte[48];
        data[16] = 128;
        data[17] = 100;
        data[18] = 56;
        data[28] = 68;
        data[30] = 100;

        var ae = Single<PentaxAEInfoDirectory>(false, "PENTAX K-30", (TagAEInfo, data));

        Assert.Equal("1/171", ae.GetDescription(PentaxAEInfoDirectory.TagAEExposureTime));
        Assert.Equal("4.0", ae.GetDescription(PentaxAEInfoDirectory.TagAEAperture));
        Assert.Equal("800", ae.GetDescription(PentaxAEInfoDirectory.TagAEIso));
        Assert.Equal("1.0", ae.GetDescription(PentaxAEInfoDirectory.TagAEMaxAperture));
        Assert.Equal("4", ae.GetDescription(PentaxAEInfoDirectory.TagAEMinAperture));
    }

    [Fact]
    public void ReadsAEInfoOfK01()
    {
        var data = new byte[21];
        data[2] = 128;
        data[8] = 0x40; // 64
        data[15] = 5;

        var ae = Single<PentaxAEInfoDirectory>(false, "PENTAX K-01", (TagAEInfo, data));

        Assert.Equal("1/171", ae.GetDescription(PentaxAEInfoDirectory.TagAEExposureTime));
        Assert.Equal("0", ae.GetDescription(PentaxAEInfoDirectory.TagAEError));
        Assert.Equal("Portrait", ae.GetDescription(PentaxAEInfoDirectory.TagSceneMode));
    }

    [Fact]
    public void SkipsAEInfoOfUnknownSize()
    {
        var directories = Read(false, "PENTAX Q", (TagAEInfo, new byte[34]));

        Assert.Empty(directories.OfType<PentaxAEInfoDirectory>());
    }

    [Theory]
    [CombinatorialData]
    public void ReadsLensInfoAndLensData(bool bigEndian)
    {
        var data = new byte[36];
        data[0] = 0x03;
        data[3] = 17;
        data[4] = 0x01; // lens data
        data[7] = 0x50;
        data[13] = (5 << 2) | 3;
        data[14] = 0x44;
        data[18] = 33;

        var directories = Read(bigEndian, "PENTAX K10D", (TagLensInfo, data));

        var info = Assert.Single(directories.OfType<PentaxLensInfoDirectory>());
        Assert.Equal("smc PENTAX-FA SOFT 85mm F2.8", info.GetDescription(PentaxLensInfoDirectory.TagLensType));

        var lens = Assert.Single(directories.OfType<PentaxLensDataDirectory>());
        Assert.Equal("Off", lens.GetDescription(PentaxLensDataDirectory.TagAutoAperture));
        Assert.Equal("22", lens.GetDescription(PentaxLensDataDirectory.TagMinAperture));
        Assert.Equal("1.0 m", lens.GetDescription(PentaxLensDataDirectory.TagMinFocusDistance));
        Assert.Equal("5", lens.GetDescription(PentaxLensDataDirectory.TagFocusRangeIndex));
        Assert.Equal("200.0 mm", lens.GetDescription(PentaxLensDataDirectory.TagLensFocalLength));
        Assert.Equal("2.0", lens.GetDescription(PentaxLensDataDirectory.TagNominalMaxAperture));
        Assert.Equal("11", lens.GetDescription(PentaxLensDataDirectory.TagNominalMinAperture));
        Assert.Equal("2.0", lens.GetDescription(PentaxLensDataDirectory.TagMaxAperture));
    }

    [Fact]
    public void ReadsLensInfoOfOldLayout()
    {
        // The *ist series has the lens type in two bytes and the lens data from byte 3
        var data = new byte[20];
        data[0] = 3;
        data[1] = 17;
        data[3 + 3] = 0x50;

        var directories = Read(false, "PENTAX *ist DS", (TagLensInfo, data));

        Assert.Equal("smc PENTAX-FA SOFT 85mm F2.8", Assert.Single(directories.OfType<PentaxLensInfoDirectory>()).GetDescription(PentaxLensInfoDirectory.TagLensType));
        Assert.Equal("1.0 m", Assert.Single(directories.OfType<PentaxLensDataDirectory>()).GetDescription(PentaxLensDataDirectory.TagMinFocusDistance));
    }

    [Fact]
    public void ReadsLensRec()
    {
        var lens = Single<PentaxLensRecDirectory>(false, "PENTAX K-5", (TagLensRec, [3, 17, 0, 1]));

        Assert.Equal("smc PENTAX-FA SOFT 85mm F2.8", lens.GetDescription(PentaxLensRecDirectory.TagLensType));
        Assert.Equal("Attached", lens.GetDescription(PentaxLensRecDirectory.TagExtenderStatus));
    }

    [Fact]
    public void DescribesUnknownLensType()
    {
        var lens = Single<PentaxLensRecDirectory>(false, "PENTAX K-5", (TagLensRec, [250, 250, 0, 0]));

        Assert.Equal("Unknown (250 250)", lens.GetDescription(PentaxLensRecDirectory.TagLensType));
    }

    [Theory]
    [CombinatorialData]
    public void ReadsFlashInfo(bool bigEndian)
    {
        var data = new byte[27];
        data[0] = 0x0d;
        data[1] = 0xc0;
        data[2] = 0x3f;
        data[24] = 0x06;
        data[25] = 176;
        data[26] = 48;

        var flash = Single<PentaxFlashInfoDirectory>(bigEndian, "PENTAX K10D", (TagFlashInfo, data));

        Assert.Equal("Internal, Fired", flash.GetDescription(PentaxFlashInfoDirectory.TagFlashStatus));
        Assert.Equal("Fired", flash.GetDescription(PentaxFlashInfoDirectory.TagInternalFlashMode));
        Assert.Equal("Off", flash.GetDescription(PentaxFlashInfoDirectory.TagExternalFlashMode));
        Assert.Equal("21", flash.GetDescription(PentaxFlashInfoDirectory.TagExternalFlashGuideNumber));
        Assert.Equal("0.0", flash.GetDescription(PentaxFlashInfoDirectory.TagExternalFlashExposureComp));
        Assert.Equal("Bounce", flash.GetDescription(PentaxFlashInfoDirectory.TagExternalFlashBounce));
    }

    [Theory]
    [CombinatorialData]
    public void ReadsBatteryInfoOfK10D(bool bigEndian)
    {
        var battery = Single<PentaxBatteryInfoDirectory>(bigEndian, "PENTAX K10D", (TagBatteryInfo, [0x02, 0x44, 186, 187, 0, 0]));

        Assert.Equal("Body Battery", battery.GetDescription(PentaxBatteryInfoDirectory.TagPowerSource));
        Assert.Equal("Full", battery.GetDescription(PentaxBatteryInfoDirectory.TagBodyBatteryState));
        Assert.Equal("Full", battery.GetDescription(PentaxBatteryInfoDirectory.TagGripBatteryState));
        Assert.Equal("186 (8.2V, 88%)", battery.GetDescription(PentaxBatteryInfoDirectory.TagBodyBatteryAdNoLoad));
    }

    [Theory]
    [CombinatorialData]
    public void ReadsBatteryInfoOfK5(bool bigEndian)
    {
        // The voltages are stored in big endian order in both kinds of files
        var data = new byte[26];
        data[0] = 0xf2;
        data[1] = 0x50;
        data[2] = 0x02;
        data[3] = 0xee;
        data[4] = 0x02;
        data[5] = 0xde;

        var battery = Single<PentaxBatteryInfoDirectory>(bigEndian, "PENTAX K-5", (TagBatteryInfo, data));

        Assert.Equal("Body Battery", battery.GetDescription(PentaxBatteryInfoDirectory.TagPowerSource));
        Assert.Equal("Full", battery.GetDescription(PentaxBatteryInfoDirectory.TagBodyBatteryState));
        Assert.Equal("7.50 V", battery.GetDescription(PentaxBatteryInfoDirectory.TagBodyBatteryVoltage1));
        Assert.Equal("7.34 V", battery.GetDescription(PentaxBatteryInfoDirectory.TagBodyBatteryVoltage2));
    }

    [Theory]
    [CombinatorialData]
    public void ReadsAFInfo(bool bigEndian)
    {
        var data = new byte[20];
        data[4] = 0xff;
        data[5] = 0xfe;
        data[6] = 3;
        data[7] = 5;
        data[0x0b] = 5;

        var af = Single<PentaxAFInfoDirectory>(bigEndian, "PENTAX K-5", (TagAFInfo, data));

        Assert.Equal(-2, af.GetInt32(PentaxAFInfoDirectory.TagAFPredictor));
        Assert.Equal("10 ms", af.GetDescription(PentaxAFInfoDirectory.TagAFIntegrationTime));
        Assert.Equal("Center (horizontal)", af.GetDescription(PentaxAFInfoDirectory.TagAFPointsInFocus));
    }

    [Fact]
    public void ReadsSmallBlocks()
    {
        var directories = Read(
            false,
            "PENTAX K-5",
            (TagColorInfo, [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0xfe, 3]),
            (TagEVStepInfo, [1, 0, 0, 1]),
            (TagShotInfo, [0, 0x30]),
            (TagLevelInfo, [0xa1, 4, 0xfc, 0, 0, 2, 0xfe, 8]),
            (TagPixelShiftInfo, [1]));

        var color = Assert.Single(directories.OfType<PentaxColorInfoDirectory>());
        Assert.Equal(-2, color.GetInt32(PentaxColorInfoDirectory.TagWBShiftAB));
        Assert.Equal(3, color.GetInt32(PentaxColorInfoDirectory.TagWBShiftGM));

        var steps = Assert.Single(directories.OfType<PentaxEVStepInfoDirectory>());
        Assert.Equal("1/3 EV Steps", steps.GetDescription(PentaxEVStepInfoDirectory.TagEvSteps));
        Assert.Equal("On", steps.GetDescription(PentaxEVStepInfoDirectory.TagLiveView));

        Assert.Equal("Rotate 90 CW", Assert.Single(directories.OfType<PentaxShotInfoDirectory>()).GetDescription(PentaxShotInfoDirectory.TagCameraOrientation));

        var level = Assert.Single(directories.OfType<PentaxLevelInfoDirectory>());
        Assert.Equal("Horizontal (normal)", level.GetDescription(PentaxLevelInfoDirectory.TagLevelOrientation));
        Assert.Equal("Composition Adjust + Horizon Correction", level.GetDescription(PentaxLevelInfoDirectory.TagCompositionAdjust));
        Assert.Equal("-2", level.GetDescription(PentaxLevelInfoDirectory.TagRollAngle));
        Assert.Equal("2", level.GetDescription(PentaxLevelInfoDirectory.TagPitchAngle));
        Assert.Equal("-2", level.GetDescription(PentaxLevelInfoDirectory.TagCompositionAdjustX));
        Assert.Equal("2", level.GetDescription(PentaxLevelInfoDirectory.TagCompositionAdjustY));
        Assert.Equal("-4", level.GetDescription(PentaxLevelInfoDirectory.TagCompositionAdjustRotation));

        Assert.Equal("On", Assert.Single(directories.OfType<PentaxPixelShiftInfoDirectory>()).GetDescription(PentaxPixelShiftInfoDirectory.TagPixelShiftResolution));
    }

    [Theory]
    [CombinatorialData]
    public void ReadsKelvinWBAndTempInfo(bool bigEndian)
    {
        // The first entry follows a 16 bit header and has a colour temperature of 5000 K
        var kelvin = new byte[2 + 8];
        WriteUInt16(kelvin, 2, 53190 - 5000, bigEndian);
        WriteUInt16(kelvin, 4, 7, bigEndian);
        WriteUInt16(kelvin, 6, 16384, bigEndian);
        WriteUInt16(kelvin, 8, 12288, bigEndian);

        var temp = new byte[0x18];
        WriteUInt16(temp, 0x0c, 255, bigEndian);
        WriteUInt16(temp, 0x14, 0xfff6, bigEndian);

        var directories = Read(bigEndian, "PENTAX K-5", (TagKelvinWB, kelvin), (TagTempInfo, temp));

        Assert.Equal("5000 7 2 1.5", Assert.Single(directories.OfType<PentaxKelvinWBDirectory>()).GetDescription(PentaxKelvinWBDirectory.TagKelvinWBDaylight));

        var tempInfo = Assert.Single(directories.OfType<PentaxTempInfoDirectory>());
        Assert.Equal("25.5 C", tempInfo.GetDescription(PentaxTempInfoDirectory.TagSensorTemperature));
        Assert.Equal("-10 C", tempInfo.GetDescription(PentaxTempInfoDirectory.TagCameraTemperature4));
    }

    [Fact]
    public void SkipsTempInfoOfOtherModels()
    {
        Assert.Empty(Read(false, "PENTAX K10D", (TagTempInfo, new byte[0x18])).OfType<PentaxTempInfoDirectory>());
    }

    [Theory]
    [CombinatorialData]
    public void ReadsFacePositionsAndSizes(bool bigEndian)
    {
        var positions = new byte[12];
        var sizes = new byte[12];
        for (var i = 0; i < 6; i++)
        {
            WriteUInt16(positions, i * 2, 100 * (i + 1), bigEndian);
            WriteUInt16(sizes, i * 2, 10 * (i + 1), bigEndian);
        }

        // Only two faces were detected, so the third is not read
        var directories = Read(bigEndian, "PENTAX K-5", (0x0060, [2, 0, 40, 50]), (0x0227, positions), (0x0228, sizes));

        var pos = Assert.Single(directories.OfType<PentaxFacePosDirectory>());
        Assert.Equal([100, 200], pos.GetInt32Array(1)!);
        Assert.Equal([300, 400], pos.GetInt32Array(2)!);
        Assert.False(pos.ContainsTag(3));

        var size = Assert.Single(directories.OfType<PentaxFaceSizeDirectory>());
        Assert.Equal([10, 20], size.GetInt32Array(1)!);
        Assert.Equal([30, 40], size.GetInt32Array(2)!);
        Assert.False(size.ContainsTag(3));
    }

    [Fact]
    public void SkipsFacePositionsWithoutFaces()
    {
        var directories = Read(false, "PENTAX K-5", (0x0060, [0, 0, 0, 0]), (0x0227, new byte[8]));
        Assert.Empty(directories.OfType<PentaxFacePosDirectory>());
    }

    [Theory]
    [CombinatorialData]
    public void ReadsFilterInfo(bool ricoh)
    {
        var data = new byte[0x38];
        data[0] = 1;
        data[1] = 2;
        data[3] = 7;

        // Soft Focus, with the soft focus level 2 and shadow blur on
        data[0x05] = 2;
        data[0x06] = 6;
        data[0x07] = 2;
        data[0x08] = 7;
        data[0x09] = 1;

        // The second filter is off

        // Base Parameter Adjust with a brightness of -3, an unchanged saturation and an unknown setting
        data[0x27] = 1;
        data[0x28] = 1;
        data[0x29] = 0xfd;
        data[0x2a] = 2;
        data[0x2c] = 99;
        data[0x2d] = 4;

        var directories = ricoh
            ? Read("RICOH IMAGING COMPANY", false, "RICOH GR III", (0x022A, data))
            : Read(false, "PENTAX K-5", (0x022A, data));

        var filters = Assert.Single(directories.OfType<PentaxFilterInfoDirectory>());
        Assert.Equal(ricoh ? 513 : 258, filters.GetInt32(PentaxFilterInfoDirectory.TagSourceDirectoryIndex));
        Assert.Equal(ricoh ? 1792 : 7, filters.GetInt32(PentaxFilterInfoDirectory.TagSourceFileIndex));
        Assert.Equal("Soft Focus, SoftFocus=2, ShadowBlur=On", filters.GetDescription(PentaxFilterInfoDirectory.TagDigitalFilter01));
        Assert.False(filters.ContainsTag(PentaxFilterInfoDirectory.TagDigitalFilter01 + 1));
        Assert.Equal("Base Parameter Adjust, Brightness=-3, Saturation=0, Unknown(99)=4", filters.GetDescription(PentaxFilterInfoDirectory.TagDigitalFilter01 + 2));
    }

    [Theory]
    [CombinatorialData]
    public void ReadsLevelInfoOfK3MarkIII(bool bigEndian)
    {
        var data = new byte[7];
        data[1] = 3;
        WriteUInt16(data, 3, 0xfffa, bigEndian);
        WriteUInt16(data, 5, 4, bigEndian);

        var directories = Read(bigEndian, "PENTAX K-3 Mark III", (TagLevelInfo, data));

        Assert.Empty(directories.OfType<PentaxLevelInfoDirectory>());
        var level = Assert.Single(directories.OfType<PentaxLevelInfoK3IIIDirectory>());
        Assert.Equal("Rotate 90 CW", level.GetDescription(PentaxLevelInfoK3IIIDirectory.TagCameraOrientation));
        Assert.Equal("3", level.GetDescription(PentaxLevelInfoK3IIIDirectory.TagRollAngle));
        Assert.Equal("-2", level.GetDescription(PentaxLevelInfoK3IIIDirectory.TagPitchAngle));
    }

    [Fact]
    public void ReadsContrastDetectAFPoints()
    {
        // A grid of 3x4 points with two bits for each: 01 10 00 11 | 00 00 10 00 | 00 00 00 00
        var caf = Single<PentaxCafPointInfoDirectory>(false, "PENTAX K-5", (0x0238, [0, 0x34, 0x63, 0x08, 0]));

        Assert.Equal(12, caf.GetInt32(PentaxCafPointInfoDirectory.TagNumCafPoints));
        Assert.Equal("3x4", caf.GetDescription(PentaxCafPointInfoDirectory.TagCafGridSize));
        Assert.Equal("2,4,7", caf.GetDescription(PentaxCafPointInfoDirectory.TagCafPointsInFocus));
        Assert.Equal("1,2,4,7", caf.GetDescription(PentaxCafPointInfoDirectory.TagCafPointsSelected));
    }

    [Theory]
    [CombinatorialData]
    public void ReadsAFPointInfoOfK1(bool bigEndian)
    {
        // Four points with two bits for each: 11 10 01 00
        var data = new byte[] { 0, 1, 0, 0, 0xe4 };
        WriteUInt16(data, 2, 4, bigEndian);

        var points = Single<PentaxAfPointInfoDirectory>(bigEndian, "PENTAX K-1", (0x0245, data));

        Assert.Equal("1,2", points.GetDescription(PentaxAfPointInfoDirectory.TagAfPointsInFocus));
        Assert.Equal("1,2,3", points.GetDescription(PentaxAfPointInfoDirectory.TagAfPointsSelected));
        Assert.Equal("1", points.GetDescription(PentaxAfPointInfoDirectory.TagAfPointsSpecial));
    }

    [Theory]
    [CombinatorialData]
    public void ReadsAFPointGridOfK3MarkIII(bool bigEndian)
    {
        var data = new byte[0x200];

        // The first value is 5, and the value 28 places later is -3, both stored in little endian order
        data[0x14] = 5;
        data[0x14 + 28 * 2] = 0xfd;
        data[0x14 + 28 * 2 + 1] = 0xff;

        // Point 5 is C3 and point 12 is G5, which is the centre of the selected area
        data[0x12a + 5] = 1;
        data[0x12a + 12] = 2;
        data[0x18f + 40] = 1;

        var af = Single<PentaxAFInfoDirectory>(bigEndian, "PENTAX K-3 Mark III", (TagAFInfo, data));

        Assert.Equal("C3,G5", af.GetDescription(PentaxAFInfoDirectory.TagAFPointsSelected));
        Assert.Equal("M7", af.GetDescription(PentaxAFInfoDirectory.TagAFPointsUnknown));
        Assert.Equal("C1=5/-3", af.GetDescription(PentaxAFInfoDirectory.TagAFPointValues));
    }

    [Fact]
    public void SkipsAFPointMasksOfOtherModels()
    {
        var points = Single<PentaxAfPointInfoDirectory>(false, "PENTAX K-5", (0x0245, [0, 1, 4, 0, 0xe4]));

        Assert.Equal(4, points.GetInt32(PentaxAfPointInfoDirectory.TagNumAfPoints));
        Assert.False(points.ContainsTag(PentaxAfPointInfoDirectory.TagAfPointsInFocus));
    }

    [Theory]
    [CombinatorialData]
    public void ReadsAFInfoOfK3MarkIII(bool bigEndian)
    {
        var data = new byte[42];
        void Set(int index, int value) => WriteUInt16(data, index * 2, value, bigEndian);

        Set(0, 2);
        Set(1, 0x2006);
        Set(2, 41);
        Set(3, 2);

        // Two areas: the frame size, X and Y, the size and the flags
        foreach (var (start, x, y, flags) in new[] { (7, 100, 200, 0x14), (14, 300, 400, 0x08) })
        {
            Set(start, 6000);
            Set(start + 1, 4000);
            Set(start + 2, x);
            Set(start + 3, y);
            Set(start + 4, 50);
            Set(start + 5, 60);
            Set(start + 6, flags);
        }

        var af = Single<PentaxAFInfoK3IIIDirectory>(bigEndian, "PENTAX K-3 Mark III", (0x040C, data));

        Assert.Equal("Contrast Detect", af.GetDescription(PentaxAFInfoK3IIIDirectory.TagAFMode));
        Assert.Equal("Face Detection", af.GetDescription(PentaxAFInfoK3IIIDirectory.TagAFSelectionMode));
        Assert.Equal(41, af.GetInt32(PentaxAFInfoK3IIIDirectory.TagMaxNumAFPoints));
        Assert.Equal("6000x4000", af.GetDescription(PentaxAFInfoK3IIIDirectory.TagAFFrameSize));
        Assert.Equal("50x60", af.GetDescription(PentaxAFInfoK3IIIDirectory.TagAFAreaSize));
        Assert.Equal("100,200(central,peripheral,in-focus), 300,400", af.GetDescription(PentaxAFInfoK3IIIDirectory.TagAFAreas));
    }

    [Theory]
    [CombinatorialData]
    public void ReadsFaceInfoOfK3MarkIII(bool bigEndian)
    {
        var data = new byte[22 * 4];
        void Set(int index, int value)
        {
            WriteUInt16(data, index * 4 + (bigEndian ? 2 : 0), value, bigEndian);
        }

        Set(0, 6000);
        Set(1, 4000);
        Set(6, 1);
        Set(10, 10);
        Set(11, 20);
        Set(12, 30);
        Set(13, 40);
        Set(18, 5);

        var faces = Single<PentaxFaceInfoK3IIIDirectory>(bigEndian, "PENTAX K-3 Mark III", (0x040B, data));

        Assert.Equal([6000, 4000], faces.GetInt32Array(PentaxFaceInfoK3IIIDirectory.TagFaceImageSize)!);
        Assert.Equal(1, faces.GetInt32(PentaxFaceInfoK3IIIDirectory.TagFacesDetectedA));
        Assert.Equal([10, 20, 30, 40], faces.GetInt32Array(PentaxFaceInfoK3IIIDirectory.GetFaceTag('A', 1, PentaxFaceInfoK3IIIDirectory.PartArea))!);
        Assert.Equal([5, 0, 0, 0], faces.GetInt32Array(PentaxFaceInfoK3IIIDirectory.GetFaceTag('A', 1, PentaxFaceInfoK3IIIDirectory.PartEye2))!);
        Assert.False(faces.ContainsTag(PentaxFaceInfoK3IIIDirectory.GetFaceTag('A', 2, PentaxFaceInfoK3IIIDirectory.PartArea)));
    }

    [Theory]
    [CombinatorialData]
    public void ReadsImageControl(bool bigEndian)
    {
        var data = new byte[44];
        WriteUInt16(data, PentaxImageControlDirectory.TagSaturation * 2, 2, bigEndian);
        WriteUInt16(data, PentaxImageControlDirectory.TagHue * 2, 0x8000, bigEndian);
        WriteUInt16(data, PentaxImageControlDirectory.TagContrast * 2, 0xffff, bigEndian);
        WriteUInt16(data, PentaxImageControlDirectory.TagBWToning * 2, 1, bigEndian);
        WriteUInt16(data, PentaxImageControlDirectory.TagBleachBypassToning * 2, 0xffff, bigEndian);
        WriteUInt16(data, PentaxImageControlDirectory.TagBWGrainEffect * 2, 3, bigEndian);
        WriteUInt16(data, PentaxImageControlDirectory.TagCrossProcessingColorTone * 2, 2, bigEndian);

        // The red value is negative
        data[34] = 0x10;
        data[35] = 5;
        data[36] = 6;
        data[37] = 7;

        var control = Single<PentaxImageControlDirectory>(bigEndian, "PENTAX K-5", (0x0247, data));

        Assert.Equal(2, control.GetInt32(PentaxImageControlDirectory.TagSaturation));
        Assert.False(control.ContainsTag(PentaxImageControlDirectory.TagHue));
        Assert.Equal(-1, control.GetInt32(PentaxImageControlDirectory.TagContrast));
        Assert.Equal("Sepia", control.GetDescription(PentaxImageControlDirectory.TagBWToning));
        Assert.False(control.ContainsTag(PentaxImageControlDirectory.TagBleachBypassToning));
        Assert.Equal("R-5%, G+6%, B+7%", control.GetDescription(PentaxImageControlDirectory.TagBWFilter));
        Assert.Equal("2 (medium)", control.GetDescription(PentaxImageControlDirectory.TagBWGrainEffect));
        Assert.Equal("Magenta", control.GetDescription(PentaxImageControlDirectory.TagCrossProcessingColorTone));
    }

    private static void WriteUInt16(byte[] data, int index, int value, bool bigEndian)
    {
        data[index] = (byte)(bigEndian ? value >> 8 : value);
        data[index + 1] = (byte)(bigEndian ? value : value >> 8);
    }

    private const int ShortFlag = 0x10000;
    private const int LongFlag = 0x20000;

    /// <summary>Reads a main table tag with 16 bit values and returns its description.</summary>
    private static string? Describe(string make, string model, int tag, params int[] values)
    {
        // Little endian file
        var data = values.SelectMany(v => new[] { (byte)v, (byte)(v >> 8) }).ToArray();
        var pentax = Read(make, false, model, (tag | ShortFlag, data)).OfType<PentaxType2MakernoteDirectory>().Single();
        return pentax.GetDescription(tag);
    }

    [Theory]
    [InlineData("PENTAX K-1", 0xe, new[] { 17, 0 }, "Center, Single Point")]
    [InlineData("PENTAX K-1", 0xe, new[] { 273, 5 }, "Zone Select Center, Expanded Area 33-point (L)")]
    [InlineData("PENTAX K-1", 0xe, new[] { 0xfffd }, "Automatic Tracking AF")]
    [InlineData("PENTAX K-1", 0xe, new[] { 40 }, "Unknown (40)")]
    [InlineData("PENTAX K-3 II", 0xe, new[] { 14, 5 }, "Center, Expanded Area 27-point (L)")]
    [InlineData("PENTAX K-3 II", 0xe, new[] { 270 }, "Zone Select Center")]
    [InlineData("PENTAX K-5", 0xe, new[] { 6, 1 }, "Center, Expanded Area")]
    [InlineData("PENTAX K-5", 0xe, new[] { 0xfffa }, "Auto 2")]
    [InlineData("PENTAX K-3", 0xf, new[] { 0x2001 }, "Top-left, Center")]
    [InlineData("PENTAX K-3", 0xf, new[] { 0 }, "(none)")]
    [InlineData("PENTAX K10D", 0xf, new[] { 5 }, "Center")]
    [InlineData("PENTAX K10D", 0xf, new[] { 0xffff }, "None")]
    [InlineData("PENTAX K10D", 0xf, new[] { 12 }, "Unknown (0xc)")]
    [InlineData("PENTAX K10D", 0xc, new[] { 0x100, 0x3f }, "Auto, Fired, Internal")]
    [InlineData("PENTAX K10D", 0xc, new[] { 0x1ff }, "Unknown (0x1ff)")]
    [InlineData("PENTAX K10D", 0xd, new[] { 0x111 }, "AF-C (Release-priority)")]
    [InlineData("PENTAX K10D", 0xb, new[] { 5, 3 }, "Portrait, 3")]
    [InlineData("PENTAX Optio 555", 0xb, new[] { 1 }, "M")]
    [InlineData("PENTAX K10D", 0xb, new[] { 1 }, "Shutter Speed Priority")]
    public void DescribesModelDependentMainTags(string model, int tag, int[] values, string expected)
    {
        Assert.Equal(expected, Describe("PENTAX Corporation", model, tag, values));
    }

    [Fact]
    public void DescribesAsahiFocusMode()
    {
        Assert.Equal("Macro (2)", Describe("Asahi Optical Co.,Ltd.", "PENTAX Optio 33LF", 0xd, 2));
    }

    [Fact]
    public void DescribesPictureModeAndDriveMode()
    {
        var pentax = Read("PENTAX Corporation", false, "PENTAX K-5",
            (0x33, [5, 0, 1]),
            (0x34, [1, 2, 4, 0x10])).OfType<PentaxType2MakernoteDirectory>().Single();
        Assert.Equal("Aperture Priority, 1/3 EV steps", pentax.GetDescription(PentaxType2MakernoteDirectory.TagPictureMode2));
        Assert.Equal("Continuous, Self-timer (2 s), Remote Continuous Shooting, HDR", pentax.GetDescription(PentaxType2MakernoteDirectory.TagDriveMode));
    }

    [Fact]
    public void DescribesAFPointsInFocusOfIstD()
    {
        var pentax = Read("PENTAX Corporation", false, "PENTAX *ist D",
            (0x3c | LongFlag, [0x21, 0x00, 0xf8, 0x10])).OfType<PentaxType2MakernoteDirectory>().Single();
        // Only the lowest eleven bits count
        Assert.Equal("Upper-left, Center", pentax.GetDescription(PentaxType2MakernoteDirectory.TagAFPointsInFocus2));
    }

    private static T Single<T>(bool bigEndian, string model, params (int Tag, byte[] Data)[] entries)
        where T : MetadataExtractor.Directory
    {
        var directory = Assert.Single(Read(bigEndian, model, entries).OfType<T>());
        Assert.Empty(directory.Errors);
        return directory;
    }

    private static List<MetadataExtractor.Directory> Read(bool bigEndian, string model, params (int Tag, byte[] Data)[] entries)
        => Read("PENTAX Corporation", bigEndian, model, entries);

    private static List<MetadataExtractor.Directory> Read(string make, bool bigEndian, string model, params (int Tag, byte[] Data)[] entries)
    {
        var directories = new ExifReader().Extract(new ByteArrayReader(Build(make, bigEndian, model, entries)), exifStartOffset: 0).ToList();

        var pentax = Assert.Single(directories.OfType<PentaxType2MakernoteDirectory>());
        Assert.Empty(pentax.Errors);
        return directories;
    }

    /// <summary>Builds a TIFF file with a "PENTAX " maker note that has the given tags with undefined values.</summary>
    private static byte[] Build(string make, bool bigEndian, string model, (int Tag, byte[] Data)[] entries)
    {
        var stream = new MemoryStream();
        void Bytes(byte[] values) => stream.Write(values, 0, values.Length);
        void U16(int value) => Bytes(bigEndian ? [(byte)(value >> 8), (byte)value] : [(byte)value, (byte)(value >> 8)]);
        void U32(int value) { if (bigEndian) { U16(value >> 16); U16(value & 0xffff); } else { U16(value & 0xffff); U16(value >> 16); } }
        void Entry(int tag, int type, int count, int value)
        {
            U16(tag); U16(type); U32(count); U32(value);
        }
        byte[] Text(string value) => [.. Encoding.ASCII.GetBytes(value), 0];

        var makeBytes = Text(make);
        var modelBytes = Text(model);

        // TIFF header
        Bytes(bigEndian ? [(byte)'M', (byte)'M'] : [(byte)'I', (byte)'I']);
        U16(42);
        U32(8);

        // IFD0: Make, Model, Exif IFD pointer
        const int ifd0Size = 2 + 3 * 12 + 4;
        int makeOffset = 8 + ifd0Size;
        int modelOffset = makeOffset + makeBytes.Length;
        int exifOffset = modelOffset + modelBytes.Length;
        U16(3);
        Entry(0x010F, 2, makeBytes.Length, makeOffset);
        Entry(0x0110, 2, modelBytes.Length, modelOffset);
        Entry(0x8769, 4, 1, exifOffset);
        U32(0);
        Bytes(makeBytes);
        Bytes(modelBytes);

        // The maker note has its offsets relative to its start, after the 10 byte header
        byte[] header = [.. "PENTAX \0"u8, (byte)(bigEndian ? 'M' : 'I'), (byte)(bigEndian ? 'M' : 'I')];
        int ifdSize = 2 + entries.Length * 12 + 4;
        int dataSize = entries.Where(e => e.Data.Length > 4).Sum(e => e.Data.Length);
        int noteLength = header.Length + ifdSize + dataSize;

        // Exif IFD: MakerNote
        int noteOffset = exifOffset + 2 + 12 + 4;
        U16(1);
        Entry(0x927C, 7, noteLength, noteOffset);
        U32(0);

        Bytes(header);
        U16(entries.Length);
        var nextData = header.Length + ifdSize;
        foreach (var (flaggedTag, data) in entries)
        {
            // Tags flagged as shorts hold 16 bit values that are already in the byte order of the file
            var tag = flaggedTag & 0xffff;
            var type = (flaggedTag & ShortFlag) != 0 ? 3 : (flaggedTag & LongFlag) != 0 ? 4 : 7;
            var count = type == 3 ? data.Length / 2 : type == 4 ? data.Length / 4 : data.Length;
            if (data.Length <= 4)
            {
                U16(tag); U16(type); U32(count);
                Bytes([.. data, .. new byte[4 - data.Length]]);
            }
            else
            {
                Entry(tag, type, count, nextData);
                nextData += data.Length;
            }
        }

        U32(0);
        foreach (var (_, data) in entries.Where(e => e.Data.Length > 4))
            Bytes(data);

        return stream.ToArray();
    }
}
