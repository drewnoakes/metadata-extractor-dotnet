// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MetadataExtractor.Formats.Exif.Makernotes;

/// <summary>Provides human-readable string representations of tag values stored in a <see cref="MinoltaMakernoteDirectory"/>.</summary>
public sealed class MinoltaMakernoteDescriptor(MinoltaMakernoteDirectory directory)
    : TagDescriptor<MinoltaMakernoteDirectory>(directory)
{
    private static readonly Dictionary<int, string> _quality = new()
    {
        { 0, "Raw" },
        { 1, "Super Fine" },
        { 2, "Fine" },
        { 3, "Standard" },
        { 4, "Economy" },
        { 5, "Extra fine" },
    };

    private static readonly Dictionary<int, string> _imageStabilization = new()
    {
        { 1, "Off" },
        { 5, "On" },
    };

    private static readonly Dictionary<int, string> _rawAndJpgRecording = new()
    {
        { 0, "Off" },
        { 1, "On" },
    };

    private static readonly Dictionary<int, string> _zoneMatching = new()
    {
        { 0, "ISO Setting Used" },
        { 1, "High Key" },
        { 2, "Low Key" },
    };

    private static readonly Dictionary<int, string> _whiteBalance = new()
    {
        { 0, "Auto" },
        { 1, "Color Temperature/Color Filter" },
        { 16, "Daylight" },
        { 32, "Cloudy" },
        { 48, "Shade" },
        { 64, "Tungsten" },
        { 80, "Flash" },
        { 96, "Fluorescent" },
        { 112, "Custom" },
    };

    public override string? GetDescription(int tagType)
    {
        return tagType switch
        {
            MinoltaMakernoteDirectory.TagQuality => LookupInt(MinoltaMakernoteDirectory.TagQuality, _quality),
            MinoltaMakernoteDirectory.TagImageStabilization => LookupInt(MinoltaMakernoteDirectory.TagImageStabilization, _imageStabilization),
            MinoltaMakernoteDirectory.TagRawAndJpgRecording => LookupInt(MinoltaMakernoteDirectory.TagRawAndJpgRecording, _rawAndJpgRecording),
            MinoltaMakernoteDirectory.TagZoneMatching => LookupInt(MinoltaMakernoteDirectory.TagZoneMatching, _zoneMatching),
            MinoltaMakernoteDirectory.TagWhiteBalance => LookupInt(MinoltaMakernoteDirectory.TagWhiteBalance, _whiteBalance, true),
            _ => base.GetDescription(tagType),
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
