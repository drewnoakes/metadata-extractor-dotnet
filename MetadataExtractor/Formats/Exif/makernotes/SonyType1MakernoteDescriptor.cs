// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MetadataExtractor.Formats.Exif.Makernotes;

/// <summary>
/// Provides human-readable string representations of tag values stored in a <see cref="SonyType1MakernoteDirectory"/>.
/// Thanks to David Carson for the initial version of this class.
/// </summary>
/// <author>Drew Noakes https://drewnoakes.com</author>
public sealed class SonyType1MakernoteDescriptor(SonyType1MakernoteDirectory directory)
    : TagDescriptor<SonyType1MakernoteDirectory>(directory)
{
    private static readonly Dictionary<int, string> _flashAction = new()
    {
        { 0, "Did not fire" },
        { 1, "Flash Fired" },
        { 2, "External Flash Fired" },
        { 3, "Wireless Controlled Flash Fired" },
    };

    private static readonly Dictionary<int, string> _electronicFrontCurtainShutter = new()
    {
        { 0, "Off" },
        { 1, "On" },
    };

    private static readonly Dictionary<int, string> _afTracking = new()
    {
        { 0, "Off" },
        { 1, "Face tracking" },
        { 2, "Lock On AF" },
    };

    private static readonly Dictionary<int, string> _multiFrameNrEffect = new()
    {
        { 0, "Normal" },
        { 1, "High" },
    };

    private static readonly Dictionary<int, string> _rawFileType = new()
    {
        { 0, "Compressed RAW" },
        { 1, "Uncompressed RAW" },
        { 2, "Lossless Compressed RAW" },
        { 3, "Compressed RAW 2" },
        { 65535, "n/a" },
    };

    private static readonly Dictionary<int, string> _prioritySetInAwb = new()
    {
        { 0, "Standard" },
        { 1, "Ambience" },
        { 2, "White" },
    };

    private static readonly Dictionary<int, string> _meteringMode2 = new()
    {
        { 256, "Multi-segment" },
        { 512, "Center-weighted average" },
        { 769, "Spot (Standard)" },
        { 770, "Spot (Large)" },
        { 1024, "Average" },
        { 1280, "Highlight" },
    };

    private static readonly Dictionary<int, string> _jpegHeifSwitch = new()
    {
        { 0, "JPEG" },
        { 1, "HEIF" },
        { 65535, "n/a" },
    };

    private static readonly Dictionary<int, string> _stepCropShooting = new()
    {
        { 0, "35mm (Off)" },
        { 1, "50mm" },
        { 2, "70mm" },
    };

    private static readonly Dictionary<string, string> _variableLowPassFilter = new()
    {
        { "0 0", "n/a" },
        { "1 0", "Off" },
        { "1 1", "Standard" },
        { "1 2", "High" },
        { "65535 65535", "n/a" },
    };

    private static readonly Dictionary<string, string> _quality2 = new()
    {
        { "0 0", "n/a" },
        { "0 1", "Standard" },
        { "0 2", "Fine" },
        { "0 3", "Extra Fine" },
        { "0 4", "Light" },
        { "1 0", "RAW" },
        { "1 1", "RAW + Standard" },
        { "1 2", "RAW + Fine" },
        { "1 3", "RAW + Extra Fine" },
        { "1 4", "RAW + Light" },
        { "2 0", "S-size RAW" },
        { "2 1", "S-size RAW + Standard" },
        { "2 2", "S-size RAW + Fine" },
        { "2 3", "S-size RAW + Extra Fine" },
        { "2 4", "S-size RAW + Light" },
        { "3 0", "M-size RAW" },
        { "3 1", "M-size RAW + Standard" },
        { "3 2", "M-size RAW + Fine" },
        { "3 3", "M-size RAW + Extra Fine" },
        { "3 4", "M-size RAW + Light" },
        { "4 0", "Compressed RAW" },
        { "4 1", "Compressed RAW + Standard" },
        { "4 2", "Compressed RAW + Fine" },
        { "4 3", "Compressed RAW + Extra Fine" },
        { "4 4", "Compressed RAW + Light" },
        { "5 0", "Compressed (HQ) RAW" },
        { "5 1", "Compressed (HQ) RAW + Standard" },
        { "5 2", "Compressed (HQ) RAW + Fine" },
        { "5 3", "Compressed (HQ) RAW + Extra Fine" },
        { "5 4", "Compressed (HQ) RAW + Light" },
    };

    public override string? GetDescription(int tagType)
    {
        return tagType switch
        {
            SonyType1MakernoteDirectory.TagImageQuality => GetImageQualityDescription(),
            SonyType1MakernoteDirectory.TagFlashAction => LookupInt(SonyType1MakernoteDirectory.TagFlashAction, _flashAction),
            SonyType1MakernoteDirectory.TagElectronicFrontCurtainShutter => LookupInt(SonyType1MakernoteDirectory.TagElectronicFrontCurtainShutter, _electronicFrontCurtainShutter),
            SonyType1MakernoteDirectory.TagAfTracking => LookupInt(SonyType1MakernoteDirectory.TagAfTracking, _afTracking),
            SonyType1MakernoteDirectory.TagMultiFrameNrEffect => LookupInt(SonyType1MakernoteDirectory.TagMultiFrameNrEffect, _multiFrameNrEffect),
            SonyType1MakernoteDirectory.TagRawFileType => LookupInt(SonyType1MakernoteDirectory.TagRawFileType, _rawFileType),
            SonyType1MakernoteDirectory.TagPrioritySetInAwb => LookupInt(SonyType1MakernoteDirectory.TagPrioritySetInAwb, _prioritySetInAwb),
            SonyType1MakernoteDirectory.TagMeteringMode2 => LookupInt(SonyType1MakernoteDirectory.TagMeteringMode2, _meteringMode2, true),
            SonyType1MakernoteDirectory.TagJpegHeifSwitch => LookupInt(SonyType1MakernoteDirectory.TagJpegHeifSwitch, _jpegHeifSwitch),
            SonyType1MakernoteDirectory.TagStepCropShooting => LookupInt(SonyType1MakernoteDirectory.TagStepCropShooting, _stepCropShooting),
            SonyType1MakernoteDirectory.TagVariableLowPassFilter => LookupPair(SonyType1MakernoteDirectory.TagVariableLowPassFilter, _variableLowPassFilter),
            SonyType1MakernoteDirectory.TagQuality2 => LookupPair(SonyType1MakernoteDirectory.TagQuality2, _quality2),
            SonyType1MakernoteDirectory.TagExposureStandardAdjustment => GetSignedRationalDescription(SonyType1MakernoteDirectory.TagExposureStandardAdjustment),
            SonyType1MakernoteDirectory.TagShadows => GetSignedDescription(SonyType1MakernoteDirectory.TagShadows),
            SonyType1MakernoteDirectory.TagHighlights => GetSignedDescription(SonyType1MakernoteDirectory.TagHighlights),
            SonyType1MakernoteDirectory.TagFade => GetSignedDescription(SonyType1MakernoteDirectory.TagFade),
            SonyType1MakernoteDirectory.TagSharpnessRange => GetSignedDescription(SonyType1MakernoteDirectory.TagSharpnessRange),
            SonyType1MakernoteDirectory.TagClarity => GetSignedDescription(SonyType1MakernoteDirectory.TagClarity),
            SonyType1MakernoteDirectory.TagFocusFrameSize => GetFocusFrameSizeDescription(),
            SonyType1MakernoteDirectory.TagFlashExposureComp => GetFlashExposureCompensationDescription(),
            SonyType1MakernoteDirectory.TagTeleconverter => GetTeleconverterDescription(),
            SonyType1MakernoteDirectory.TagWhiteBalance => GetWhiteBalanceDescription(),
            SonyType1MakernoteDirectory.TagColorTemperature => GetColorTemperatureDescription(),
            SonyType1MakernoteDirectory.TagSceneMode => GetSceneModeDescription(),
            SonyType1MakernoteDirectory.TagZoneMatching => GetZoneMatchingDescription(),
            SonyType1MakernoteDirectory.TagDynamicRangeOptimiser => GetDynamicRangeOptimizerDescription(),
            SonyType1MakernoteDirectory.TagImageStabilisation => GetImageStabilizationDescription(),
            //              case SonyType1MakernoteDirectory.TagLensId:
            //                  // Unfortunately it seems that there is no definite mapping between a lens ID and a lens model
            //                  // https://web.archive.org/web/20100406004008/http://gvsoft.homedns.org/exif/makernote-sony-type1.html#0xb027
            //                  return getLensIDDescription();
            SonyType1MakernoteDirectory.TagColorMode => GetColorModeDescription(),
            SonyType1MakernoteDirectory.TagMacro => GetMacroDescription(),
            SonyType1MakernoteDirectory.TagExposureMode => GetExposureModeDescription(),
            SonyType1MakernoteDirectory.TagJpegQuality => GetJpegQualityDescription(),
            SonyType1MakernoteDirectory.TagAntiBlur => GetAntiBlurDescription(),
            SonyType1MakernoteDirectory.TagLongExposureNoiseReductionOrFocusMode => GetLongExposureNoiseReductionDescription(),
            SonyType1MakernoteDirectory.TagHighIsoNoiseReduction => GetHighIsoNoiseReductionDescription(),
            SonyType1MakernoteDirectory.TagPictureEffect => GetPictureEffectDescription(),
            SonyType1MakernoteDirectory.TagSoftSkinEffect => GetSoftSkinEffectDescription(),
            SonyType1MakernoteDirectory.TagVignettingCorrection => GetVignettingCorrectionDescription(),
            SonyType1MakernoteDirectory.TagLateralChromaticAberration => GetLateralChromaticAberrationDescription(),
            SonyType1MakernoteDirectory.TagDistortionCorrection => GetDistortionCorrectionDescription(),
            SonyType1MakernoteDirectory.TagAutoPortraitFramed => GetAutoPortraitFramedDescription(),
            SonyType1MakernoteDirectory.TagFocusMode => GetFocusModeDescription(),
            SonyType1MakernoteDirectory.TagAfPointSelected => GetAfPointSelectedDescription(),
            SonyType1MakernoteDirectory.TagSonyModelId => GetSonyModelIdDescription(),
            SonyType1MakernoteDirectory.TagAfMode => GetAfModeDescription(),
            SonyType1MakernoteDirectory.TagAfIlluminator => GetAfIlluminatorDescription(),
            SonyType1MakernoteDirectory.TagFlashLevel => GetFlashLevelDescription(),
            SonyType1MakernoteDirectory.TagReleaseMode => GetReleaseModeDescription(),
            SonyType1MakernoteDirectory.TagSequenceNumber => GetSequenceNumberDescription(),
            _ => base.GetDescription(tagType),
        };
    }

    public string? GetImageQualityDescription()
    {
        return GetIndexedDescription(SonyType1MakernoteDirectory.TagImageQuality,
            "RAW", "Super Fine", "Fine", "Standard", "Economy", "Extra Fine", "RAW + JPEG", "Compressed RAW", "Compressed RAW + JPEG");
    }

    public string? GetFlashExposureCompensationDescription()
    {
        return GetFormattedInt(SonyType1MakernoteDirectory.TagFlashExposureComp,
            "{0} EV");
    }

    public string? GetTeleconverterDescription()
    {
        if (!Directory.TryGetInt32(SonyType1MakernoteDirectory.TagTeleconverter, out int value))
            return null;

        return value switch
        {
            0x00 => "None",
            0x48 => "Minolta/Sony AF 2x APO (D)",
            0x50 => "Minolta AF 2x APO II",
            0x60 => "Minolta AF 2x APO",
            0x88 => "Minolta/Sony AF 1.4x APO (D)",
            0x90 => "Minolta AF 1.4x APO II",
            0xa0 => "Minolta AF 1.4x APO",
            _ => "Unknown (" + value + ")",
        };
    }

    public string? GetWhiteBalanceDescription()
    {
        if (!Directory.TryGetInt32(SonyType1MakernoteDirectory.TagWhiteBalance, out int value))
            return null;

        return value switch
        {
            0x00 => "Auto",
            0x01 => "Color Temperature/Color Filter",
            0x10 => "Daylight",
            0x20 => "Cloudy",
            0x30 => "Shade",
            0x40 => "Tungsten",
            0x50 => "Flash",
            0x60 => "Fluorescent",
            0x70 => "Custom",
            _ => "Unknown (" + value + ")",
        };
    }

    public string? GetColorTemperatureDescription()
    {
        if (!Directory.TryGetInt32(SonyType1MakernoteDirectory.TagColorTemperature, out int value))
            return null;
        if (value == 0)
            return "Auto";
        var kelvin = ((value & 0x00FF0000) >> 8) | ((value & unchecked((int)0xFF000000)) >> 24);
        return $"{kelvin} K";
    }

    public string? GetZoneMatchingDescription()
    {
        return GetIndexedDescription(SonyType1MakernoteDirectory.TagZoneMatching,
            "ISO Setting Used", "High Key", "Low Key");
    }

    public string? GetDynamicRangeOptimizerDescription()
    {
        if (!Directory.TryGetInt32(SonyType1MakernoteDirectory.TagDynamicRangeOptimiser, out int value))
            return null;

        return value switch
        {
            0 => "Off",
            1 => "Standard",
            2 => "Advanced Auto",
            3 => "Auto",
            8 => "Advanced LV1",
            9 => "Advanced LV2",
            10 => "Advanced LV3",
            11 => "Advanced LV4",
            12 => "Advanced LV5",
            16 => "LV1",
            17 => "LV2",
            18 => "LV3",
            19 => "LV4",
            20 => "LV5",
            _ => $"Unknown ({value})",
        };
    }

    public string? GetImageStabilizationDescription()
    {
        if (!Directory.TryGetInt32(SonyType1MakernoteDirectory.TagImageStabilisation, out int value))
            return null;

        return value switch
        {
            0 => "Off",
            1 => "On",
            _ => "N/A",
        };
    }

    public string? GetColorModeDescription()
    {
        if (!Directory.TryGetInt32(SonyType1MakernoteDirectory.TagColorMode, out int value))
            return null;

        return value switch
        {
            0 => "Standard",
            1 => "Vivid",
            2 => "Portrait",
            3 => "Landscape",
            4 => "Sunset",
            5 => "Night Portrait",
            6 => "Black & White",
            7 => "Adobe RGB",
            12 or 100 => "Neutral",
            13 or 101 => "Clear",
            14 or 102 => "Deep",
            15 or 103 => "Light",
            16 => "Autumn",
            17 => "Sepia",
            104 => "Night View",
            105 => "Autumn Leaves",
            _ => $"Unknown ({value})"
        };
    }

    public string? GetMacroDescription()
    {
        if (!Directory.TryGetInt32(SonyType1MakernoteDirectory.TagMacro, out int value))
            return null;

        return value switch
        {
            0 => "Off",
            1 => "On",
            2 => "Magnifying Glass/Super Macro",
            0xFFFF => "N/A",
            _ => $"Unknown ({value})",
        };
    }

    public string? GetExposureModeDescription()
    {
        if (!Directory.TryGetInt32(SonyType1MakernoteDirectory.TagExposureMode, out int value))
            return null;

        return value switch
        {
            0 => "Program",
            1 => "Portrait",
            2 => "Beach",
            3 => "Sports",
            4 => "Snow",
            5 => "Landscape",
            6 => "Auto",
            7 => "Aperture Priority",
            8 => "Shutter Priority",
            9 => "Night Scene / Twilight",
            10 => "Hi-Speed Shutter",
            11 => "Twilight Portrait",
            12 => "Soft Snap/Portrait",
            13 => "Fireworks",
            14 => "Smile Shutter",
            15 => "Manual",
            18 => "High Sensitivity",
            19 => "Macro",
            20 => "Advanced Sports Shooting",
            29 => "Underwater",
            33 => "Food",
            34 => "Panorama",
            35 => "Handheld Night Shot",
            36 => "Anti Motion Blur",
            37 => "Pet",
            38 => "Backlight Correction HDR",
            39 => "Superior Auto",
            40 => "Background Defocus",
            41 => "Soft Skin",
            42 => "3D Image",
            0xFFFF => "N/A",
            _ => $"Unknown ({value})",
        };
    }

    public string? GetJpegQualityDescription()
    {
        if (!Directory.TryGetInt32(SonyType1MakernoteDirectory.TagJpegQuality, out int value))
            return null;

        return value switch
        {
            0 => "Normal",
            1 => "Fine",
            2 => "Extra Fine",
            0xFFFF => "N/A",
            _ => $"Unknown ({value})",
        };
    }

    public string? GetAntiBlurDescription()
    {
        if (!Directory.TryGetInt32(SonyType1MakernoteDirectory.TagAntiBlur, out int value))
            return null;

        return value switch
        {
            0 => "Off",
            1 => "On (Continuous)",
            2 => "On (Shooting)",
            0xFFFF => "N/A",
            _ => $"Unknown ({value})",
        };
    }

    public string? GetLongExposureNoiseReductionDescription()
    {
        if (!Directory.TryGetInt32(SonyType1MakernoteDirectory.TagLongExposureNoiseReductionOrFocusMode, out int value))
            return null;

        return value switch
        {
            0 => "Off",
            1 => "On",
            0xFFFF => "N/A",
            _ => $"Unknown ({value})",
        };
    }

    public string? GetHighIsoNoiseReductionDescription()
    {
        if (!Directory.TryGetInt32(SonyType1MakernoteDirectory.TagHighIsoNoiseReduction, out int value))
            return null;

        return value switch
        {
            0 => "Off",
            1 => "On",
            2 => "Normal",
            3 => "High",
            0x100 => "Auto",
            0xffff => "N/A",
            _ => $"Unknown ({value})",
        };
    }

    public string? GetPictureEffectDescription()
    {
        if (!Directory.TryGetInt32(SonyType1MakernoteDirectory.TagPictureEffect, out int value))
            return null;

        return value switch
        {
            0 => "Off",
            1 => "Toy Camera",
            2 => "Pop Color",
            3 => "Posterization",
            4 => "Posterization B/W",
            5 => "Retro Photo",
            6 => "Soft High Key",
            7 => "Partial Color (red)",
            8 => "Partial Color (green)",
            9 => "Partial Color (blue)",
            10 => "Partial Color (yellow)",
            13 => "High Contrast Monochrome",
            16 => "Toy Camera (normal)",
            17 => "Toy Camera (cool)",
            18 => "Toy Camera (warm)",
            19 => "Toy Camera (green)",
            20 => "Toy Camera (magenta)",
            32 => "Soft Focus (low)",
            33 => "Soft Focus",
            34 => "Soft Focus (high)",
            48 => "Miniature (auto)",
            49 => "Miniature (top)",
            50 => "Miniature (middle horizontal)",
            51 => "Miniature (bottom)",
            52 => "Miniature (left)",
            53 => "Miniature (middle vertical)",
            54 => "Miniature (right)",
            64 => "HDR Painting (low)",
            65 => "HDR Painting",
            66 => "HDR Painting (high)",
            80 => "Rich-tone Monochrome",
            97 => "Water Color",
            98 => "Water Color 2",
            112 => "Illustration (low)",
            113 => "Illustration",
            114 => "Illustration (high)",
            _ => $"Unknown ({value})",
        };
    }

    public string? GetSoftSkinEffectDescription()
    {
        return GetIndexedDescription(SonyType1MakernoteDirectory.TagSoftSkinEffect,
            "Off", "Low", "Mid", "High");
    }

    public string? GetVignettingCorrectionDescription()
    {
        if (!Directory.TryGetUInt32(SonyType1MakernoteDirectory.TagVignettingCorrection, out uint value))
            return null;

        return value switch
        {
            0 => "Off",
            2 => "Auto",
            0xffffffff => "N/A",
            _ => $"Unknown ({value})",
        };
    }

    public string? GetLateralChromaticAberrationDescription()
    {
        if (!Directory.TryGetUInt32(SonyType1MakernoteDirectory.TagLateralChromaticAberration, out uint value))
            return null;

        return value switch
        {
            0 => "Off",
            2 => "Auto",
            0xffffffff => "N/A",
            _ => $"Unknown ({value})",
        };
    }

    public string? GetDistortionCorrectionDescription()
    {
        if (!Directory.TryGetUInt32(SonyType1MakernoteDirectory.TagDistortionCorrection, out uint value))
            return null;

        return value switch
        {
            0 => "Off",
            2 => "Auto",
            0xffffffff => "N/A",
            _ => $"Unknown ({value})",
        };
    }

    public string? GetAutoPortraitFramedDescription()
    {
        return GetIndexedDescription(SonyType1MakernoteDirectory.TagAutoPortraitFramed,
            "No", "Yes");
    }

    public string? GetFocusModeDescription()
    {
        return GetIndexedDescription(SonyType1MakernoteDirectory.TagFocusMode,
            "Manual", null, "AF-A", "AF-C", "AF-S", null, "DMF", "AF-D");
    }

    public string? GetAfPointSelectedDescription()
    {
        return GetIndexedDescription(SonyType1MakernoteDirectory.TagAfPointSelected,
            "Auto", "Center", "Top", "Upper-right", "Right", "Lower-right", "Bottom", "Lower-left", "Left", "Upper-left",
            "Far Right", "Far Left", "Upper-middle", "Near Right", "Lower-middle", "Near Left", "Upper Far Right",
            "Lower Far Right", "Lower Far Left", "Upper Far Left");
    }

    public string? GetSonyModelIdDescription()
    {
        if (!Directory.TryGetInt32(SonyType1MakernoteDirectory.TagSonyModelId, out int value))
            return null;

        return value switch
        {
            2 => "DSC-R1",
            256 => "DSLR-A100",
            257 => "DSLR-A900",
            258 => "DSLR-A700",
            259 => "DSLR-A200",
            260 => "DSLR-A350",
            261 => "DSLR-A300",
            262 => "DSLR-A900 (APS-C mode)",
            263 => "DSLR-A380/A390",
            264 => "DSLR-A330",
            265 => "DSLR-A230",
            266 => "DSLR-A290",
            269 => "DSLR-A850",
            270 => "DSLR-A850 (APS-C mode)",
            273 => "DSLR-A550",
            274 => "DSLR-A500",
            275 => "DSLR-A450",
            278 => "NEX-5",
            279 => "NEX-3",
            280 => "SLT-A33",
            281 => "SLT-A55V",
            282 => "DSLR-A560",
            283 => "DSLR-A580",
            284 => "NEX-C3",
            285 => "SLT-A35",
            286 => "SLT-A65V",
            287 => "SLT-A77V",
            288 => "NEX-5N",
            289 => "NEX-7",
            290 => "NEX-VG20E",
            291 => "SLT-A37",
            292 => "SLT-A57",
            293 => "NEX-F3",
            294 => "SLT-A99V",
            295 => "NEX-6",
            296 => "NEX-5R",
            297 => "DSC-RX100",
            298 => "DSC-RX1",
            299 => "NEX - VG900",
            300 => "NEX - VG30E",
            302 => "ILCE - 3000 / ILCE - 3500",
            303 => "SLT - A58",
            305 => "NEX - 3N",
            306 => "ILCE-7",
            307 => "NEX-5T",
            308 => "DSC-RX100M2",
            309 => "DSC-RX10",
            310 => "DSC-RX1R",
            311 => "ILCE-7R",
            312 => "ILCE-6000",
            313 => "ILCE-5000",
            317 => "DSC-RX100M3",
            318 => "ILCE-7S",
            319 => "ILCA-77M2",
            339 => "ILCE-5100",
            340 => "ILCE-7M2",
            341 => "DSC-RX100M4",
            342 => "DSC-RX10M2",
            344 => "DSC-RX1RM2",
            346 => "ILCE-QX1",
            347 => "ILCE-7RM2",
            350 => "ILCE-7SM2",
            353 => "ILCA-68",
            354 => "ILCA-99M2",
            355 => "DSC-RX10M3",
            356 => "DSC-RX100M5",
            357 => "ILCE-6300",
            358 => "ILCE-9",
            360 => "ILCE-6500",
            362 => "ILCE-7RM3",
            363 => "ILCE-7M3",
            364 => "DSC-RX0",
            365 => "DSC-RX10M4",
            366 => "DSC-RX100M6",
            367 => "DSC-HX99",
            369 => "DSC-RX100M5A",
            371 => "ILCE-6400",
            372 => "DSC-RX0M2",
            374 => "DSC-RX100M7",
            375 => "ILCE-7RM4",
            376 => "ILCE-9M2",
            378 => "ILCE-6600",
            379 => "ILCE-6100",
            380 => "ZV-1",
            381 => "ILCE-7C",
            383 => "ILCE-7SM3",
            _ => "Unknown (" + value + ")",
        };
    }

    public string? GetSceneModeDescription()
    {
        if (!Directory.TryGetInt32(SonyType1MakernoteDirectory.TagSceneMode, out int value))
            return null;

        return value switch
        {
            0 => "Standard",
            1 => "Portrait",
            2 => "Text",
            3 => "Night Scene",
            4 => "Sunset",
            5 => "Sports",
            6 => "Landscape",
            7 => "Night Portrait",
            8 => "Macro",
            9 => "Super Macro",
            16 => "Auto",
            17 => "Night View/Portrait",
            18 => "Sweep Panorama",
            19 => "Handheld Night Shot",
            20 => "Anti Motion Blur",
            21 => "Cont. Priority AE",
            22 => "Auto+",
            23 => "3D Sweep Panorama",
            24 => "Superior Auto",
            25 => "High Sensitivity",
            26 => "Fireworks",
            27 => "Food",
            28 => "Pet",
            _ => "Unknown (" + value + ")",
        };
    }

    public string? GetAfModeDescription()
    {
        if (!Directory.TryGetInt32(SonyType1MakernoteDirectory.TagAfMode, out int value))
            return null;

        return value switch
        {
            0 => "Default",
            1 => "Multi",
            2 => "Center",
            3 => "Spot",
            4 => "Flexible Spot",
            6 => "Touch",
            14 => "Manual Focus",
            15 => "Face Detected",
            0xffff => "n/a",
            _ => "Unknown (" + value + ")",
        };
    }

    public string? GetAfIlluminatorDescription()
    {
        if (!Directory.TryGetInt32(SonyType1MakernoteDirectory.TagAfIlluminator, out int value))
            return null;

        return value switch
        {
            0 => "Off",
            1 => "Auto",
            0xffff => "n/a",
            _ => "Unknown (" + value + ")",
        };
    }

    public string? GetFlashLevelDescription()
    {
        if (!Directory.TryGetInt32(SonyType1MakernoteDirectory.TagFlashLevel, out int value))
            return null;

        return value switch
        {
            -32768 => "Low",
            -3 => "-3/3",
            -2 => "-2/3",
            -1 => "-1/3",
            0 => "Normal",
            1 => "+1/3",
            2 => "+2/3",
            3 => "+3/3",
            128 => "n/a",
            32767 => "High",
            _ => "Unknown (" + value + ")",
        };
    }

    public string? GetReleaseModeDescription()
    {
        if (!Directory.TryGetInt32(SonyType1MakernoteDirectory.TagReleaseMode, out int value))
            return null;

        return value switch
        {
            0 => "Normal",
            2 => "Continuous",
            5 => "Exposure Bracketing",
            6 => "White Balance Bracketing",
            65535 => "n/a",
            _ => "Unknown (" + value + ")",
        };
    }

    private string? LookupInt(int tagType, Dictionary<int, string> map, bool unknownAsHex = false)
    {
        if (!Directory.TryGetInt32(tagType, out var value))
            return null;
        return map.TryGetValue(value, out var text) ? text : unknownAsHex ? $"Unknown (0x{value:x})" : $"Unknown ({value})";
    }

    private string? LookupPair(int tagType, Dictionary<string, string> map)
    {
        var values = Directory.GetInt32Array(tagType);
        if (values is null || values.Length != 2)
            return null;
        var key = string.Join(" ", values.Select(v => v.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        return map.TryGetValue(key, out var text) ? text : $"Unknown ({key})";
    }

    private string? GetSignedDescription(int tagType)
    {
        return Directory.TryGetInt32(tagType, out var value)
            ? value > 0 ? "+" + value.ToString(System.Globalization.CultureInfo.InvariantCulture) : value.ToString(System.Globalization.CultureInfo.InvariantCulture)
            : null;
    }

    private string? GetSignedRationalDescription(int tagType)
    {
        return Directory.TryGetDouble(tagType, out var value)
            ? value == 0 ? "0" : value.ToString("+0.0;-0.0", System.Globalization.CultureInfo.InvariantCulture)
            : null;
    }

    private string? GetFocusFrameSizeDescription()
    {
        var values = Directory.GetInt32Array(SonyType1MakernoteDirectory.TagFocusFrameSize);
        if (values is null || values.Length != 3)
            return null;
        return values[2] != 0 ? $"{values[0],3}x{values[1],3}" : "n/a";
    }

    public string? GetSequenceNumberDescription()
    {
        if (!Directory.TryGetInt32(SonyType1MakernoteDirectory.TagSequenceNumber, out int value))
            return null;

        return value switch
        {
            0 => "Single",
            65535 => "n/a",
            _ => value.ToString(),
        };
    }
}
