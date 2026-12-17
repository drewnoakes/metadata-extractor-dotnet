// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using System.Globalization;

namespace MetadataExtractor.Formats.X3f;

/// <summary>Provides human-readable descriptions of the tags of an <see cref="X3fDirectory"/>, formatted like ExifTool.</summary>
public sealed class X3fDescriptor(X3fDirectory directory) : TagDescriptor<X3fDirectory>(directory)
{
    public override string? GetDescription(int tagType)
    {
        switch (tagType)
        {
            case X3fDirectory.TagMarkBits:
                return Directory.TryGetInt64(tagType, out var bits) && bits == 0 ? "(none)" : base.GetDescription(tagType);
            case X3fDirectory.TagExposureAdjust:
            case X3fDirectory.TagContrast:
            case X3fDirectory.TagShadow:
            case X3fDirectory.TagHighlight:
            case X3fDirectory.TagSaturation:
            case X3fDirectory.TagSharpness:
            case X3fDirectory.TagRedAdjust:
            case X3fDirectory.TagGreenAdjust:
            case X3fDirectory.TagBlueAdjust:
            case X3fDirectory.TagX3FillLight:
            case X3fDirectory.TagFNumber:
                return Format(tagType, "F1", "");
            case X3fDirectory.TagFocalLength:
            case X3fDirectory.TagFocalLengthIn35mmFormat:
                return Format(tagType, "F1", " mm");
            case X3fDirectory.TagSensorTemperature:
                return Directory.GetString(tagType) is { } temperature ? temperature + " C" : base.GetDescription(tagType);
            case X3fDirectory.TagExposureCompensation:
            case X3fDirectory.TagNetExposureCompensation:
                return TryGetNumber(tagType, out var compensation) ? PrintFraction(compensation) : base.GetDescription(tagType);
            case X3fDirectory.TagIntegrationTime:
            case X3fDirectory.TagExposureTime:
                return TryGetNumber(tagType, out var seconds) ? PrintExposureTime(seconds) : base.GetDescription(tagType);
            case X3fDirectory.TagFlashMode:
                return Directory.GetString(tagType) is { Length: > 0 } flash ? char.ToUpperInvariant(flash[0]) + flash.Substring(1).ToLowerInvariant() : null;
            case X3fDirectory.TagLensType:
                return Directory.GetObject(tagType) switch
                {
                    long lens => X3fLensTypes.GetName(lens) ?? "Unknown (0x" + lens.ToString("x", CultureInfo.InvariantCulture) + ")",
                    string text => "Unknown (" + text + ")",
                    _ => base.GetDescription(tagType)
                };
            case X3fDirectory.TagMeteringMode:
                return Lookup(tagType, ("8", "8-segment"), ("C", "Center-weighted average"), ("A", "Average"));
            case X3fDirectory.TagDriveMode:
                return Lookup(tagType, ("SINGLE", "Single Shot"), ("MULTI", "Multi Shot"), ("2S", "2 s Timer"), ("10S", "10 s Timer"), ("UP", "Mirror Up"), ("AB", "Auto Bracket"), ("OFF", "Off"));
            case X3fDirectory.TagFocus:
                return Lookup(tagType, ("AF", "Auto-focus Locked"), ("NO LOCK", "Auto-focus Didn't Lock"), ("M", "Manual"));
            case X3fDirectory.TagExposureProgram:
                return Lookup(tagType, ("P", "Program"), ("A", "Aperture Priority"), ("S", "Shutter Priority"), ("M", "Manual"));
            case X3fDirectory.TagQuality:
                return Lookup(tagType, ("LOW", "Low"), ("MED", "Medium"), ("HI", "High"));
            case X3fDirectory.TagPreviewImage:
            case X3fDirectory.TagJpgFromRaw:
                return GetByteLengthDescription(tagType);
            default:
                return base.GetDescription(tagType);
        }
    }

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
