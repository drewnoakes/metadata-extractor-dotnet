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
            CrwDirectory.TagModelId => Directory.TryGetUInt32(tagType, out var id) ? CanonModelIds.GetName(id) ?? "Unknown (0x" + id.ToString("X8", CultureInfo.InvariantCulture) + ")" : base.GetDescription(tagType),
            CrwDirectory.TagColorSpace => Directory.TryGetInt32(tagType, out var space) && space == 0xFFFF ? "Uncalibrated" : GetIndexedDescription(tagType, 1, "sRGB", "Adobe RGB"),
            CrwDirectory.TagRawJpgQuality => GetIndexedDescription(tagType, 1, "Economy", "Normal", "Fine", null, "Superfine"),
            CrwDirectory.TagRawJpgSize => GetIndexedDescription(tagType, "Large", "Medium", "Small"),
            _ => base.GetDescription(tagType),
        };
    }
}
