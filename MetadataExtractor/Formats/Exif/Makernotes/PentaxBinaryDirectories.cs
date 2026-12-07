// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using System.Globalization;

namespace MetadataExtractor.Formats.Exif.Makernotes;

// Small binary blocks of the Pentax maker note. Tag IDs are byte offsets into the block.
// https://exiftool.org/TagNames/Pentax.html

/// <summary>World time information (tag 0x006B) of a Pentax maker note.</summary>
public sealed class PentaxTimeInfoDirectory : Directory
{
    public const int TagWorldTimeLocation = 0;
    public const int TagHometownDst = 1;
    public const int TagDestinationDst = 2;
    public const int TagHometownCity = 3;
    public const int TagDestinationCity = 4;

    private static readonly Dictionary<int, string> _tagNameMap = new()
    {
        { TagWorldTimeLocation, "World Time Location" },
        { TagHometownDst, "Hometown DST" },
        { TagDestinationDst, "Destination DST" },
        { TagHometownCity, "Hometown City" },
        { TagDestinationCity, "Destination City" },
    };

    public PentaxTimeInfoDirectory() : base(_tagNameMap)
    {
        SetDescriptor(new PentaxTimeInfoDescriptor(this));
    }

    public override string Name => "Pentax Time Info";

    internal static PentaxTimeInfoDirectory FromReader(IndexedReader reader, int offset, int byteCount)
    {
        var directory = new PentaxTimeInfoDirectory();

        if (byteCount < 4)
        {
            directory.AddError("Pentax time info is too short.");
            return directory;
        }

        // The first byte is a bit field
        var flags = reader.GetByte(offset);
        directory.Set(TagWorldTimeLocation, flags & 0x01);
        directory.Set(TagHometownDst, (flags >> 1) & 0x01);
        directory.Set(TagDestinationDst, (flags >> 2) & 0x01);
        directory.Set(TagHometownCity, (int)reader.GetByte(offset + 2));
        directory.Set(TagDestinationCity, (int)reader.GetByte(offset + 3));

        return directory;
    }
}

public sealed class PentaxTimeInfoDescriptor(PentaxTimeInfoDirectory directory)
    : TagDescriptor<PentaxTimeInfoDirectory>(directory)
{
    public override string? GetDescription(int tagType)
    {
        return tagType switch
        {
            PentaxTimeInfoDirectory.TagWorldTimeLocation => GetIndexedDescription(tagType, "Hometown", "Destination"),
            PentaxTimeInfoDirectory.TagHometownDst or PentaxTimeInfoDirectory.TagDestinationDst => GetIndexedDescription(tagType, "No", "Yes"),
            PentaxTimeInfoDirectory.TagHometownCity or PentaxTimeInfoDirectory.TagDestinationCity => GetCityDescription(tagType),
            _ => base.GetDescription(tagType),
        };
    }

    public string? GetCityDescription(int tagType)
    {
        if (!Directory.TryGetInt32(tagType, out int value))
            return null;

        var key = value.ToString(CultureInfo.InvariantCulture);
        return PentaxType2MakernoteDescriptor._HometownCityTable.TryGetValue(key, out var city) ? city : $"Unknown ({key})";
    }
}

/// <summary>Auto white balance information (tag 0x0068) of a Pentax maker note.</summary>
public sealed class PentaxAwbInfoDirectory : Directory
{
    public const int TagWhiteBalanceAutoAdjustment = 0;
    public const int TagTungstenAwb = 1;

    private static readonly Dictionary<int, string> _tagNameMap = new()
    {
        { TagWhiteBalanceAutoAdjustment, "White Balance Auto Adjustment" },
        { TagTungstenAwb, "Tungsten AWB" },
    };

    public PentaxAwbInfoDirectory() : base(_tagNameMap)
    {
        SetDescriptor(new PentaxAwbInfoDescriptor(this));
    }

    public override string Name => "Pentax AWB Info";

    internal static PentaxAwbInfoDirectory FromReader(IndexedReader reader, int offset, int byteCount)
    {
        var directory = new PentaxAwbInfoDirectory();

        if (byteCount < 1)
        {
            directory.AddError("Pentax AWB info is empty.");
            return directory;
        }

        directory.Set(TagWhiteBalanceAutoAdjustment, (int)reader.GetByte(offset));

        // Only exists for the K-5
        if (byteCount > 1)
            directory.Set(TagTungstenAwb, (int)reader.GetByte(offset + 1));

        return directory;
    }
}

public sealed class PentaxAwbInfoDescriptor(PentaxAwbInfoDirectory directory)
    : TagDescriptor<PentaxAwbInfoDirectory>(directory)
{
    public override string? GetDescription(int tagType)
    {
        return tagType switch
        {
            PentaxAwbInfoDirectory.TagWhiteBalanceAutoAdjustment => GetIndexedDescription(tagType, "Off", "On"),
            PentaxAwbInfoDirectory.TagTungstenAwb => GetIndexedDescription(tagType, "Subtle Correction", "Strong Correction"),
            _ => base.GetDescription(tagType),
        };
    }
}

/// <summary>Lens correction settings (tag 0x007D) of a Pentax maker note.</summary>
public sealed class PentaxLensCorrDirectory : Directory
{
    public const int TagDistortionCorrection = 0;
    public const int TagChromaticAberrationCorrection = 1;
    public const int TagPeripheralIlluminationCorr = 2;
    public const int TagDiffractionCorrection = 3;

    private static readonly Dictionary<int, string> _tagNameMap = new()
    {
        { TagDistortionCorrection, "Distortion Correction" },
        { TagChromaticAberrationCorrection, "Chromatic Aberration Correction" },
        { TagPeripheralIlluminationCorr, "Peripheral Illumination Correction" },
        { TagDiffractionCorrection, "Diffraction Correction" },
    };

    public PentaxLensCorrDirectory() : base(_tagNameMap)
    {
        SetDescriptor(new PentaxLensCorrDescriptor(this));
    }

    public override string Name => "Pentax Lens Correction";

    internal static PentaxLensCorrDirectory FromReader(IndexedReader reader, int offset, int byteCount)
    {
        var directory = new PentaxLensCorrDirectory();

        // Older cameras write fewer values
        for (var i = 0; i < Math.Min(byteCount, 4); i++)
            directory.Set(i, (int)reader.GetByte(offset + i));

        return directory;
    }
}

public sealed class PentaxLensCorrDescriptor(PentaxLensCorrDirectory directory)
    : TagDescriptor<PentaxLensCorrDirectory>(directory)
{
    public override string? GetDescription(int tagType)
    {
        return tagType switch
        {
            PentaxLensCorrDirectory.TagDiffractionCorrection => GetDiffractionCorrectionDescription(),
            PentaxLensCorrDirectory.TagDistortionCorrection
                or PentaxLensCorrDirectory.TagChromaticAberrationCorrection
                or PentaxLensCorrDirectory.TagPeripheralIlluminationCorr => GetIndexedDescription(tagType, "Off", "On"),
            _ => base.GetDescription(tagType),
        };
    }

    public string? GetDiffractionCorrectionDescription()
    {
        if (!Directory.TryGetInt32(PentaxLensCorrDirectory.TagDiffractionCorrection, out int value))
            return null;

        return value switch
        {
            0 => "Off",
            16 => "On",
            _ => $"Unknown ({value})",
        };
    }
}

/// <summary>Face detection information (tag 0x0060) of a Pentax maker note.</summary>
public sealed class PentaxFaceInfoDirectory : Directory
{
    public const int TagFacesDetected = 0;
    public const int TagFacePosition = 2;

    private static readonly Dictionary<int, string> _tagNameMap = new()
    {
        { TagFacesDetected, "Faces Detected" },
        { TagFacePosition, "Face Position" },
    };

    public PentaxFaceInfoDirectory() : base(_tagNameMap)
    {
    }

    public override string Name => "Pentax Face Info";

    internal static PentaxFaceInfoDirectory FromReader(IndexedReader reader, int offset, int byteCount)
    {
        var directory = new PentaxFaceInfoDirectory();

        if (byteCount < 1)
        {
            directory.AddError("Pentax face info is empty.");
            return directory;
        }

        directory.Set(TagFacesDetected, (int)reader.GetByte(offset));

        // X and Y of the centre of the main face, in percent of the frame size
        if (byteCount >= 4)
            directory.Set(TagFacePosition, new[] { (int)reader.GetByte(offset + 2), (int)reader.GetByte(offset + 3) });

        return directory;
    }
}
