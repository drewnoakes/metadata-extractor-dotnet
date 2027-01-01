// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using static MetadataExtractor.Formats.Avi.AviDirectory;

namespace MetadataExtractor.Formats.Avi;

/// <author>Payton Garland</author>
public class AviDescriptor(AviDirectory directory)
    : TagDescriptor<AviDirectory>(directory)
{
    public override string? GetDescription(int tagType)
    {
        return tagType switch
        {
            TagDuration => GetDurationDescription(),
            TagWidth or TagHeight => Directory.GetString(tagType) + " pixels",
            _ => base.GetDescription(tagType)
        };
    }

    private string? GetDurationDescription()
    {
        if (Directory.GetObject(TagDuration) is not TimeSpan duration)
            return null;

        long totalSeconds = (long)Math.Round(duration.Ticks / (decimal)TimeSpan.TicksPerSecond);
        return $"{totalSeconds / 3600:D2}:{totalSeconds / 60 % 60:D2}:{totalSeconds % 60:D2}";
    }
}
