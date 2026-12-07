// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using System.Globalization;
using static MetadataExtractor.Formats.Exif.Makernotes.PentaxType2MakernoteDirectory;

namespace MetadataExtractor.Formats.Exif.Makernotes;

/// <summary>
/// Provides human-readable string representations of tag values stored in a <see cref="PentaxType2MakernoteDirectory"/>.
/// </summary>
/// <remarks>
/// Only tags with model-independent decoding are described here. Value tables are taken from
/// https://exiftool.org/TagNames/Pentax.html
/// </remarks>
public sealed partial class PentaxType2MakernoteDescriptor(PentaxType2MakernoteDirectory directory)
    : TagDescriptor<PentaxType2MakernoteDirectory>(directory)
{
    public override string? GetDescription(int tagType)
    {
        return tagType switch
        {
            TagPentaxVersion => GetPentaxVersionDescription(),
            TagPreviewImageSize => GetPreviewImageSizeDescription(),
            TagQuality => GetQualityDescription(),
            TagMeteringMode => GetMeteringModeDescription(),
            TagExposureCompensation => GetExposureCompensationDescription(),
            TagWhiteBalance => GetWhiteBalanceDescription(),
            TagWhiteBalanceMode => GetWhiteBalanceModeDescription(),
            TagBlueBalance => GetBlueBalanceDescription(),
            TagRedBalance => GetRedBalanceDescription(),
            TagDigitalZoom => GetDigitalZoomDescription(),
            TagSaturation => GetSaturationDescription(),
            TagContrast => GetContrastDescription(),
            TagSharpness => GetSharpnessDescription(),
            TagWorldTimeLocation => GetWorldTimeLocationDescription(),
            TagHometownDST => GetHometownDstDescription(),
            TagDestinationDST => GetDestinationDstDescription(),
            TagColorSpace => GetColorSpaceDescription(),
            TagRawImageSize => GetRawImageSizeDescription(),
            TagSensitivityAdjust => GetSensitivityAdjustDescription(),
            TagCameraTemperature => GetCameraTemperatureDescription(),
            TagAELock => GetAELockDescription(),
            TagNoiseReduction => GetNoiseReductionDescription(),
            _ => GetModelDependentDescription(tagType) ?? GetTableDescriptionForTag(tagType) ?? base.GetDescription(tagType),
        };
    }

    public string? GetPentaxVersionDescription()
    {
        return Directory.GetInt32Array(TagPentaxVersion) is { Length: > 0 } values
            ? string.Join(".", values.Select(v => v.ToString(CultureInfo.InvariantCulture)))
            : null;
    }

    public string? GetPreviewImageSizeDescription()
    {
        return Directory.GetInt32Array(TagPreviewImageSize) is { Length: 2 } values
            ? FormattableString.Invariant($"{values[0]}x{values[1]}")
            : null;
    }

    public string? GetRawImageSizeDescription()
    {
        return Directory.GetInt32Array(TagRawImageSize) is { Length: 2 } values
            ? FormattableString.Invariant($"{values[0]}x{values[1]}")
            : null;
    }

    public string? GetQualityDescription()
    {
        return GetValueDescription(TagQuality, value => value switch
        {
            0 => "Good",
            1 => "Better",
            2 => "Best",
            3 => "TIFF",
            4 => "RAW",
            5 => "Premium",
            7 => "RAW (pixel shift enabled)",
            8 => "Dynamic Pixel Shift",
            9 => "Monochrome",
            65535 => "n/a",
            _ => null,
        });
    }

    public string? GetMeteringModeDescription()
    {
        return GetValueDescription(TagMeteringMode, value => value switch
        {
            0 => "Multi-segment",
            1 => "Center-weighted average",
            2 => "Spot",
            6 => "Highlight",
            _ => null,
        });
    }

    public string? GetExposureCompensationDescription()
    {
        // One or two values; only the first is understood
        if (Directory.GetInt32Array(TagExposureCompensation) is not { Length: > 0 } values)
            return Directory.TryGetInt32(TagExposureCompensation, out int single) ? FormatSigned((single - 50) / 10.0) : null;

        return FormatSigned((values[0] - 50) / 10.0);
    }

    public string? GetWhiteBalanceDescription()
    {
        return GetValueDescription(TagWhiteBalance, value => value switch
        {
            0 => "Auto",
            1 => "Daylight",
            2 => "Shade",
            3 => "Fluorescent",
            4 => "Tungsten",
            5 => "Manual",
            6 => "Daylight Fluorescent",
            7 => "Day White Fluorescent",
            8 => "White Fluorescent",
            9 => "Flash",
            10 => "Cloudy",
            11 => "Warm White Fluorescent",
            14 => "Multi Auto",
            15 => "Color Temperature Enhancement",
            17 => "Kelvin",
            0xfffe => "Unknown",
            0xffff => "User-Selected",
            _ => null,
        });
    }

    public string? GetWhiteBalanceModeDescription()
    {
        return GetValueDescription(TagWhiteBalanceMode, value => value switch
        {
            1 => "Auto (Daylight)",
            2 => "Auto (Shade)",
            3 => "Auto (Flash)",
            4 => "Auto (Tungsten)",
            6 => "Auto (Daylight Fluorescent)",
            7 => "Auto (Day White Fluorescent)",
            8 => "Auto (White Fluorescent)",
            10 => "Auto (Cloudy)",
            0xfffe => "Unknown",
            0xffff => "User-Selected",
            _ => null,
        });
    }

    public string? GetBlueBalanceDescription() => GetScaledDescription(TagBlueBalance, 256.0);

    public string? GetRedBalanceDescription() => GetScaledDescription(TagRedBalance, 256.0);

    public string? GetDigitalZoomDescription() => GetScaledDescription(TagDigitalZoom, 100.0);

    public string? GetSaturationDescription()
    {
        return GetFirstValueDescription(TagSaturation, value => value switch
        {
            0 => "-2 (low)",
            1 => "0 (normal)",
            2 => "+2 (high)",
            3 => "-1 (medium low)",
            4 => "+1 (medium high)",
            5 => "-3 (very low)",
            6 => "+3 (very high)",
            7 => "-4 (minimum)",
            8 => "+4 (maximum)",
            65535 => "None",
            _ => null,
        });
    }

    public string? GetContrastDescription()
    {
        return GetFirstValueDescription(TagContrast, value => value switch
        {
            0 => "-2 (low)",
            1 => "0 (normal)",
            2 => "+2 (high)",
            3 => "-1 (medium low)",
            4 => "+1 (medium high)",
            5 => "-3 (very low)",
            6 => "+3 (very high)",
            7 => "-4 (minimum)",
            8 => "+4 (maximum)",
            65535 => "n/a",
            _ => null,
        });
    }

    public string? GetSharpnessDescription()
    {
        return GetFirstValueDescription(TagSharpness, value => value switch
        {
            0 => "-2 (soft)",
            1 => "0 (normal)",
            2 => "+2 (hard)",
            3 => "-1 (medium soft)",
            4 => "+1 (medium hard)",
            5 => "-3 (very soft)",
            6 => "+3 (very hard)",
            7 => "-4 (minimum)",
            8 => "+4 (maximum)",
            _ => null,
        });
    }

    public string? GetWorldTimeLocationDescription() => GetIndexedDescription(TagWorldTimeLocation, "Hometown", "Destination");

    public string? GetHometownDstDescription() => GetIndexedDescription(TagHometownDST, "No", "Yes");

    public string? GetDestinationDstDescription() => GetIndexedDescription(TagDestinationDST, "No", "Yes");

    public string? GetColorSpaceDescription() => GetIndexedDescription(TagColorSpace, "sRGB", "Adobe RGB");

    public string? GetSensitivityAdjustDescription()
    {
        return Directory.TryGetInt32(TagSensitivityAdjust, out int value)
            ? FormatSigned((value - 50) / 10.0)
            : null;
    }

    public string? GetCameraTemperatureDescription()
    {
        // Stored as a signed byte
        return Directory.TryGetInt32(TagCameraTemperature, out int value)
            ? FormattableString.Invariant($"{(sbyte)value} C")
            : null;
    }

    public string? GetAELockDescription() => GetIndexedDescription(TagAELock, "Off", "On");

    public string? GetNoiseReductionDescription() => GetIndexedDescription(TagNoiseReduction, "Off", "On");

    private string? GetTableDescription(int tagType, Dictionary<string, string> table)
    {
        // Single values and space separated arrays are both looked up as text
        string key;
        if (Directory.GetInt32Array(tagType) is { Length: > 0 } values)
            key = string.Join(" ", values.Select(v => v.ToString(CultureInfo.InvariantCulture)));
        else if (Directory.TryGetInt32(tagType, out int value))
            key = value.ToString(CultureInfo.InvariantCulture);
        else
            return null;

        return table.TryGetValue(key, out string? description) ? description : $"Unknown ({key})";
    }

    private string? GetValueDescription(int tagType, Func<int, string?> map)
    {
        if (!Directory.TryGetInt32(tagType, out int value))
            return null;

        return map(value) ?? $"Unknown ({value})";
    }

    private string? GetFirstValueDescription(int tagType, Func<int, string?> map)
    {
        // Some models store a pair of values; the first is the documented setting
        if (Directory.GetInt32Array(tagType) is { Length: > 0 } values)
            return map(values[0]) ?? $"Unknown ({values[0]})";

        return GetValueDescription(tagType, map);
    }

    private string? GetScaledDescription(int tagType, double divisor)
    {
        return Directory.TryGetInt32(tagType, out int value)
            ? (value / divisor).ToString(CultureInfo.InvariantCulture)
            : null;
    }

    private static string FormatSigned(double value)
    {
        return value == 0 ? "0" : value.ToString("+0.0;-0.0", CultureInfo.InvariantCulture);
    }
}
