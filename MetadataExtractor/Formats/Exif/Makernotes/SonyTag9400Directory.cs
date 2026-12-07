// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using System.Buffers.Binary;
using System.Globalization;
using System.Text.RegularExpressions;

namespace MetadataExtractor.Formats.Exif.Makernotes;

/// <summary>
/// Describes the enciphered Sony maker note tag 0x9400, which has the burst sequence numbers, the release mode, the orientation and similar.
/// There are three layouts, which are told apart by the first byte of the enciphered block and read like ExifTool does.
/// </summary>
public sealed class SonyTag9400Directory : Directory
{
    public const int TagSequenceImageNumber = 1;
    public const int TagSequenceFileNumber = 2;
    public const int TagReleaseMode2 = 3;
    public const int TagDigitalZoom = 4;
    public const int TagShotNumberSincePowerUp = 5;
    public const int TagSequenceLength = 6;
    public const int TagSequenceLengthFiles = 7;
    public const int TagCameraOrientation = 8;
    public const int TagQuality2 = 9;
    public const int TagSonyImageHeight = 10;
    public const int TagModelReleaseYear = 11;
    public const int TagShutterType = 12;

    private static readonly Dictionary<int, string> _tagNameMap = new()
    {
        { TagSequenceImageNumber, "Sequence Image Number" },
        { TagSequenceFileNumber, "Sequence File Number" },
        { TagReleaseMode2, "Release Mode 2" },
        { TagDigitalZoom, "Digital Zoom" },
        { TagShotNumberSincePowerUp, "Shot Number Since Power Up" },
        { TagSequenceLength, "Sequence Length" },
        { TagSequenceLengthFiles, "Sequence Length (Files)" },
        { TagCameraOrientation, "Camera Orientation" },
        { TagQuality2, "Quality 2" },
        { TagSonyImageHeight, "Sony Image Height" },
        { TagModelReleaseYear, "Model Release Year" },
        { TagShutterType, "Shutter Type" },
    };

    public SonyTag9400Directory() : base(_tagNameMap)
    {
        SetDescriptor(new SonyTag9400Descriptor(this));
    }

    public override string Name => "Sony Tag 9400";

    internal bool IsNewQualityLayout { get; private set; }

    /// <summary>Reads the enciphered block, or returns null if its layout is not known.</summary>
    internal static SonyTag9400Directory? FromBlock(byte[] block, string? model)
    {
        if (block.Length < 0x30)
            return null;

        model = model?.TrimEnd('\0', ' ') ?? "";
        var first = block[0];
        char layout;
        var data = block;
        if (first is 0x07 or 0x09 or 0x0a)
        {
            layout = 'a';
        }
        else if (first is 0x5e or 0xe7 or 0x04)
        {
            // enciphered twice
            layout = 'a';
            data = SonyInternalSerial.Decipher(data);
        }
        else if (first == 0x0c)
        {
            layout = 'b';
        }
        else if (first is 0x23 or 0x24 or 0x26 or 0x28 or 0x31 or 0x32 or 0x33 or 0x41 or 0x43)
        {
            layout = 'c';
        }
        else
        {
            return null;
        }

        data = SonyInternalSerial.Decipher(data);
        var directory = new SonyTag9400Directory();

        void Byte(int tag, int offset, int add = 0)
        {
            if (offset < data.Length)
                directory.Set(tag, data[offset] + add);
        }

        void UInt32(int tag, int offset, int add = 0)
        {
            if (offset + 4 <= data.Length)
                directory.Set(tag, (long)BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(offset)) + add);
        }

        var hasImageData = Regex.IsMatch(model, @"^(SLT-|HV|NEX-|Lunar|DSC-RX|Stellar)");
        switch (layout)
        {
            case 'a':
                UInt32(TagSequenceImageNumber, 0x08, 1);
                UInt32(TagSequenceFileNumber, 0x0c, 1);
                Byte(TagReleaseMode2, 0x10);
                if (!Regex.IsMatch(model, @"^(SLT-(A65|A77)V?|NEX-(5N|7|VG20E)|Lunar|DSC-(HX10V|HX20V|HX200V|TX20|TX55|TX300V|WX30|WX70))\b"))
                    Byte(TagDigitalZoom, 0x12);
                UInt32(TagShotNumberSincePowerUp, 0x1a);
                Byte(TagSequenceLength, 0x22);
                Byte(TagCameraOrientation, 0x28);
                Byte(TagQuality2, 0x29);
                if (hasImageData)
                {
                    SetImageHeight(directory, data, 0x44);
                    Byte(TagModelReleaseYear, 0x52);
                }

                break;

            case 'b':
                UInt32(TagSequenceImageNumber, 0x08, 1);
                UInt32(TagSequenceFileNumber, 0x0c, 1);
                Byte(TagReleaseMode2, 0x10);
                Byte(TagDigitalZoom, 0x12);
                UInt32(TagShotNumberSincePowerUp, 0x16);
                Byte(TagSequenceLength, 0x1e);
                Byte(TagCameraOrientation, 0x24);
                Byte(TagQuality2, 0x25);
                SetImageHeight(directory, data, 0x3f);
                Byte(TagModelReleaseYear, 0x46);
                break;

            default:
                var shift = Regex.IsMatch(model, "^(ILCE-(7M5|7RM6))") ? -1 : 0;
                Byte(TagReleaseMode2, 0x09);
                if (Regex.IsMatch(model, @"^(ILCA-(68|77M2|99M2)|ILCE-(5000|5100|6000|6300|6500|7|7M2|7R|7RM2|7S|7SM2|QX1)|DSC-(HX350|HX400V|HX60V|HX80|HX90|HX90V|QX30|RX0|RX1RM2|RX10|RX10M2|RX10M3|RX100M3|RX100M4|RX100M5|WX220|WX350|WX500))\b"))
                    UInt32(TagShotNumberSincePowerUp, 0x0a);
                UInt32(TagSequenceImageNumber, 0x12, 1);
                Byte(TagSequenceLength, 0x16);
                UInt32(TagSequenceFileNumber, 0x1a, 1);
                Byte(TagSequenceLengthFiles, 0x1e);
                Byte(TagCameraOrientation, 0x29 + shift);
                var newQuality = Regex.IsMatch(model, @"^(DSC-RX1RM3|ILCE-(1|1M2|6700|7CM2|7CR|7M4|7M5|7RM5|7RM6|7SM3|9M3)|ILME-(FX2|FX3A?|FX30)|ILX-LR1|ZV-(E1|E10M2))\b");
                directory.IsNewQualityLayout = newQuality;
                Byte(TagQuality2, 0x2a + shift);
                if (!Regex.IsMatch(model, @"^(DSC-RX1RM3|ILCE-(1|6700|7CM2|7CR|7M4|7M5|7RM5|7RM6|7SM3|9M3)|ILME-(FX2|FX3A?|FX30)|ZV-(E1|E10M2))\b"))
                    Byte(TagModelReleaseYear, 0x53 + shift);
                if (Regex.IsMatch(model, @"^DSC-(HX350|HX400V|HX60V|HX80|HX90|HX90V|QX30|RX10|RX10M2|RX10M3|RX100M3|RX100M4)\b"))
                    Byte(TagShutterType, 0x133);
                else if (Regex.IsMatch(model, @"^DSC-(HX95|HX99|RX0|RX0M2|RX10M4|RX100M5|RX100M5A|RX100M6)\b"))
                    Byte(TagShutterType, 0x139);
                else if (Regex.IsMatch(model, @"^(DSC-RX100M7A?|ZV-(1A?|1F|1M2))\b"))
                    Byte(TagShutterType, 0x13f);
                break;
        }

        return directory.Tags.Count == 0 ? null : directory;
    }

    private static void SetImageHeight(SonyTag9400Directory directory, byte[] data, int offset)
    {
        if (offset + 2 <= data.Length)
            directory.Set(TagSonyImageHeight, (int)BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(offset)));
    }
}

public sealed class SonyTag9400Descriptor(SonyTag9400Directory directory)
    : TagDescriptor<SonyTag9400Directory>(directory)
{
    private static readonly Dictionary<int, string> _releaseMode2 = new()
    {
        { 0, "Normal" }, { 1, "Continuous" }, { 2, "Continuous - Exposure Bracketing" }, { 3, "DRO or White Balance Bracketing" },
        { 5, "Continuous - Burst" }, { 6, "Single Frame - Capture During Movie" }, { 7, "Continuous - Sweep Panorama" },
        { 8, "Continuous - Anti-Motion Blur, Hand-held Twilight" }, { 9, "Continuous - HDR" }, { 10, "Continuous - Background defocus" },
        { 13, "Continuous - 3D Sweep Panorama" }, { 15, "Continuous - High Resolution Sweep Panorama" }, { 16, "Continuous - 3D Image" },
        { 17, "Continuous - Burst 2" }, { 18, "Normal - iAuto+" }, { 19, "Continuous - Speed/Advance Priority" },
        { 20, "Continuous - Multi Frame NR" }, { 23, "Single-frame - Exposure Bracketing" }, { 26, "Continuous Low" },
        { 27, "Continuous - High Sensitivity" }, { 28, "Smile Shutter" }, { 29, "Continuous - Tele-zoom Advance Priority" },
        { 146, "Single Frame - Movie Capture" },
    };

    private static readonly Dictionary<int, string> _sequenceLength = new()
    {
        { 0, "Continuous" }, { 1, "1 shot" }, { 2, "2 shots" }, { 3, "3 shots" }, { 4, "4 shots" }, { 5, "5 shots" }, { 6, "6 shots" },
        { 7, "7 shots" }, { 9, "9 shots" }, { 10, "10 shots" }, { 12, "12 shots" }, { 16, "16 shots" },
        { 100, "Continuous - iSweep Panorama" }, { 200, "Continuous - Sweep Panorama" },
    };

    private static readonly Dictionary<int, string> _sequenceLengthFiles = new()
    {
        { 0, "Continuous" }, { 1, "1 file" }, { 2, "2 files" }, { 3, "3 files" }, { 5, "5 files" }, { 7, "7 files" }, { 9, "9 files" }, { 10, "10 files" },
    };

    private static readonly Dictionary<int, string> _quality2 = new()
    {
        { 0, "JPEG" }, { 1, "RAW" }, { 2, "RAW + JPEG" }, { 3, "JPEG + MPO" },
    };

    private static readonly Dictionary<int, string> _quality2New = new()
    {
        { 1, "JPEG" }, { 2, "RAW" }, { 3, "RAW + JPEG" }, { 4, "HEIF" }, { 6, "RAW + HEIF" },
    };

    private static readonly Dictionary<int, string> _orientation = new()
    {
        { 1, "Horizontal (normal)" }, { 3, "Rotate 180" }, { 6, "Rotate 90 CW" }, { 8, "Rotate 270 CW" },
    };

    private static readonly Dictionary<int, string> _shutterType = new()
    {
        { 7, "Electronic" }, { 23, "Mechanical" },
    };

    public override string? GetDescription(int tagType)
    {
        return tagType switch
        {
            SonyTag9400Directory.TagReleaseMode2 => Lookup(tagType, _releaseMode2),
            SonyTag9400Directory.TagDigitalZoom => GetIndexedDescription(tagType, "No", "Yes"),
            SonyTag9400Directory.TagSequenceLength => Lookup(tagType, _sequenceLength),
            SonyTag9400Directory.TagSequenceLengthFiles => Lookup(tagType, _sequenceLengthFiles),
            SonyTag9400Directory.TagCameraOrientation => Lookup(tagType, _orientation),
            SonyTag9400Directory.TagQuality2 => Lookup(tagType, Directory.IsNewQualityLayout ? _quality2New : _quality2),
            SonyTag9400Directory.TagSonyImageHeight => GetImageHeightDescription(),
            SonyTag9400Directory.TagModelReleaseYear => Directory.TryGetInt32(tagType, out var year) ? string.Format(CultureInfo.InvariantCulture, "20{0:D2}", year) : null,
            SonyTag9400Directory.TagShutterType => Lookup(tagType, _shutterType),
            _ => base.GetDescription(tagType),
        };
    }

    private string? Lookup(int tagType, Dictionary<int, string> map)
    {
        return Directory.TryGetInt32(tagType, out var value)
            ? map.TryGetValue(value, out var text) ? text : $"Unknown ({value})"
            : null;
    }

    private string? GetImageHeightDescription()
    {
        return Directory.TryGetInt32(SonyTag9400Directory.TagSonyImageHeight, out var value)
            ? value > 0 ? (8 * value).ToString(CultureInfo.InvariantCulture) : "n.a."
            : null;
    }
}
