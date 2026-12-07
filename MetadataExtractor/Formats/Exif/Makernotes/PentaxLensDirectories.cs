// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using System.Globalization;
using static MetadataExtractor.Formats.Exif.Makernotes.PentaxBinary;

namespace MetadataExtractor.Formats.Exif.Makernotes;

/// <summary>
/// Lens information (tag 0x0207) of a Pentax maker note. The lens type is stored as a series and a model number; the
/// descriptor looks up the name of the lens.
/// </summary>
/// <remarks>https://exiftool.org/TagNames/Pentax.html#LensInfo</remarks>
public sealed class PentaxLensInfoDirectory : Directory
{
    /// <summary>The lens series and model number, as two values.</summary>
    public const int TagLensType = 0;

    private static readonly Dictionary<int, string> _tagNameMap = new()
    {
        { TagLensType, "Lens Type" },
    };

    public PentaxLensInfoDirectory() : base(_tagNameMap)
    {
        SetDescriptor(new PentaxLensInfoDescriptor(this));
    }

    public override string Name => "Pentax Lens Info";

    /// <summary>Reads the lens information, and the lens data in it, depending on the model and the size of the block.</summary>
    internal static (PentaxLensInfoDirectory, PentaxLensDataDirectory?) FromReader(IndexedReader reader, int offset, int byteCount, string? model)
    {
        var info = new PentaxLensInfoDirectory();

        int Byte(int index) => reader.GetByte(offset + index);

        int lensTypeIndex;
        int lensTypeSize;
        int lensDataIndex;
        var lensDataLength = 17;
        var newLensData = false;

        // The *ist series and some of the K100D and K110D use the old layout
        var isOldLayout = ModelMatches(model, @"(\*ist|GX-1[LS])")
            || (ModelMatches(model, "(K100D|K110D)") && byteCount > 21 && (Byte(20) == 0xff || (Byte(20) == 0 && Byte(21) == 0)));

        if (isOldLayout)
        {
            (lensTypeIndex, lensTypeSize, lensDataIndex) = (0, 2, 3);
        }
        else
        {
            switch (byteCount)
            {
                case 168:
                    // The Ricoh GR III
                    return (info, null);
                case 90:
                    (lensTypeIndex, lensTypeSize, lensDataIndex) = (1, 4, 13);
                    break;
                case 91:
                    (lensTypeIndex, lensTypeSize, lensDataIndex) = (1, 4, 12);
                    lensDataLength = 18;
                    newLensData = true;
                    break;
                case 80 or 128:
                    (lensTypeIndex, lensTypeSize, lensDataIndex) = (1, 5, 15);
                    break;
                default:
                    (lensTypeIndex, lensTypeSize, lensDataIndex) = (0, 4, 4);
                    break;
            }
        }

        if (lensTypeIndex + lensTypeSize <= byteCount)
        {
            info.Set(TagLensType, lensTypeSize switch
            {
                2 => new[] { Byte(0), Byte(1) },
                4 => new[] { Byte(lensTypeIndex) & 0x0f, Byte(lensTypeIndex + 2) * 256 + Byte(lensTypeIndex + 3) },
                _ => new[] { Byte(lensTypeIndex) & 0x0f, Byte(lensTypeIndex + 3) * 256 + Byte(lensTypeIndex + 4) },
            });
        }

        PentaxLensDataDirectory? data = null;
        if (lensDataIndex + lensDataLength <= byteCount)
            data = PentaxLensDataDirectory.FromReader(reader, offset + lensDataIndex, lensDataLength, model, newLensData);

        return (info, data);
    }
}

public sealed class PentaxLensInfoDescriptor(PentaxLensInfoDirectory directory)
    : TagDescriptor<PentaxLensInfoDirectory>(directory)
{
    public override string? GetDescription(int tagType)
    {
        return tagType switch
        {
            PentaxLensInfoDirectory.TagLensType => GetLensTypeDescription(),
            _ => base.GetDescription(tagType),
        };
    }

    public string? GetLensTypeDescription() => PentaxLensRecDescriptor.DescribeLensType(Directory.GetInt32Array(PentaxLensInfoDirectory.TagLensType));
}

/// <summary>Lens record (tag 0x003F) of a Pentax maker note, with the type of the lens and the status of the extender.</summary>
/// <remarks>https://exiftool.org/TagNames/Pentax.html#LensRec</remarks>
public sealed class PentaxLensRecDirectory : Directory
{
    /// <summary>The lens series and model number, as two values.</summary>
    public const int TagLensType = 0;
    public const int TagExtenderStatus = 1;

    private static readonly Dictionary<int, string> _tagNameMap = new()
    {
        { TagLensType, "Lens Type" },
        { TagExtenderStatus, "Extender Status" },
    };

    public PentaxLensRecDirectory() : base(_tagNameMap)
    {
        SetDescriptor(new PentaxLensRecDescriptor(this));
    }

    public override string Name => "Pentax Lens Record";

    internal static PentaxLensRecDirectory FromReader(IndexedReader reader, int offset, int byteCount)
    {
        var directory = new PentaxLensRecDirectory();

        if (byteCount >= 2)
            directory.Set(TagLensType, new[] { (int)reader.GetByte(offset), reader.GetByte(offset + 1) });

        if (byteCount >= 4)
            directory.Set(TagExtenderStatus, (int)reader.GetByte(offset + 3));

        return directory;
    }
}

public sealed class PentaxLensRecDescriptor(PentaxLensRecDirectory directory)
    : TagDescriptor<PentaxLensRecDirectory>(directory)
{
    public override string? GetDescription(int tagType)
    {
        return tagType switch
        {
            PentaxLensRecDirectory.TagLensType => GetLensTypeDescription(),
            PentaxLensRecDirectory.TagExtenderStatus => GetIndexedDescription(tagType, "Not attached", "Attached"),
            _ => base.GetDescription(tagType),
        };
    }

    public string? GetLensTypeDescription() => DescribeLensType(Directory.GetInt32Array(PentaxLensRecDirectory.TagLensType));

    internal static string? DescribeLensType(int[]? values)
    {
        if (values is not { Length: 2 })
            return null;

        return PentaxLensTypes.Describe(values[0], values[1])
            ?? FormattableString.Invariant($"Unknown ({values[0]} {values[1]})");
    }
}

/// <summary>Lens data (part of the lens information, tag 0x0207) of a Pentax maker note, including the lens codes.</summary>
/// <remarks>https://exiftool.org/TagNames/Pentax.html#LensData</remarks>
public sealed class PentaxLensDataDirectory : Directory
{
    public const int TagAutoAperture = 0;
    public const int TagMinAperture = 1;
    public const int TagLensFStops = 2;
    public const int TagMinFocusDistance = 3;
    public const int TagFocusRangeIndex = 4;
    public const int TagLensFocalLength = 5;
    public const int TagNominalMaxAperture = 6;
    public const int TagNominalMinAperture = 7;
    public const int TagMaxAperture = 8;

    private static readonly Dictionary<int, string> _tagNameMap = new()
    {
        { TagAutoAperture, "Auto Aperture" },
        { TagMinAperture, "Min Aperture" },
        { TagLensFStops, "Lens F Stops" },
        { TagMinFocusDistance, "Min Focus Distance" },
        { TagFocusRangeIndex, "Focus Range Index" },
        { TagLensFocalLength, "Lens Focal Length" },
        { TagNominalMaxAperture, "Nominal Max Aperture" },
        { TagNominalMinAperture, "Nominal Min Aperture" },
        { TagMaxAperture, "Max Aperture" },
    };

    public PentaxLensDataDirectory() : base(_tagNameMap)
    {
        SetDescriptor(new PentaxLensDataDescriptor(this));
    }

    public override string Name => "Pentax Lens Data";

    internal static PentaxLensDataDirectory FromReader(IndexedReader reader, int offset, int byteCount, string? model, bool newLensData)
    {
        var directory = new PentaxLensDataDirectory();

        int Byte(int index) => reader.GetByte(offset + index);

        // The first byte comes from the electrical contacts of the lens. It is not valid for the K-r, K-5 and K-5 II.
        if (!newLensData)
        {
            directory.Set(TagAutoAperture, Masked(Byte(0), 0x01));
            directory.Set(TagMinAperture, Masked(Byte(0), 0x06));
            directory.Set(TagLensFStops, Masked(Byte(0), 0x70));
        }

        directory.Set(TagMinFocusDistance, Masked(Byte(3), 0xf8));
        directory.Set(TagFocusRangeIndex, Masked(Byte(3), 0x07));

        // The focal length is not valid for the 645Z
        if (!ModelMatches(model, "645Z"))
            directory.Set(TagLensFocalLength, Byte(9));

        directory.Set(TagNominalMaxAperture, Masked(Byte(10), 0xf0));
        directory.Set(TagNominalMinAperture, Masked(Byte(10), 0x0f));

        // The bytes from the 13th on are moved by one for the K-r, K-5 and K-5 II
        var shiftedIndex = 14 + (newLensData ? 1 : 0);
        if (shiftedIndex < byteCount && model != "K-5")
        {
            // A value of 1 means that it is not available
            var maxAperture = Masked(Byte(shiftedIndex), 0x7f);
            if (maxAperture > 1)
                directory.Set(TagMaxAperture, maxAperture);
        }

        return directory;
    }
}

public sealed class PentaxLensDataDescriptor(PentaxLensDataDirectory directory)
    : TagDescriptor<PentaxLensDataDirectory>(directory)
{
    private static readonly Dictionary<int, string> _minFocusDistance = new()
    {
        { 0, "0.13-0.19 m" },
        { 1, "0.20-0.24 m" },
        { 2, "0.25-0.28 m" },
        { 3, "0.28-0.30 m" },
        { 4, "0.35-0.38 m" },
        { 5, "0.40-0.45 m" },
        { 6, "0.49-0.50 m" },
        { 7, "0.6 m" },
        { 8, "0.7 m" },
        { 9, "0.8-0.9 m" },
        { 10, "1.0 m" },
        { 11, "1.1-1.2 m" },
        { 12, "1.4-1.5 m" },
        { 13, "1.5 m" },
        { 14, "2.0 m" },
        { 15, "2.0-2.1 m" },
        { 16, "2.1 m" },
        { 17, "2.2-2.9 m" },
        { 18, "3.0 m" },
        { 19, "4-5 m" },
        { 20, "5.6 m" },
    };

    private static readonly Dictionary<int, string> _focusRangeIndex = new()
    {
        { 7, "0 (very close)" },
        { 6, "1 (close)" },
        { 4, "2" },
        { 5, "3" },
        { 1, "4" },
        { 0, "5" },
        { 2, "6 (far)" },
        { 3, "7 (very far)" },
    };

    private static readonly Dictionary<int, string> _minAperture = new()
    {
        { 0, "22" },
        { 1, "32" },
        { 2, "45" },
        { 3, "16" },
    };

    public override string? GetDescription(int tagType)
    {
        return tagType switch
        {
            PentaxLensDataDirectory.TagAutoAperture => GetIndexedDescription(tagType, "On", "Off"),
            PentaxLensDataDirectory.TagMinAperture => Lookup(Directory, tagType, _minAperture),
            PentaxLensDataDirectory.TagLensFStops => GetLensFStopsDescription(),
            PentaxLensDataDirectory.TagMinFocusDistance => Lookup(Directory, tagType, _minFocusDistance),
            PentaxLensDataDirectory.TagFocusRangeIndex => Lookup(Directory, tagType, _focusRangeIndex),
            PentaxLensDataDirectory.TagLensFocalLength => GetLensFocalLengthDescription(),
            PentaxLensDataDirectory.TagNominalMaxAperture => GetNominalMaxApertureDescription(),
            PentaxLensDataDirectory.TagNominalMinAperture => GetNominalMinApertureDescription(),
            PentaxLensDataDirectory.TagMaxAperture => GetMaxApertureDescription(),
            _ => base.GetDescription(tagType),
        };
    }

    public string? GetLensFStopsDescription()
    {
        return Directory.TryGetInt32(PentaxLensDataDirectory.TagLensFStops, out var value)
            ? FormatNumber(5 + (value ^ 0x07) / 2.0)
            : null;
    }

    public string? GetLensFocalLengthDescription()
    {
        // The two lowest bits are an exponent, the others a mantissa
        return Directory.TryGetInt32(PentaxLensDataDirectory.TagLensFocalLength, out var value)
            ? (10.0 * (value >> 2) * Math.Pow(4, (value & 0x03) - 2)).ToString("0.0", CultureInfo.InvariantCulture) + " mm"
            : null;
    }

    public string? GetNominalMaxApertureDescription()
    {
        return Directory.TryGetInt32(PentaxLensDataDirectory.TagNominalMaxAperture, out var value)
            ? Math.Pow(2, value / 4.0).ToString("0.0", CultureInfo.InvariantCulture)
            : null;
    }

    public string? GetNominalMinApertureDescription()
    {
        return Directory.TryGetInt32(PentaxLensDataDirectory.TagNominalMinAperture, out var value)
            ? Math.Pow(2, (value + 10) / 4.0).ToString("0", CultureInfo.InvariantCulture)
            : null;
    }

    public string? GetMaxApertureDescription()
    {
        return Directory.TryGetInt32(PentaxLensDataDirectory.TagMaxAperture, out var value)
            ? Math.Pow(2, (value - 1) / 32.0).ToString("0.0", CultureInfo.InvariantCulture)
            : null;
    }
}
