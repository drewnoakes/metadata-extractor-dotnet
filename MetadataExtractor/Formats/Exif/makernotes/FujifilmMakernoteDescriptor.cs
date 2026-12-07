// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MetadataExtractor.Formats.Exif.Makernotes;

/// <summary>
/// Provides human-readable string representations of tag values stored in a <see cref="FujifilmMakernoteDirectory"/>.
/// </summary>
/// <summary>
/// Fujifilm added their Makernote tag from the Year 2000's models (e.g.Finepix1400,
/// Finepix4700). It uses IFD format and start from ASCII character 'FUJIFILM', and next 4
/// bytes (value 0x000c) points the offset to first IFD entry.
/// <code>
/// :0000: 46 55 4A 49 46 49 4C 4D-0C 00 00 00 0F 00 00 00 :0000: FUJIFILM........
/// :0010: 07 00 04 00 00 00 30 31-33 30 00 10 02 00 08 00 :0010: ......0130......
/// </code>
/// There are two big differences to the other manufacturers.
/// <list type="bullet">
/// <item>Fujifilm's Exif data uses Motorola align, but Makernote ignores it and uses Intel align.</item>
/// <item>
/// The other manufacturer's Makernote counts the "offset to data" from the first byte of TIFF header
/// (same as the other IFD), but Fujifilm counts it from the first byte of Makernote itself.
/// </item>
/// </list>
/// </summary>
/// <author>Drew Noakes https://drewnoakes.com</author>
public sealed class FujifilmMakernoteDescriptor(FujifilmMakernoteDirectory directory)
    : TagDescriptor<FujifilmMakernoteDirectory>(directory)
{
    private static readonly Dictionary<int, string> _clarity = new()
    {
        { -5000, "-5" },
        { -4000, "-4" },
        { -3000, "-3" },
        { -2000, "-2" },
        { -1000, "-1" },
        { 0, "0" },
        { 1000, "1" },
        { 2000, "2" },
        { 3000, "3" },
        { 4000, "4" },
        { 5000, "5" },
    };

    private static readonly Dictionary<int, string> _afMode = new()
    {
        { 0, "No" },
        { 1, "Single Point" },
        { 256, "Zone" },
        { 512, "Wide/Tracking" },
    };

    private static readonly Dictionary<int, string> _multipleExposure = new()
    {
        { 1, "Additive" },
        { 2, "Average" },
        { 3, "Light" },
        { 4, "Dark" },
    };

    private static readonly Dictionary<int, string> _lensModulationOptimizer = new()
    {
        { 0, "Off" },
        { 1, "On" },
    };

    private static readonly Dictionary<int, string> _grainEffectRoughness = new()
    {
        { 0, "Off" },
        { 32, "Weak" },
        { 64, "Strong" },
    };

    private static readonly Dictionary<int, string> _colorChromeEffect = new()
    {
        { 0, "Off" },
        { 32, "Weak" },
        { 64, "Strong" },
    };

    private static readonly Dictionary<int, string> _grainEffectSize = new()
    {
        { 0, "Off" },
        { 16, "Small" },
        { 32, "Large" },
    };

    private static readonly Dictionary<int, string> _cropMode = new()
    {
        { 0, "n/a" },
        { 1, "Full-frame on GFX" },
        { 2, "Sports Finder Mode" },
        { 4, "Electronic Shutter 1.25x Crop" },
        { 8, "Digital Tele-Conv" },
    };

    private static readonly Dictionary<int, string> _colorChromeFxBlue = new()
    {
        { 0, "Off" },
        { 32, "Weak" },
        { 64, "Strong" },
    };

    private static readonly Dictionary<int, string> _shutterType = new()
    {
        { 0, "Mechanical" },
        { 1, "Electronic" },
        { 2, "Electronic (long shutter speed)" },
        { 3, "Electronic Front Curtain" },
    };

    private static readonly Dictionary<int, string> _whiteBalanceBracketing = new()
    {
        { 511, "+/- 1" },
        { 767, "+/- 2" },
        { 1023, "+/- 3" },
    };

    private static readonly Dictionary<int, string> _compositeImageMode = new()
    {
        { 0, "n/a" },
        { 1, "Pro Low-light" },
        { 2, "Pro Focus" },
        { 32, "Panorama" },
        { 128, "HDR" },
        { 1024, "Multi-exposure" },
    };

    private static readonly Dictionary<int, string> _panoramaDirection = new()
    {
        { 1, "Right" },
        { 2, "Left" },
        { 3, "Up" },
        { 4, "Down" },
    };

    private static readonly Dictionary<int, string> _advancedFilter = new()
    {
        { 65536, "Pop Color" },
        { 131072, "Hi Key" },
        { 196608, "Toy Camera" },
        { 262144, "Miniature" },
        { 327680, "Dynamic Tone" },
        { 393217, "Partial Color Red" },
        { 393218, "Partial Color Yellow" },
        { 393219, "Partial Color Green" },
        { 393220, "Partial Color Blue" },
        { 393221, "Partial Color Orange" },
        { 393222, "Partial Color Purple" },
        { 458752, "Soft Focus" },
        { 589824, "Low Key" },
        { 1048576, "Light Leak" },
        { 1245184, "Expired Film Green" },
        { 1245185, "Expired Film Red" },
        { 1245186, "Expired Film Neutral" },
    };

    private static readonly Dictionary<int, string> _sceneRecognition = new()
    {
        { 0, "Unrecognized" },
        { 256, "Portrait Image" },
        { 259, "Night Portrait" },
        { 261, "Backlit Portrait" },
        { 512, "Landscape Image" },
        { 768, "Night Scene" },
        { 1024, "Macro" },
    };

    private static readonly Dictionary<int, string> _imageGeneration = new()
    {
        { 0, "Original Image" },
        { 1, "Re-developed from RAW" },
    };

    private static readonly Dictionary<int, string> _dRangePriority = new()
    {
        { 0, "Auto" },
        { 1, "Fixed" },
    };

    private static readonly Dictionary<int, string> _dRangePriorityAuto = new()
    {
        { 1, "Weak" },
        { 2, "Strong" },
        { 3, "Plus" },
    };

    private static readonly Dictionary<int, string> _dRangePriorityFixed = new()
    {
        { 1, "Weak" },
        { 2, "Strong" },
    };

    private static readonly Dictionary<int, string> _videoRecordingMode = new()
    {
        { 0, "Normal" },
        { 16, "F-log" },
        { 32, "HLG" },
        { 48, "F-log2" },
    };

    private static readonly Dictionary<int, string> _peripheralLighting = new()
    {
        { 0, "Off" },
        { 1, "On" },
    };

    private static readonly Dictionary<int, string> _videoCompression = new()
    {
        { 1, "Log GOP" },
        { 2, "All Intra" },
    };

    private static readonly Dictionary<int, string> _fullHdHighSpeedRec = new()
    {
        { 1, "Off" },
        { 2, "On" },
    };

    public override string? GetDescription(int tagType)
    {
        return tagType switch
        {
            FujifilmMakernoteDirectory.TagClarity => LookupInt(FujifilmMakernoteDirectory.TagClarity, _clarity),
            FujifilmMakernoteDirectory.TagAfMode => LookupInt(FujifilmMakernoteDirectory.TagAfMode, _afMode),
            FujifilmMakernoteDirectory.TagMultipleExposure => LookupInt(FujifilmMakernoteDirectory.TagMultipleExposure, _multipleExposure),
            FujifilmMakernoteDirectory.TagLensModulationOptimizer => LookupInt(FujifilmMakernoteDirectory.TagLensModulationOptimizer, _lensModulationOptimizer),
            FujifilmMakernoteDirectory.TagGrainEffectRoughness => LookupInt(FujifilmMakernoteDirectory.TagGrainEffectRoughness, _grainEffectRoughness),
            FujifilmMakernoteDirectory.TagColorChromeEffect => LookupInt(FujifilmMakernoteDirectory.TagColorChromeEffect, _colorChromeEffect),
            FujifilmMakernoteDirectory.TagGrainEffectSize => LookupInt(FujifilmMakernoteDirectory.TagGrainEffectSize, _grainEffectSize),
            FujifilmMakernoteDirectory.TagCropMode => LookupInt(FujifilmMakernoteDirectory.TagCropMode, _cropMode),
            FujifilmMakernoteDirectory.TagColorChromeFxBlue => LookupInt(FujifilmMakernoteDirectory.TagColorChromeFxBlue, _colorChromeFxBlue),
            FujifilmMakernoteDirectory.TagShutterType => LookupInt(FujifilmMakernoteDirectory.TagShutterType, _shutterType),
            FujifilmMakernoteDirectory.TagWhiteBalanceBracketing => LookupInt(FujifilmMakernoteDirectory.TagWhiteBalanceBracketing, _whiteBalanceBracketing, true),
            FujifilmMakernoteDirectory.TagCompositeImageMode => LookupInt(FujifilmMakernoteDirectory.TagCompositeImageMode, _compositeImageMode),
            FujifilmMakernoteDirectory.TagPanoramaDirection => LookupInt(FujifilmMakernoteDirectory.TagPanoramaDirection, _panoramaDirection),
            FujifilmMakernoteDirectory.TagAdvancedFilter => LookupInt(FujifilmMakernoteDirectory.TagAdvancedFilter, _advancedFilter, true),
            FujifilmMakernoteDirectory.TagSceneRecognition => LookupInt(FujifilmMakernoteDirectory.TagSceneRecognition, _sceneRecognition, true),
            FujifilmMakernoteDirectory.TagImageGeneration => LookupInt(FujifilmMakernoteDirectory.TagImageGeneration, _imageGeneration),
            FujifilmMakernoteDirectory.TagDRangePriority => LookupInt(FujifilmMakernoteDirectory.TagDRangePriority, _dRangePriority),
            FujifilmMakernoteDirectory.TagDRangePriorityAuto => LookupInt(FujifilmMakernoteDirectory.TagDRangePriorityAuto, _dRangePriorityAuto),
            FujifilmMakernoteDirectory.TagDRangePriorityFixed => LookupInt(FujifilmMakernoteDirectory.TagDRangePriorityFixed, _dRangePriorityFixed),
            FujifilmMakernoteDirectory.TagVideoRecordingMode => LookupInt(FujifilmMakernoteDirectory.TagVideoRecordingMode, _videoRecordingMode, true),
            FujifilmMakernoteDirectory.TagPeripheralLighting => LookupInt(FujifilmMakernoteDirectory.TagPeripheralLighting, _peripheralLighting),
            FujifilmMakernoteDirectory.TagVideoCompression => LookupInt(FujifilmMakernoteDirectory.TagVideoCompression, _videoCompression),
            FujifilmMakernoteDirectory.TagFullHdHighSpeedRec => LookupInt(FujifilmMakernoteDirectory.TagFullHdHighSpeedRec, _fullHdHighSpeedRec),
            FujifilmMakernoteDirectory.TagMakernoteVersion => GetMakernoteVersionDescription(),
            FujifilmMakernoteDirectory.TagSharpness => GetSharpnessDescription(),
            FujifilmMakernoteDirectory.TagWhiteBalance => GetWhiteBalanceDescription(),
            FujifilmMakernoteDirectory.TagColorSaturation => GetColorSaturationDescription(),
            FujifilmMakernoteDirectory.TagTone => GetToneDescription(),
            FujifilmMakernoteDirectory.TagContrast => GetContrastDescription(),
            FujifilmMakernoteDirectory.TagNoiseReduction => GetNoiseReductionDescription(),
            FujifilmMakernoteDirectory.TagHighIsoNoiseReduction => GetHighIsoNoiseReductionDescription(),
            FujifilmMakernoteDirectory.TagFlashMode => GetFlashModeDescription(),
            FujifilmMakernoteDirectory.TagFlashEv => GetFlashExposureValueDescription(),
            FujifilmMakernoteDirectory.TagMacro => GetMacroDescription(),
            FujifilmMakernoteDirectory.TagFocusMode => GetFocusModeDescription(),
            FujifilmMakernoteDirectory.TagSlowSync => GetSlowSyncDescription(),
            FujifilmMakernoteDirectory.TagPictureMode => GetPictureModeDescription(),
            FujifilmMakernoteDirectory.TagExrAuto => GetExrAutoDescription(),
            FujifilmMakernoteDirectory.TagExrMode => GetExrModeDescription(),
            FujifilmMakernoteDirectory.TagAutoBracketing => GetAutoBracketingDescription(),
            FujifilmMakernoteDirectory.TagFinePixColor => GetFinePixColorDescription(),
            FujifilmMakernoteDirectory.TagBlurWarning => GetBlurWarningDescription(),
            FujifilmMakernoteDirectory.TagFocusWarning => GetFocusWarningDescription(),
            FujifilmMakernoteDirectory.TagAutoExposureWarning => GetAutoExposureWarningDescription(),
            FujifilmMakernoteDirectory.TagDynamicRange => GetDynamicRangeDescription(),
            FujifilmMakernoteDirectory.TagFilmMode => GetFilmModeDescription(),
            FujifilmMakernoteDirectory.TagDynamicRangeSetting => GetDynamicRangeSettingDescription(),
            _ => base.GetDescription(tagType),
        };
    }

    public string? GetMakernoteVersionDescription()
    {
        return GetVersionBytesDescription(FujifilmMakernoteDirectory.TagMakernoteVersion, 2);
    }

    public string? GetSharpnessDescription()
    {
        if (!Directory.TryGetInt32(FujifilmMakernoteDirectory.TagSharpness, out int value))
            return null;

        return value switch
        {
            1 => "Softest",
            2 => "Soft",
            3 => "Normal",
            4 => "Hard",
            5 => "Hardest",
            0x82 => "Medium Soft",
            0x84 => "Medium Hard",
            0x8000 => "Film Simulation",
            0xFFFF => "N/A",
            _ => "Unknown (" + value + ")",
        };
    }

    public string? GetWhiteBalanceDescription()
    {
        if (!Directory.TryGetInt32(FujifilmMakernoteDirectory.TagWhiteBalance, out int value))
            return null;

        return value switch
        {
            0x000 => "Auto",
            0x100 => "Daylight",
            0x200 => "Cloudy",
            0x300 => "Daylight Fluorescent",
            0x301 => "Day White Fluorescent",
            0x302 => "White Fluorescent",
            0x303 => "Warm White Fluorescent",
            0x304 => "Living Room Warm White Fluorescent",
            0x400 => "Incandescence",
            0x500 => "Flash",
            0xf00 => "Custom White Balance",
            0xf01 => "Custom White Balance 2",
            0xf02 => "Custom White Balance 3",
            0xf03 => "Custom White Balance 4",
            0xf04 => "Custom White Balance 5",
            0xff0 => "Kelvin",
            _ => "Unknown (" + value + ")",
        };
    }

    public string? GetColorSaturationDescription()
    {
        if (!Directory.TryGetInt32(FujifilmMakernoteDirectory.TagColorSaturation, out int value))
            return null;

        return value switch
        {
            0x000 => "Normal",
            0x080 => "Medium High",
            0x100 => "High",
            0x180 => "Medium Low",
            0x200 => "Low",
            0x300 => "None (B&W)",
            0x301 => "B&W Green Filter",
            0x302 => "B&W Yellow Filter",
            0x303 => "B&W Blue Filter",
            0x304 => "B&W Sepia",
            0x8000 => "Film Simulation",
            _ => "Unknown (" + value + ")",
        };
    }

    public string? GetToneDescription()
    {
        if (!Directory.TryGetInt32(FujifilmMakernoteDirectory.TagTone, out int value))
            return null;

        return value switch
        {
            0x000 => "Normal",
            0x080 => "Medium High",
            0x100 => "High",
            0x180 => "Medium Low",
            0x200 => "Low",
            0x300 => "None (B&W)",
            0x8000 => "Film Simulation",
            _ => "Unknown (" + value + ")",
        };
    }

    public string? GetContrastDescription()
    {
        if (!Directory.TryGetInt32(FujifilmMakernoteDirectory.TagContrast, out int value))
            return null;

        return value switch
        {
            0x000 => "Normal",
            0x100 => "High",
            0x300 => "Low",
            _ => "Unknown (" + value + ")",
        };
    }

    public string? GetNoiseReductionDescription()
    {
        if (!Directory.TryGetInt32(FujifilmMakernoteDirectory.TagNoiseReduction, out int value))
            return null;
        return value switch
        {
            0x040 => "Low",
            0x080 => "Normal",
            0x100 => "N/A",
            _ => "Unknown (" + value + ")",
        };
    }

    public string? GetHighIsoNoiseReductionDescription()
    {
        if (!Directory.TryGetInt32(FujifilmMakernoteDirectory.TagHighIsoNoiseReduction, out int value))
            return null;

        return value switch
        {
            0x000 => "Normal",
            0x100 => "Strong",
            0x200 => "Weak",
            _ => "Unknown (" + value + ")",
        };
    }

    public string? GetFlashModeDescription()
    {
        return GetIndexedDescription(FujifilmMakernoteDirectory.TagFlashMode,
            "Auto", "On", "Off", "Red-eye Reduction", "External");
    }

    public string? GetFlashExposureValueDescription()
    {
        if (!Directory.TryGetRational(FujifilmMakernoteDirectory.TagFlashEv, out Rational value))
            return null;
        return value.ToSimpleString(allowDecimal: false) + " EV (Apex)";
    }

    public string? GetMacroDescription()
    {
        return GetIndexedDescription(FujifilmMakernoteDirectory.TagMacro,
            "Off", "On");
    }

    public string? GetFocusModeDescription()
    {
        return GetIndexedDescription(FujifilmMakernoteDirectory.TagFocusMode,
            "Auto Focus", "Manual Focus");
    }

    public string? GetSlowSyncDescription()
    {
        return GetIndexedDescription(FujifilmMakernoteDirectory.TagSlowSync,
            "Off", "On");
    }

    public string? GetPictureModeDescription()
    {
        if (!Directory.TryGetInt32(FujifilmMakernoteDirectory.TagPictureMode, out int value))
            return null;

        return value switch
        {
            0x000 => "Auto",
            0x001 => "Portrait scene",
            0x002 => "Landscape scene",
            0x003 => "Macro",
            0x004 => "Sports scene",
            0x005 => "Night scene",
            0x006 => "Program AE",
            0x007 => "Natural Light",
            0x008 => "Anti-blur",
            0x009 => "Beach & Snow",
            0x00a => "Sunset",
            0x00b => "Museum",
            0x00c => "Party",
            0x00d => "Flower",
            0x00e => "Text",
            0x00f => "Natural Light & Flash",
            0x010 => "Beach",
            0x011 => "Snow",
            0x012 => "Fireworks",
            0x013 => "Underwater",
            0x014 => "Portrait with Skin Correction",
            // skip 0x015
            0x016 => "Panorama",
            0x017 => "Night (Tripod)",
            0x018 => "Pro Low-light",
            0x019 => "Pro Focus",
            // skip 0x01a
            0x01b => "Dog Face Detection",
            0x01c => "Cat Face Detection",
            0x100 => "Aperture priority AE",
            0x200 => "Shutter priority AE",
            0x300 => "Manual exposure",
            _ => "Unknown (" + value + ")",
        };
    }

    public string? GetExrAutoDescription()
    {
        return GetIndexedDescription(FujifilmMakernoteDirectory.TagExrAuto,
            "Auto", "Manual");
    }

    public string? GetExrModeDescription()
    {
        if (!Directory.TryGetInt32(FujifilmMakernoteDirectory.TagExrMode, out int value))
            return null;

        return value switch
        {
            0x100 => "HR (High Resolution)",
            0x200 => "SN (Signal to Noise Priority)",
            0x300 => "DR (Dynamic Range Priority)",
            _ => "Unknown (" + value + ")",
        };
    }

    public string? GetAutoBracketingDescription()
    {
        return GetIndexedDescription(FujifilmMakernoteDirectory.TagAutoBracketing,
            "Off", "On", "No Flash & Flash");
    }

    public string? GetFinePixColorDescription()
    {
        if (!Directory.TryGetInt32(FujifilmMakernoteDirectory.TagFinePixColor, out int value))
            return null;
        return value switch
        {
            0x00 => "Standard",
            0x10 => "Chrome",
            0x30 => "B&W",
            _ => "Unknown (" + value + ")",
        };
    }

    public string? GetBlurWarningDescription()
    {
        return GetIndexedDescription(FujifilmMakernoteDirectory.TagBlurWarning,
            "No Blur Warning", "Blur warning");
    }

    public string? GetFocusWarningDescription()
    {
        return GetIndexedDescription(FujifilmMakernoteDirectory.TagFocusWarning,
            "Good Focus", "Out Of Focus");
    }

    public string? GetAutoExposureWarningDescription()
    {
        return GetIndexedDescription(FujifilmMakernoteDirectory.TagAutoExposureWarning,
            "AE Good", "Over Exposed");
    }

    public string? GetDynamicRangeDescription()
    {
        return GetIndexedDescription(FujifilmMakernoteDirectory.TagDynamicRange,
            1,
            "Standard", null, "Wide");
    }

    public string? GetFilmModeDescription()
    {
        if (!Directory.TryGetInt32(FujifilmMakernoteDirectory.TagFilmMode, out int value))
            return null;

        return value switch
        {
            0x000 => "F0/Standard (Provia) ",
            0x100 => "F1/Studio Portrait",
            0x110 => "F1a/Studio Portrait Enhanced Saturation",
            0x120 => "F1b/Studio Portrait Smooth Skin Tone (Astia)",
            0x130 => "F1c/Studio Portrait Increased Sharpness",
            0x200 => "F2/Fujichrome (Velvia)",
            0x300 => "F3/Studio Portrait Ex",
            0x400 => "F4/Velvia",
            0x500 => "Pro Neg. Std",
            0x501 => "Pro Neg. Hi",
            0x600 => "Classic Chrome",
            0x700 => "Eterna",
            0x800 => "Classic Negative",
            0x900 => "Bleach Bypass",
            0xa00 => "Nostalgic Neg",
            _ => "Unknown (" + value + ")",
        };
    }

    public string? GetDynamicRangeSettingDescription()
    {
        if (!Directory.TryGetInt32(FujifilmMakernoteDirectory.TagDynamicRangeSetting, out int value))
            return null;

        return value switch
        {
            0x000 => "Auto (100-400%)",
            0x001 => "Manual",
            0x100 => "Standard (100%)",
            0x200 => "Wide 1 (230%)",
            0x201 => "Wide 2 (400%)",
            0x8000 => "Film Simulation",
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
        if (values is null || values.Length < 2)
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

    private string? GetFormattedDouble(int tagType, string format)
    {
        return Directory.TryGetDouble(tagType, out var value)
            ? value.ToString(format, System.Globalization.CultureInfo.InvariantCulture)
            : null;
    }
}
