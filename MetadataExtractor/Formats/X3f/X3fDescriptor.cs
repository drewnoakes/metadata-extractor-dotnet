// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using System.Globalization;
using static MetadataExtractor.Formats.X3f.X3fDirectory;

namespace MetadataExtractor.Formats.X3f;

/// <summary>Provides human-readable descriptions of the tags of an <see cref="X3fDirectory"/>, formatted like ExifTool.</summary>
public sealed class X3fDescriptor(X3fDirectory directory) : TagDescriptor<X3fDirectory>(directory)
{
    public override string? GetDescription(int tagType)
    {
        return tagType switch
        {
            TagMarkBits => GetMarkBitsDescription(),
            TagExposureAdjust => GetExposureAdjustDescription(),
            TagContrast => GetContrastDescription(),
            TagShadow => GetShadowDescription(),
            TagHighlight => GetHighlightDescription(),
            TagSaturation => GetSaturationDescription(),
            TagSharpness => GetSharpnessDescription(),
            TagRedAdjust => GetRedAdjustDescription(),
            TagGreenAdjust => GetGreenAdjustDescription(),
            TagBlueAdjust => GetBlueAdjustDescription(),
            TagX3FillLight => GetX3FillLightDescription(),
            TagFNumber => GetFNumberDescription(),
            TagFocalLength => GetFocalLengthDescription(),
            TagFocalLengthIn35mmFormat => GetFocalLengthIn35mmFormatDescription(),
            TagSensorTemperature => GetSensorTemperatureDescription(),
            TagExposureCompensation => GetExposureCompensationDescription(),
            TagNetExposureCompensation => GetNetExposureCompensationDescription(),
            TagIntegrationTime => GetIntegrationTimeDescription(),
            TagExposureTime => GetExposureTimeDescription(),
            TagFlashMode => GetFlashModeDescription(),
            TagLensType => GetLensTypeDescription(),
            TagMeteringMode => GetMeteringModeDescription(),
            TagDriveMode => GetDriveModeDescription(),
            TagFocus => GetFocusDescription(),
            TagExposureProgram => GetExposureProgramDescription(),
            TagQuality => GetQualityDescription(),
            TagPreviewImageOffset => GetPreviewImageOffsetDescription(),
            TagPreviewImageLength => GetPreviewImageLengthDescription(),
            TagJpgFromRawOffset => GetJpgFromRawOffsetDescription(),
            TagJpgFromRawLength => GetJpgFromRawLengthDescription(),
            _ => base.GetDescription(tagType)
        };
    }

    public string? GetMarkBitsDescription()
        => Directory.TryGetInt64(TagMarkBits, out var bits) && bits == 0 ? "(none)" : base.GetDescription(TagMarkBits);

    public string? GetExposureAdjustDescription() => Format(TagExposureAdjust, "F1", "");

    public string? GetContrastDescription() => Format(TagContrast, "F1", "");

    public string? GetShadowDescription() => Format(TagShadow, "F1", "");

    public string? GetHighlightDescription() => Format(TagHighlight, "F1", "");

    public string? GetSaturationDescription() => Format(TagSaturation, "F1", "");

    public string? GetSharpnessDescription() => Format(TagSharpness, "F1", "");

    public string? GetRedAdjustDescription() => Format(TagRedAdjust, "F1", "");

    public string? GetGreenAdjustDescription() => Format(TagGreenAdjust, "F1", "");

    public string? GetBlueAdjustDescription() => Format(TagBlueAdjust, "F1", "");

    public string? GetX3FillLightDescription() => Format(TagX3FillLight, "F1", "");

    public string? GetFNumberDescription() => Format(TagFNumber, "F1", "");

    public string? GetFocalLengthDescription() => Format(TagFocalLength, "F1", " mm");

    public string? GetFocalLengthIn35mmFormatDescription() => Format(TagFocalLengthIn35mmFormat, "F1", " mm");

    public string? GetSensorTemperatureDescription()
        => Directory.GetString(TagSensorTemperature) is { } temperature ? temperature + " C" : base.GetDescription(TagSensorTemperature);

    public string? GetExposureCompensationDescription() => GetFractionDescription(TagExposureCompensation);

    public string? GetNetExposureCompensationDescription() => GetFractionDescription(TagNetExposureCompensation);

    public string? GetIntegrationTimeDescription() => GetExposureTimeDescription(TagIntegrationTime);

    public string? GetExposureTimeDescription() => GetExposureTimeDescription(TagExposureTime);

    public string? GetFlashModeDescription()
        => Directory.GetString(TagFlashMode) is { Length: > 0 } flash ? char.ToUpperInvariant(flash[0]) + flash.Substring(1).ToLowerInvariant() : null;

    public string? GetLensTypeDescription()
    {
        return Directory.GetObject(TagLensType) switch
        {
            long lens => X3fLensTypes.GetName(lens) ?? "Unknown (0x" + lens.ToString("x", CultureInfo.InvariantCulture) + ")",
            string text => "Unknown (" + text + ")",
            _ => base.GetDescription(TagLensType)
        };
    }

    public string? GetMeteringModeDescription()
        => Lookup(TagMeteringMode, ("8", "8-segment"), ("C", "Center-weighted average"), ("A", "Average"));

    public string? GetDriveModeDescription()
        => Lookup(TagDriveMode, ("SINGLE", "Single Shot"), ("MULTI", "Multi Shot"), ("2S", "2 s Timer"), ("10S", "10 s Timer"), ("UP", "Mirror Up"), ("AB", "Auto Bracket"), ("OFF", "Off"));

    public string? GetFocusDescription()
        => Lookup(TagFocus, ("AF", "Auto-focus Locked"), ("NO LOCK", "Auto-focus Didn't Lock"), ("M", "Manual"));

    public string? GetExposureProgramDescription()
        => Lookup(TagExposureProgram, ("P", "Program"), ("A", "Aperture Priority"), ("S", "Shutter Priority"), ("M", "Manual"));

    public string? GetQualityDescription()
        => Lookup(TagQuality, ("LOW", "Low"), ("MED", "Medium"), ("HI", "High"));

    public string? GetPreviewImageOffsetDescription() => GetBytesDescription(TagPreviewImageOffset);

    public string? GetPreviewImageLengthDescription() => GetBytesDescription(TagPreviewImageLength);

    public string? GetJpgFromRawOffsetDescription() => GetBytesDescription(TagJpgFromRawOffset);

    public string? GetJpgFromRawLengthDescription() => GetBytesDescription(TagJpgFromRawLength);

    private string? GetBytesDescription(int tagType)
        => Directory.GetString(tagType) is { } value ? value + " bytes" : null;

    private string? GetFractionDescription(int tagType)
        => TryGetNumber(tagType, out var value) ? PrintFraction(value) : base.GetDescription(tagType);

    private string? GetExposureTimeDescription(int tagType)
        => TryGetNumber(tagType, out var seconds) ? PrintExposureTime(seconds) : base.GetDescription(tagType);

    // Numbers are stored as doubles by the reader; anything that did not parse is kept as text.
    private bool TryGetNumber(int tagType, out double value)
    {
        if (Directory.GetObject(tagType) is double number)
        {
            value = number;
            return true;
        }

        value = 0;
        return false;
    }

    private string? Format(int tagType, string format, string suffix)
        => TryGetNumber(tagType, out var value)
            ? value.ToString(format, CultureInfo.InvariantCulture) + suffix
            : base.GetDescription(tagType);

    private string? Lookup(int tagType, params (string Value, string Description)[] map)
    {
        var value = Directory.GetString(tagType);
        if (value is null)
            return null;
        foreach (var (key, description) in map)
        {
            if (key == value)
                return description;
        }
        return "Unknown (" + value + ")";
    }

    // Like ExifTool: 1/n for exposures up to a quarter of a second, otherwise seconds with at most one decimal.
    private static string PrintExposureTime(double seconds)
    {
        if (seconds is > 0 and < 0.25001)
            return "1/" + ((int)(0.5 + 1 / seconds)).ToString(CultureInfo.InvariantCulture);

        var text = seconds.ToString("F1", CultureInfo.InvariantCulture);
        return text.EndsWith(".0", StringComparison.Ordinal) ? text.Substring(0, text.Length - 2) : text;
    }

    // Like ExifTool: whole numbers, halves and thirds with a sign, e.g. "+1/3".
    private static string PrintFraction(double value)
    {
        value *= 1.00001; // avoid round-off errors
        if (value == 0)
            return "0";
        if (Math.Truncate(value) / value > 0.999)
            return Math.Truncate(value).ToString("+0;-0", CultureInfo.InvariantCulture);
        if (Math.Truncate(value * 2) / (value * 2) > 0.999)
            return Math.Truncate(value * 2).ToString("+0;-0", CultureInfo.InvariantCulture) + "/2";
        if (Math.Truncate(value * 3) / (value * 3) > 0.999)
            return Math.Truncate(value * 3).ToString("+0;-0", CultureInfo.InvariantCulture) + "/3";
        return value.ToString("+0.###;-0.###", CultureInfo.InvariantCulture);
    }
}
