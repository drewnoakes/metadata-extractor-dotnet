// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using System.Globalization;
using static MetadataExtractor.Formats.Exif.Makernotes.PentaxBinary;

namespace MetadataExtractor.Formats.Exif.Makernotes;

/// <summary>
/// Auto-exposure information (tag 0x0206) of a Pentax maker note. Three layouts exist, selected by the size of the block,
/// and they are all read into the same tags. The values are the raw bytes; the descriptor converts them.
/// </summary>
/// <remarks>https://exiftool.org/TagNames/Pentax.html#AEInfo</remarks>
public sealed class PentaxAEInfoDirectory : Directory
{
    public const int TagAEExposureTime = 0;
    public const int TagAEAperture = 1;
    public const int TagAEIso = 2;
    public const int TagAEXv = 3;
    public const int TagAEBXv = 4;
    public const int TagAEMinExposureTime = 5;
    public const int TagAEProgramMode = 6;
    public const int TagAEApertureSteps = 7;
    public const int TagAEMaxAperture = 8;
    public const int TagAEMaxAperture2 = 9;
    public const int TagAEMinAperture = 10;
    public const int TagAEMeteringMode = 11;
    public const int TagAEWhiteBalance = 12;
    public const int TagAEMeteringMode2 = 13;
    public const int TagFlashExposureCompSet = 14;
    public const int TagLevelIndicator = 15;
    public const int TagAEError = 16;
    public const int TagSceneMode = 17;

    private static readonly Dictionary<int, string> _tagNameMap = new()
    {
        { TagAEExposureTime, "AE Exposure Time" },
        { TagAEAperture, "AE Aperture" },
        { TagAEIso, "AE ISO" },
        { TagAEXv, "AE Xv" },
        { TagAEBXv, "AE BXv" },
        { TagAEMinExposureTime, "AE Min Exposure Time" },
        { TagAEProgramMode, "AE Program Mode" },
        { TagAEApertureSteps, "AE Aperture Steps" },
        { TagAEMaxAperture, "AE Max Aperture" },
        { TagAEMaxAperture2, "AE Max Aperture 2" },
        { TagAEMinAperture, "AE Min Aperture" },
        { TagAEMeteringMode, "AE Metering Mode" },
        { TagAEWhiteBalance, "AE White Balance" },
        { TagAEMeteringMode2, "AE Metering Mode 2" },
        { TagFlashExposureCompSet, "Flash Exposure Comp. Setting" },
        { TagLevelIndicator, "Level Indicator" },
        { TagAEError, "AE Error" },
        { TagSceneMode, "Scene Mode" },
    };

    public PentaxAEInfoDirectory() : base(_tagNameMap)
    {
        SetDescriptor(new PentaxAEInfoDescriptor(this));
    }

    public override string Name => "Pentax AE Info";

    internal static PentaxAEInfoDirectory FromReader(IndexedReader reader, int offset, int byteCount)
    {
        var directory = new PentaxAEInfoDirectory();

        void SetByte(int tag, int index)
        {
            if (index < byteCount)
                directory.Set(tag, (int)reader.GetByte(offset + index));
        }

        void SetSByte(int tag, int index)
        {
            if (index < byteCount)
                directory.Set(tag, (int)reader.GetSByte(offset + index));
        }

        if (byteCount == 21)
        {
            // The K-01
            SetByte(TagAEExposureTime, 2);
            SetByte(TagAEAperture, 3);
            SetByte(TagAEIso, 4);
            SetByte(TagAEXv, 5);
            SetSByte(TagAEBXv, 6);
            SetSByte(TagAEError, 8);
            SetByte(TagAEApertureSteps, 11);
            SetByte(TagSceneMode, 15);
            SetByte(TagAEMaxAperture, 16);
            SetByte(TagAEMaxAperture2, 17);
            SetByte(TagAEMinAperture, 18);
            SetByte(TagAEMinExposureTime, 19);
        }
        else if (byteCount is 48 or 64)
        {
            // The K-30, K-1 Mark II, K-3, K-50, K-70, K-500 and KP
            SetByte(TagAEExposureTime, 16);
            SetByte(TagAEAperture, 17);
            SetByte(TagAEIso, 18);
            SetByte(TagAEMaxAperture, 28);
            SetByte(TagAEMaxAperture2, 29);
            SetByte(TagAEMinAperture, 30);
            SetByte(TagAEMinExposureTime, 31);
        }
        else if (byteCount <= 25)
        {
            SetByte(TagAEExposureTime, 0);
            SetByte(TagAEAperture, 1);
            SetByte(TagAEIso, 2);
            SetByte(TagAEXv, 3);
            SetSByte(TagAEBXv, 4);
            SetByte(TagAEMinExposureTime, 5);
            SetByte(TagAEProgramMode, 6);

            // The fields after the flags (at index 7) are moved by one in blocks larger than 20 bytes
            var shift = byteCount > 20 ? 1 : 0;
            SetByte(TagAEApertureSteps, 8 + shift);
            SetByte(TagAEMaxAperture, 9 + shift);
            SetByte(TagAEMaxAperture2, 10 + shift);
            SetByte(TagAEMinAperture, 11 + shift);
            SetByte(TagAEMeteringMode, 12 + shift);

            // Only known to be valid for the 24 byte version of the K-7 and K-x
            if (byteCount == 24 && 13 + shift < byteCount)
            {
                var value = reader.GetByte(offset + 13 + shift);
                directory.Set(TagAEWhiteBalance, Masked(value, 0xf0));
                directory.Set(TagAEMeteringMode2, Masked(value, 0x0f));
            }

            SetSByte(TagFlashExposureCompSet, 14 + shift);
            SetByte(TagLevelIndicator, 21 + shift);
        }

        return directory;
    }
}

public sealed class PentaxAEInfoDescriptor(PentaxAEInfoDirectory directory)
    : TagDescriptor<PentaxAEInfoDirectory>(directory)
{
    private static readonly Dictionary<int, string> _programMode = new()
    {
        { 0, "M, P or TAv" },
        { 1, "Av, B or X" },
        { 2, "Tv" },
        { 3, "Sv or Green Mode" },
        { 8, "Hi-speed Program" },
        { 11, "Hi-speed Program (P-Shift)" },
        { 16, "DOF Program" },
        { 19, "DOF Program (P-Shift)" },
        { 24, "MTF Program" },
        { 27, "MTF Program (P-Shift)" },
        { 35, "Standard" },
        { 43, "Portrait" },
        { 51, "Landscape" },
        { 59, "Macro" },
        { 67, "Sport" },
        { 75, "Night Scene Portrait" },
        { 83, "No Flash" },
        { 91, "Night Scene" },
        { 99, "Surf & Snow" },
        { 104, "Night Snap" },
        { 107, "Text" },
        { 115, "Sunset" },
        { 123, "Kids" },
        { 131, "Pet" },
        { 139, "Candlelight" },
        { 144, "SCN" },
        { 147, "Museum" },
        { 160, "Program" },
        { 184, "Shallow DOF Program" },
        { 216, "HDR" },
    };

    private static readonly Dictionary<int, string> _meteringModeBits = new()
    {
        { 4, "Center-weighted average" },
        { 5, "Spot" },
    };

    private static readonly Dictionary<int, string> _meteringMode2Bits = new()
    {
        { 0, "Center-weighted average" },
        { 1, "Spot" },
    };

    private static readonly Dictionary<int, string> _whiteBalance = new()
    {
        { 0, "Standard" },
        { 1, "Daylight" },
        { 2, "Shade" },
        { 3, "Cloudy" },
        { 4, "Daylight Fluorescent" },
        { 5, "Day White Fluorescent" },
        { 6, "White Fluorescent" },
        { 7, "Tungsten" },
        { 8, "Unknown" },
    };

    private static readonly Dictionary<int, string> _sceneMode = new()
    {
        { 0, "Off" },
        { 1, "HDR" },
        { 4, "Auto PICT" },
        { 5, "Portrait" },
        { 6, "Landscape" },
        { 7, "Macro" },
        { 8, "Sport" },
        { 9, "Night Scene Portrait" },
        { 10, "No Flash" },
        { 11, "Night Scene" },
        { 12, "Surf & Snow" },
        { 14, "Sunset" },
        { 15, "Kids" },
        { 16, "Pet" },
        { 17, "Candlelight" },
        { 18, "Museum" },
        { 20, "Food" },
        { 21, "Stage Lighting" },
        { 22, "Night Snap" },
        { 25, "Night Scene HDR" },
        { 26, "Blue Sky" },
        { 27, "Forest" },
        { 29, "Backlight Silhouette" },
    };

    public override string? GetDescription(int tagType)
    {
        return tagType switch
        {
            PentaxAEInfoDirectory.TagAEExposureTime => GetAEExposureTimeDescription(),
            PentaxAEInfoDirectory.TagAEMinExposureTime => GetAEMinExposureTimeDescription(),
            PentaxAEInfoDirectory.TagAEAperture => FormatAperture(Directory, tagType, "0.0"),
            PentaxAEInfoDirectory.TagAEMaxAperture => FormatAperture(Directory, tagType, "0.0"),
            PentaxAEInfoDirectory.TagAEMaxAperture2 => FormatAperture(Directory, tagType, "0.0"),
            PentaxAEInfoDirectory.TagAEMinAperture => FormatAperture(Directory, tagType, "0"),
            PentaxAEInfoDirectory.TagAEIso => FormatIso(Directory, tagType),
            PentaxAEInfoDirectory.TagAEXv => GetAEXvDescription(),
            PentaxAEInfoDirectory.TagAEBXv => GetAEBXvDescription(),
            PentaxAEInfoDirectory.TagAEProgramMode => GetAEProgramModeDescription(),
            PentaxAEInfoDirectory.TagAEApertureSteps => GetAEApertureStepsDescription(),
            PentaxAEInfoDirectory.TagAEMeteringMode => GetAEMeteringModeDescription(),
            PentaxAEInfoDirectory.TagAEWhiteBalance => GetAEWhiteBalanceDescription(),
            PentaxAEInfoDirectory.TagAEMeteringMode2 => GetAEMeteringMode2Description(),
            PentaxAEInfoDirectory.TagFlashExposureCompSet => GetFlashExposureCompSetDescription(),
            PentaxAEInfoDirectory.TagLevelIndicator => GetLevelIndicatorDescription(),
            PentaxAEInfoDirectory.TagAEError => GetAEErrorDescription(),
            PentaxAEInfoDirectory.TagSceneMode => GetSceneModeDescription(),
            _ => base.GetDescription(tagType),
        };
    }

    public string? GetAEExposureTimeDescription() => FormatShutterSpeed(Directory, PentaxAEInfoDirectory.TagAEExposureTime, 32);

    public string? GetAEMinExposureTimeDescription() => FormatShutterSpeed(Directory, PentaxAEInfoDirectory.TagAEMinExposureTime, 32);

    public string? GetAEXvDescription()
    {
        return Directory.TryGetInt32(PentaxAEInfoDirectory.TagAEXv, out var value)
            ? FormatNumber((value - 64) / 8.0)
            : null;
    }

    public string? GetAEBXvDescription()
    {
        return Directory.TryGetInt32(PentaxAEInfoDirectory.TagAEBXv, out var value)
            ? FormatNumber(value / 8.0)
            : null;
    }

    public string? GetAEErrorDescription()
    {
        // Negated so that overexposure is positive
        return Directory.TryGetInt32(PentaxAEInfoDirectory.TagAEError, out var value)
            ? FormatNumber(-(value - 64) / 8.0)
            : null;
    }

    public string? GetAEProgramModeDescription() => Lookup(Directory, PentaxAEInfoDirectory.TagAEProgramMode, _programMode);

    public string? GetAEApertureStepsDescription()
    {
        return Directory.TryGetInt32(PentaxAEInfoDirectory.TagAEApertureSteps, out var value)
            ? value == 255 ? "n/a" : value.ToString(CultureInfo.InvariantCulture)
            : null;
    }

    public string? GetAEMeteringModeDescription() => Bitmask(Directory, PentaxAEInfoDirectory.TagAEMeteringMode, "Multi-segment", _meteringModeBits);

    public string? GetAEWhiteBalanceDescription() => Lookup(Directory, PentaxAEInfoDirectory.TagAEWhiteBalance, _whiteBalance);

    public string? GetAEMeteringMode2Description() => Bitmask(Directory, PentaxAEInfoDirectory.TagAEMeteringMode2, "Multi-segment", _meteringMode2Bits);

    public string? GetFlashExposureCompSetDescription()
    {
        return Directory.TryGetInt32(PentaxAEInfoDirectory.TagFlashExposureCompSet, out var value)
            ? FormatSigned(PentaxEv(value))
            : null;
    }

    public string? GetLevelIndicatorDescription()
    {
        return Directory.TryGetInt32(PentaxAEInfoDirectory.TagLevelIndicator, out var value)
            ? value == 90 ? "n/a" : value.ToString(CultureInfo.InvariantCulture)
            : null;
    }

    public string? GetSceneModeDescription() => Lookup(Directory, PentaxAEInfoDirectory.TagSceneMode, _sceneMode);
}
