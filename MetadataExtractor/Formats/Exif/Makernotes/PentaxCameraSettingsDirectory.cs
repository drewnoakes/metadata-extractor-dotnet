// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using System.Globalization;
using static MetadataExtractor.Formats.Exif.Makernotes.PentaxBinary;

namespace MetadataExtractor.Formats.Exif.Makernotes;

/// <summary>
/// Camera settings (tag 0x0205) written by Pentax DSLRs. The values are the raw settings; the descriptor decodes them.
/// Some settings are only decoded for the models they are known to be valid for (K10D and K-5).
/// </summary>
/// <remarks>https://exiftool.org/TagNames/Pentax.html#CameraSettings</remarks>
public sealed class PentaxCameraSettingsDirectory : Directory
{
    public const int TagPictureMode2 = 0;
    public const int TagProgramLine = 1;
    public const int TagEvSteps = 2;
    public const int TagEDialInProgram = 3;
    public const int TagApertureRingUse = 4;
    public const int TagFlashOptions = 5;
    public const int TagMeteringMode2 = 6;
    public const int TagAFPointMode = 7;
    public const int TagFocusMode2 = 8;
    public const int TagAFPointSelected2 = 9;
    public const int TagIsoFloor = 10;
    public const int TagDriveMode2 = 11;
    public const int TagExposureBracketStepSize = 12;
    public const int TagBracketShotNumber = 13;
    public const int TagWhiteBalanceSet = 14;
    public const int TagMultipleExposureSet = 15;
    public const int TagRawAndJpgRecording = 16;
    public const int TagJpgRecordedPixels = 17;
    public const int TagLinkAEToAFPoint = 18;
    public const int TagSensitivitySteps = 19;
    public const int TagIsoAuto = 20;
    public const int TagFlashOptions2 = 21;
    public const int TagMeteringMode3 = 22;
    public const int TagSrActive = 23;
    public const int TagRotation = 24;
    public const int TagIsoSetting = 25;
    public const int TagTvExposureTimeSetting = 26;
    public const int TagAvApertureSetting = 27;
    public const int TagSvIsoSetting = 28;
    public const int TagBaseExposureCompensation = 29;

    private static readonly Dictionary<int, string> _tagNameMap = new()
    {
        { TagPictureMode2, "Picture Mode 2" },
        { TagProgramLine, "Program Line" },
        { TagEvSteps, "EV Steps" },
        { TagEDialInProgram, "E-Dial In Program" },
        { TagApertureRingUse, "Aperture Ring Use" },
        { TagFlashOptions, "Flash Options" },
        { TagMeteringMode2, "Metering Mode 2" },
        { TagAFPointMode, "AF Point Mode" },
        { TagFocusMode2, "Focus Mode 2" },
        { TagAFPointSelected2, "AF Point Selected 2" },
        { TagIsoFloor, "ISO Floor" },
        { TagDriveMode2, "Drive Mode 2" },
        { TagExposureBracketStepSize, "Exposure Bracket Step Size" },
        { TagBracketShotNumber, "Bracket Shot Number" },
        { TagWhiteBalanceSet, "White Balance Set" },
        { TagMultipleExposureSet, "Multiple Exposure Set" },
        { TagRawAndJpgRecording, "Raw And Jpg Recording" },
        { TagJpgRecordedPixels, "Jpg Recorded Pixels" },
        { TagLinkAEToAFPoint, "Link AE To AF Point" },
        { TagSensitivitySteps, "Sensitivity Steps" },
        { TagIsoAuto, "ISO Auto" },
        { TagFlashOptions2, "Flash Options 2" },
        { TagMeteringMode3, "Metering Mode 3" },
        { TagSrActive, "SR Active" },
        { TagRotation, "Rotation" },
        { TagIsoSetting, "ISO Setting" },
        { TagTvExposureTimeSetting, "Tv Exposure Time Setting" },
        { TagAvApertureSetting, "Av Aperture Setting" },
        { TagSvIsoSetting, "Sv ISO Setting" },
        { TagBaseExposureCompensation, "Base Exposure Compensation" },
    };

    public PentaxCameraSettingsDirectory() : base(_tagNameMap)
    {
        SetDescriptor(new PentaxCameraSettingsDescriptor(this));
    }

    public override string Name => "Pentax Camera Settings";

    internal static PentaxCameraSettingsDirectory FromReader(IndexedReader reader, int offset, int byteCount, string? model)
    {
        var directory = new PentaxCameraSettingsDirectory();

        // The K-01 has a longer, undecoded block
        if (byteCount >= 25)
            return directory;

        var isK10D = ModelMatches(model, @"(K10D|GX10)\b");
        var isK5 = ModelMatches(model, @"K-5\b");

        int Byte(int index) => reader.GetByte(offset + index);

        void Set(int tag, int index, int mask = 0xff)
        {
            if (index < byteCount)
                directory.Set(tag, Masked(Byte(index), mask));
        }

        Set(TagPictureMode2, 0);
        Set(TagProgramLine, 1, 0x03);
        Set(TagEvSteps, 1, 0x20);
        Set(TagEDialInProgram, 1, 0x40);
        Set(TagApertureRingUse, 1, 0x80);
        Set(TagFlashOptions, 2, 0xf0);
        Set(TagMeteringMode2, 2, 0x0f);
        Set(TagAFPointMode, 3, 0xf0);
        Set(TagFocusMode2, 3, 0x0f);

        // A big endian 16 bit value
        if (byteCount >= 6)
            directory.Set(TagAFPointSelected2, ReadUInt16Be(reader, offset + 4));

        Set(TagIsoFloor, 6);
        Set(TagDriveMode2, 7);
        Set(TagExposureBracketStepSize, 8);
        Set(TagBracketShotNumber, 9);
        Set(TagWhiteBalanceSet, 10, 0xf0);
        Set(TagMultipleExposureSet, 10, 0x0f);

        if (isK10D)
        {
            Set(TagRawAndJpgRecording, 13);
            Set(TagJpgRecordedPixels, 14, 0x03);
            Set(TagFlashOptions2, 16, 0xf0);
            Set(TagMeteringMode3, 16, 0x0f);
            Set(TagSrActive, 17, 0x80);
            Set(TagRotation, 17, 0x60);
            Set(TagIsoSetting, 17, 0x04);
            Set(TagSensitivitySteps, 17, 0x02);
            Set(TagTvExposureTimeSetting, 18);
            Set(TagAvApertureSetting, 19);
            Set(TagSvIsoSetting, 20);
            Set(TagBaseExposureCompensation, 21);
        }

        if (isK5)
        {
            Set(TagLinkAEToAFPoint, 14, 0x01);
            Set(TagSensitivitySteps, 14, 0x02);
            Set(TagIsoAuto, 14, 0x04);
        }

        return directory;
    }
}

public sealed class PentaxCameraSettingsDescriptor(PentaxCameraSettingsDirectory directory)
    : TagDescriptor<PentaxCameraSettingsDirectory>(directory)
{
    private static readonly Dictionary<int, string> _pictureMode2 = new()
    {
        { 0, "Scene Mode" },
        { 1, "Auto PICT" },
        { 2, "Program AE" },
        { 3, "Green Mode" },
        { 4, "Shutter Speed Priority" },
        { 5, "Aperture Priority" },
        { 6, "Program Tv Shift" },
        { 7, "Program Av Shift" },
        { 8, "Manual" },
        { 9, "Bulb" },
        { 10, "Aperture Priority, Off-Auto-Aperture" },
        { 11, "Manual, Off-Auto-Aperture" },
        { 12, "Bulb, Off-Auto-Aperture" },
        { 13, "Shutter & Aperture Priority AE" },
        { 15, "Sensitivity Priority AE" },
        { 16, "Flash X-Sync Speed AE" },
    };

    private static readonly Dictionary<int, string> _programLine = new()
    {
        { 0, "Normal" },
        { 1, "Hi Speed" },
        { 2, "Depth" },
        { 3, "MTF" },
    };

    private static readonly Dictionary<int, string> _flashOptions = new()
    {
        { 0, "Normal" },
        { 1, "Red-eye reduction" },
        { 2, "Auto" },
        { 3, "Auto, Red-eye reduction" },
        { 5, "Wireless (Master)" },
        { 6, "Wireless (Control)" },
        { 8, "Slow-sync" },
        { 9, "Slow-sync, Red-eye reduction" },
        { 10, "Trailing-curtain Sync" },
    };

    private static readonly Dictionary<int, string> _meteringModeBits = new()
    {
        { 0, "Center-weighted average" },
        { 1, "Spot" },
    };

    private static readonly Dictionary<int, string> _afPointModeBits = new()
    {
        { 0, "Select" },
        { 1, "Fixed Center" },
    };

    private static readonly Dictionary<int, string> _focusMode2 = new()
    {
        { 0, "Manual" },
        { 1, "AF-S" },
        { 2, "AF-C" },
        { 3, "AF-A" },
    };

    private static readonly Dictionary<int, string> _driveMode2Bits = new()
    {
        { 0, "Continuous" },
        { 1, "Continuous (Lo)" },
        { 2, "Self-timer (12 s)" },
        { 3, "Self-timer (2 s)" },
        { 4, "Remote Control (3 s delay)" },
        { 5, "Remote Control" },
        { 6, "Exposure Bracket" },
        { 7, "Multiple Exposure" },
    };

    private static readonly Dictionary<int, string> _bracketStepSize = new()
    {
        { 3, "0.3" },
        { 4, "0.5" },
        { 5, "0.7" },
        { 8, "1.0" },
        { 11, "1.3" },
        { 12, "1.5" },
        { 13, "1.7" },
        { 16, "2.0" },
    };

    private static readonly Dictionary<int, string> _bracketShotNumber = new()
    {
        { 0x00, "n/a" },
        { 0x02, "1 of 2" },
        { 0x12, "2 of 2" },
        { 0x03, "1 of 3" },
        { 0x13, "2 of 3" },
        { 0x23, "3 of 3" },
        { 0x05, "1 of 5" },
        { 0x15, "2 of 5" },
        { 0x25, "3 of 5" },
        { 0x35, "4 of 5" },
        { 0x45, "5 of 5" },
    };

    private static readonly Dictionary<int, string> _whiteBalanceSet = new()
    {
        { 0, "Auto" },
        { 1, "Daylight" },
        { 2, "Shade" },
        { 3, "Cloudy" },
        { 4, "Daylight Fluorescent" },
        { 5, "Day White Fluorescent" },
        { 6, "White Fluorescent" },
        { 7, "Tungsten" },
        { 8, "Flash" },
        { 9, "Manual" },
        { 12, "Set Color Temperature 1" },
        { 13, "Set Color Temperature 2" },
        { 14, "Set Color Temperature 3" },
    };

    private static readonly Dictionary<int, string> _rawAndJpgRecording = new()
    {
        { 0x01, "JPEG (Best)" },
        { 0x04, "RAW (PEF, Best)" },
        { 0x05, "RAW+JPEG (PEF, Best)" },
        { 0x08, "RAW (DNG, Best)" },
        { 0x09, "RAW+JPEG (DNG, Best)" },
        { 0x21, "JPEG (Better)" },
        { 0x24, "RAW (PEF, Better)" },
        { 0x25, "RAW+JPEG (PEF, Better)" },
        { 0x28, "RAW (DNG, Better)" },
        { 0x29, "RAW+JPEG (DNG, Better)" },
        { 0x41, "JPEG (Good)" },
        { 0x44, "RAW (PEF, Good)" },
        { 0x45, "RAW+JPEG (PEF, Good)" },
        { 0x48, "RAW (DNG, Good)" },
        { 0x49, "RAW+JPEG (DNG, Good)" },
    };

    private static readonly Dictionary<int, string> _jpgRecordedPixels = new()
    {
        { 0, "10 MP" },
        { 1, "6 MP" },
        { 2, "2 MP" },
    };

    private static readonly Dictionary<int, string> _rotation = new()
    {
        { 0, "Horizontal (normal)" },
        { 1, "Rotate 180" },
        { 2, "Rotate 90 CW" },
        { 3, "Rotate 270 CW" },
    };

    public override string? GetDescription(int tagType)
    {
        return tagType switch
        {
            PentaxCameraSettingsDirectory.TagPictureMode2 => GetPictureMode2Description(),
            PentaxCameraSettingsDirectory.TagProgramLine => GetProgramLineDescription(),
            PentaxCameraSettingsDirectory.TagEvSteps => GetEvStepsDescription(),
            PentaxCameraSettingsDirectory.TagEDialInProgram => GetIndexedDescription(tagType, "Tv or Av", "P Shift"),
            PentaxCameraSettingsDirectory.TagApertureRingUse => GetIndexedDescription(tagType, "Prohibited", "Permitted"),
            PentaxCameraSettingsDirectory.TagFlashOptions => GetFlashOptionsDescription(),
            PentaxCameraSettingsDirectory.TagMeteringMode2 => GetMeteringModeDescription(tagType),
            PentaxCameraSettingsDirectory.TagMeteringMode3 => GetMeteringModeDescription(tagType),
            PentaxCameraSettingsDirectory.TagAFPointMode => GetAFPointModeDescription(),
            PentaxCameraSettingsDirectory.TagFocusMode2 => GetFocusMode2Description(),
            PentaxCameraSettingsDirectory.TagAFPointSelected2 => GetAFPointSelected2Description(),
            PentaxCameraSettingsDirectory.TagIsoFloor => GetIsoFloorDescription(),
            PentaxCameraSettingsDirectory.TagDriveMode2 => GetDriveMode2Description(),
            PentaxCameraSettingsDirectory.TagExposureBracketStepSize => GetExposureBracketStepSizeDescription(),
            PentaxCameraSettingsDirectory.TagBracketShotNumber => GetBracketShotNumberDescription(),
            PentaxCameraSettingsDirectory.TagWhiteBalanceSet => GetWhiteBalanceSetDescription(),
            PentaxCameraSettingsDirectory.TagMultipleExposureSet => GetIndexedDescription(tagType, "Off", "On"),
            PentaxCameraSettingsDirectory.TagRawAndJpgRecording => GetRawAndJpgRecordingDescription(),
            PentaxCameraSettingsDirectory.TagJpgRecordedPixels => GetJpgRecordedPixelsDescription(),
            PentaxCameraSettingsDirectory.TagLinkAEToAFPoint => GetIndexedDescription(tagType, "Off", "On"),
            PentaxCameraSettingsDirectory.TagSensitivitySteps => GetIndexedDescription(tagType, "1 EV Steps", "As EV Steps"),
            PentaxCameraSettingsDirectory.TagIsoAuto => GetIndexedDescription(tagType, "Off", "On"),
            PentaxCameraSettingsDirectory.TagFlashOptions2 => GetFlashOptions2Description(),
            PentaxCameraSettingsDirectory.TagSrActive => GetIndexedDescription(tagType, "No", "Yes"),
            PentaxCameraSettingsDirectory.TagRotation => GetRotationDescription(),
            PentaxCameraSettingsDirectory.TagIsoSetting => GetIndexedDescription(tagType, "Manual", "Auto"),
            PentaxCameraSettingsDirectory.TagTvExposureTimeSetting => GetTvExposureTimeSettingDescription(),
            PentaxCameraSettingsDirectory.TagAvApertureSetting => GetAvApertureSettingDescription(),
            PentaxCameraSettingsDirectory.TagSvIsoSetting => GetSvIsoSettingDescription(),
            PentaxCameraSettingsDirectory.TagBaseExposureCompensation => GetBaseExposureCompensationDescription(),
            _ => base.GetDescription(tagType),
        };
    }

    public string? GetPictureMode2Description() => Lookup(Directory, PentaxCameraSettingsDirectory.TagPictureMode2, _pictureMode2);

    public string? GetProgramLineDescription() => Lookup(Directory, PentaxCameraSettingsDirectory.TagProgramLine, _programLine);

    public string? GetEvStepsDescription() => GetIndexedDescription(PentaxCameraSettingsDirectory.TagEvSteps, "1/2 EV Steps", "1/3 EV Steps");

    public string? GetFlashOptionsDescription() => Lookup(Directory, PentaxCameraSettingsDirectory.TagFlashOptions, _flashOptions);

    public string? GetFlashOptions2Description() => Lookup(Directory, PentaxCameraSettingsDirectory.TagFlashOptions2, _flashOptions);

    public string? GetMeteringModeDescription(int tagType) => Bitmask(Directory, tagType, "Multi-segment", _meteringModeBits);

    public string? GetAFPointModeDescription() => Bitmask(Directory, PentaxCameraSettingsDirectory.TagAFPointMode, "Auto", _afPointModeBits);

    public string? GetFocusMode2Description() => Lookup(Directory, PentaxCameraSettingsDirectory.TagFocusMode2, _focusMode2);

    public string? GetAFPointSelected2Description() => Bitmask(Directory, PentaxCameraSettingsDirectory.TagAFPointSelected2, "Auto", AfPointBits);

    public string? GetIsoFloorDescription() => GetPentaxIsoDescription(PentaxCameraSettingsDirectory.TagIsoFloor);

    public string? GetSvIsoSettingDescription() => GetPentaxIsoDescription(PentaxCameraSettingsDirectory.TagSvIsoSetting);

    public string? GetDriveMode2Description() => Bitmask(Directory, PentaxCameraSettingsDirectory.TagDriveMode2, "Single-frame", _driveMode2Bits);

    public string? GetExposureBracketStepSizeDescription() => Lookup(Directory, PentaxCameraSettingsDirectory.TagExposureBracketStepSize, _bracketStepSize);

    public string? GetBracketShotNumberDescription() => Lookup(Directory, PentaxCameraSettingsDirectory.TagBracketShotNumber, _bracketShotNumber);

    public string? GetWhiteBalanceSetDescription() => Lookup(Directory, PentaxCameraSettingsDirectory.TagWhiteBalanceSet, _whiteBalanceSet);

    public string? GetRawAndJpgRecordingDescription() => Lookup(Directory, PentaxCameraSettingsDirectory.TagRawAndJpgRecording, _rawAndJpgRecording);

    public string? GetJpgRecordedPixelsDescription() => Lookup(Directory, PentaxCameraSettingsDirectory.TagJpgRecordedPixels, _jpgRecordedPixels);

    public string? GetRotationDescription() => Lookup(Directory, PentaxCameraSettingsDirectory.TagRotation, _rotation);

    public string? GetTvExposureTimeSettingDescription()
    {
        return Directory.TryGetInt32(PentaxCameraSettingsDirectory.TagTvExposureTimeSetting, out var value)
            ? FormatExposureTime(Math.Pow(2, -PentaxEv(value - 68)))
            : null;
    }

    public string? GetAvApertureSettingDescription()
    {
        return Directory.TryGetInt32(PentaxCameraSettingsDirectory.TagAvApertureSetting, out var value)
            ? Math.Pow(2, PentaxEv(value - 68) / 2).ToString("0.0", CultureInfo.InvariantCulture)
            : null;
    }

    public string? GetBaseExposureCompensationDescription()
    {
        return Directory.TryGetInt32(PentaxCameraSettingsDirectory.TagBaseExposureCompensation, out var value)
            ? FormatSigned(PentaxEv(64 - value))
            : null;
    }

    private string? GetPentaxIsoDescription(int tagType)
    {
        return Directory.TryGetInt32(tagType, out var value)
            ? ((int)(100 * Math.Pow(2, PentaxEv(value - 32)) + 0.5)).ToString(CultureInfo.InvariantCulture)
            : null;
    }
}
