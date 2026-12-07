// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using System.Globalization;

namespace MetadataExtractor.Formats.Exif.Makernotes;

/// <summary>
/// The camera information block (tag 0x0215) of a Pentax maker note. Tag IDs are the index of the
/// 32-bit value in the block.
/// </summary>
/// <remarks>
/// https://exiftool.org/TagNames/Pentax.html#CameraInfo
/// </remarks>
public sealed class PentaxCameraInfoDirectory : Directory
{
    public const int TagPentaxModelId = 0;
    public const int TagManufactureDate = 1;
    public const int TagProductionCode = 2;
    public const int TagInternalSerialNumber = 4;

    private const int ValueCount = 5;

    private static readonly Dictionary<int, string> _tagNameMap = new()
    {
        { TagPentaxModelId, "Pentax Model ID" },
        { TagManufactureDate, "Manufacture Date" },
        { TagProductionCode, "Production Code" },
        { TagInternalSerialNumber, "Internal Serial Number" },
    };

    public PentaxCameraInfoDirectory() : base(_tagNameMap)
    {
        SetDescriptor(new PentaxCameraInfoDescriptor(this));
    }

    public override string Name => "Pentax Camera Info";

    internal static PentaxCameraInfoDirectory FromReader(IndexedReader reader, int offset, int byteCount)
    {
        var directory = new PentaxCameraInfoDirectory();

        if (byteCount < ValueCount * 4)
        {
            directory.AddError("Pentax camera info is too short.");
            return directory;
        }

        directory.Set(TagPentaxModelId, reader.GetUInt32(offset));
        directory.Set(TagManufactureDate, reader.GetUInt32(offset + 4));
        directory.Set(TagProductionCode, new[] { reader.GetUInt32(offset + 8), reader.GetUInt32(offset + 12) });
        directory.Set(TagInternalSerialNumber, reader.GetUInt32(offset + 16));

        return directory;
    }
}

public sealed class PentaxCameraInfoDescriptor(PentaxCameraInfoDirectory directory)
    : TagDescriptor<PentaxCameraInfoDirectory>(directory)
{
    public override string? GetDescription(int tagType)
    {
        return tagType switch
        {
            PentaxCameraInfoDirectory.TagManufactureDate => GetManufactureDateDescription(),
            PentaxCameraInfoDirectory.TagProductionCode => GetProductionCodeDescription(),
            _ => base.GetDescription(tagType),
        };
    }

    public string? GetManufactureDateDescription()
    {
        if (!Directory.TryGetInt64(PentaxCameraInfoDirectory.TagManufactureDate, out long value))
            return null;

        var text = value.ToString(CultureInfo.InvariantCulture);

        // The Optio A10 and A20 leave "200" off the year
        if (text.Length == 5)
            text = "200" + text;

        return text.Length == 8
            ? $"{text.Substring(0, 4)}:{text.Substring(4, 2)}:{text.Substring(6, 2)}"
            : $"Unknown ({text})";
    }

    public string? GetProductionCodeDescription()
    {
        if (Directory.GetObject(PentaxCameraInfoDirectory.TagProductionCode) is not uint[] { Length: 2 } values)
            return null;

        var code = string.Join(".", values.Select(v => v.ToString(CultureInfo.InvariantCulture)));
        return values[0] == 8 ? code + " (camera has been serviced)" : code;
    }
}
