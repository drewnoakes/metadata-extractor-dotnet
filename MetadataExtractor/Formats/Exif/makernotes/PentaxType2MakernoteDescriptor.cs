// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MetadataExtractor.Formats.Exif.Makernotes;

public sealed class PentaxType2MakernoteDescriptor(PentaxType2MakernoteDirectory directory)
    : TagDescriptor<PentaxType2MakernoteDirectory>(directory)
{
    public override string? GetDescription(int tagType)
    {
        switch (tagType)
        {
            case PentaxType2MakernoteDirectory.TagDate when Directory.GetObject(tagType) is byte[] { Length: 4 } date:
                // The year is big-endian even in little-endian maker notes.
                var year = (date[0] << 8) | date[1];
                if (DateUtil.IsValidDate(year, date[2], date[3]))
                    return $"{year:D4}-{date[2]:D2}-{date[3]:D2}";
                break;

            case PentaxType2MakernoteDirectory.TagTime when Directory.GetObject(tagType) is byte[] { Length: 3 } time:
                if (DateUtil.IsValidTime(time[0], time[1], time[2]))
                    return $"{time[0]:D2}:{time[1]:D2}:{time[2]:D2}";
                break;
        }

        return base.GetDescription(tagType);
    }
}
