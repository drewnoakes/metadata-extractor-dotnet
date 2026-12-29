// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using System.Globalization;
using MetadataExtractor.Formats.Exif.Makernotes;

namespace MetadataExtractor.Formats.Crw;

/// <summary>Provides human-readable descriptions of the tags of <see cref="CrwDirectory"/>.</summary>
public sealed class CrwDescriptor(CrwDirectory directory) : TagDescriptor<CrwDirectory>(directory)
{
    public override string? GetDescription(int tagType)
    {
        return tagType switch
        {
            CrwDirectory.TagModelId => GetModelIdDescription(),
            CrwDirectory.TagColorSpace => GetColorSpaceDescription(),
            CrwDirectory.TagRawJpgQuality => GetRawJpgQualityDescription(),
            CrwDirectory.TagRawJpgSize => GetRawJpgSizeDescription(),
            CrwDirectory.TagFocalType => GetFocalTypeDescription(),
            CrwDirectory.TagFocalLength => GetFocalLengthDescription(),
            CrwDirectory.TagFocalPlaneXSize => GetFocalPlaneXSizeDescription(),
            CrwDirectory.TagFocalPlaneYSize => GetFocalPlaneYSizeDescription(),
            _ => base.GetDescription(tagType),
        };
    }

    public string? GetModelIdDescription()
    {
        return Directory.TryGetUInt32(CrwDirectory.TagModelId, out var id)
            ? CanonModelIds.GetName(id) ?? "Unknown (0x" + id.ToString("X8", CultureInfo.InvariantCulture) + ")"
            : base.GetDescription(CrwDirectory.TagModelId);
    }

    public string? GetColorSpaceDescription()
    {
        return Directory.TryGetInt32(CrwDirectory.TagColorSpace, out var space) && space == 0xFFFF
            ? "Uncalibrated"
            : GetIndexedDescription(CrwDirectory.TagColorSpace, 1, "sRGB", "Adobe RGB");
    }

    public string? GetRawJpgQualityDescription()
    {
        return GetIndexedDescription(CrwDirectory.TagRawJpgQuality, 1, "Economy", "Normal", "Fine", null, "Superfine");
    }

    public string? GetRawJpgSizeDescription()
    {
        return GetIndexedDescription(CrwDirectory.TagRawJpgSize, "Large", "Medium", "Small");
    }

    public string? GetFocalTypeDescription()
    {
        return GetIndexedDescription(CrwDirectory.TagFocalType, 1, "Fixed", "Zoom");
    }

    public string? GetFocalLengthDescription()
    {
        return Directory.TryGetDouble(CrwDirectory.TagFocalLength, out var length)
            ? length.ToString("0.##", CultureInfo.InvariantCulture) + " mm"
            : base.GetDescription(CrwDirectory.TagFocalLength);
    }

    public string? GetFocalPlaneXSizeDescription() => GetFocalPlaneSizeDescription(CrwDirectory.TagFocalPlaneXSize);

    public string? GetFocalPlaneYSizeDescription() => GetFocalPlaneSizeDescription(CrwDirectory.TagFocalPlaneYSize);

    private string? GetFocalPlaneSizeDescription(int tagType)
    {
        return Directory.TryGetDouble(tagType, out var size)
            ? size.ToString("0.00", CultureInfo.InvariantCulture) + " mm"
            : base.GetDescription(tagType);
    }
}
