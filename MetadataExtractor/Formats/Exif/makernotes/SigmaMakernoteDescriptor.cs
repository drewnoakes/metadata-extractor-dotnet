// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MetadataExtractor.Formats.Exif.Makernotes;

/// <summary>
/// Provides human-readable string representations of tag values stored in a <see cref="SigmaMakernoteDirectory"/>.
/// </summary>
/// <author>Drew Noakes https://drewnoakes.com</author>
public class SigmaMakernoteDescriptor(SigmaMakernoteDirectory directory)
    : TagDescriptor<SigmaMakernoteDirectory>(directory)
{
    private static readonly Dictionary<int, string> _colorMode = new()
    {
        { 0, "n/a" },
        { 1, "Sepia" },
        { 2, "B&W" },
        { 3, "Standard" },
        { 4, "Vivid" },
        { 5, "Neutral" },
        { 6, "Portrait" },
        { 7, "Landscape" },
        { 8, "FOV Classic Blue" },
    };

    public override string? GetDescription(int tagType)
    {
        return tagType switch
        {
            SigmaMakernoteDirectory.TagColorMode => LookupInt(SigmaMakernoteDirectory.TagColorMode, _colorMode),
            SigmaMakernoteDirectory.TagExposureMode => GetExposureModeDescription(),
            SigmaMakernoteDirectory.TagMeteringMode => GetMeteringModeDescription(),
            _ => base.GetDescription(tagType),
        };
    }

    private string? GetMeteringModeDescription()
    {
        var value = Directory.GetString(SigmaMakernoteDirectory.TagMeteringMode);
        if (string.IsNullOrEmpty(value))
            return null;

        return value![0] switch
        {
            '8' => "Multi Segment",
            'A' => "Average",
            'C' => "Center Weighted Average",
            _ => value,
        };
    }

    private string? GetExposureModeDescription()
    {
        var value = Directory.GetString(SigmaMakernoteDirectory.TagExposureMode);
        if (string.IsNullOrEmpty(value))
            return null;

        return value![0] switch
        {
            'A' => "Aperture Priority AE",
            'M' => "Manual",
            'P' => "Program AE",
            'S' => "Shutter Speed Priority AE",
            _ => value,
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
