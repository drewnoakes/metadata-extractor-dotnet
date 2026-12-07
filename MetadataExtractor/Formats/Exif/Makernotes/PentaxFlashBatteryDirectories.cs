// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using System.Globalization;
using static MetadataExtractor.Formats.Exif.Makernotes.PentaxBinary;

namespace MetadataExtractor.Formats.Exif.Makernotes;

/// <summary>Flash information (tag 0x0208) of a Pentax maker note, written by the K10D, K20D and K200D.</summary>
/// <remarks>https://exiftool.org/TagNames/Pentax.html#FlashInfo</remarks>
public sealed class PentaxFlashInfoDirectory : Directory
{
    public const int TagFlashStatus = 0;
    public const int TagInternalFlashMode = 1;
    public const int TagExternalFlashMode = 2;
    public const int TagInternalFlashStrength = 3;
    public const int TagTtlDaAUp = 4;
    public const int TagTtlDaADown = 5;
    public const int TagTtlDaBUp = 6;
    public const int TagTtlDaBDown = 7;
    public const int TagExternalFlashGuideNumber = 24;
    public const int TagExternalFlashExposureComp = 25;
    public const int TagExternalFlashBounce = 26;

    private static readonly Dictionary<int, string> _tagNameMap = new()
    {
        { TagFlashStatus, "Flash Status" },
        { TagInternalFlashMode, "Internal Flash Mode" },
        { TagExternalFlashMode, "External Flash Mode" },
        { TagInternalFlashStrength, "Internal Flash Strength" },
        { TagTtlDaAUp, "TTL DA AUp" },
        { TagTtlDaADown, "TTL DA ADown" },
        { TagTtlDaBUp, "TTL DA BUp" },
        { TagTtlDaBDown, "TTL DA BDown" },
        { TagExternalFlashGuideNumber, "External Flash Guide Number" },
        { TagExternalFlashExposureComp, "External Flash Exposure Comp" },
        { TagExternalFlashBounce, "External Flash Bounce" },
    };

    public PentaxFlashInfoDirectory() : base(_tagNameMap)
    {
        SetDescriptor(new PentaxFlashInfoDescriptor(this));
    }

    public override string Name => "Pentax Flash Info";

    internal static PentaxFlashInfoDirectory FromReader(IndexedReader reader, int offset, int byteCount)
    {
        var directory = new PentaxFlashInfoDirectory();

        // Only the 27 byte version is understood
        if (byteCount != 27)
            return directory;

        foreach (var tag in new[] { TagFlashStatus, TagInternalFlashMode, TagExternalFlashMode, TagInternalFlashStrength, TagTtlDaAUp, TagTtlDaADown, TagTtlDaBUp, TagTtlDaBDown, TagExternalFlashExposureComp, TagExternalFlashBounce })
            directory.Set(tag, (int)reader.GetByte(offset + tag));

        directory.Set(TagExternalFlashGuideNumber, Masked(reader.GetByte(offset + 24), 0x1f));

        return directory;
    }
}

public sealed class PentaxFlashInfoDescriptor(PentaxFlashInfoDirectory directory)
    : TagDescriptor<PentaxFlashInfoDirectory>(directory)
{
    private static readonly Dictionary<int, string> _flashStatus = new()
    {
        { 0x00, "Off" },
        { 0x01, "Off (1)" },
        { 0x02, "External, Did not fire" },
        { 0x06, "External, Fired" },
        { 0x08, "Internal, Did not fire (0x08)" },
        { 0x09, "Internal, Did not fire" },
        { 0x0d, "Internal, Fired" },
    };

    private static readonly Dictionary<int, string> _internalFlashMode = new()
    {
        { 0x00, "n/a - Off-Auto-Aperture" },
        { 0x86, "Fired, Wireless (Control)" },
        { 0x95, "Fired, Wireless (Master)" },
        { 0xc0, "Fired" },
        { 0xc1, "Fired, Red-eye reduction" },
        { 0xc2, "Fired, Auto" },
        { 0xc3, "Fired, Auto, Red-eye reduction" },
        { 0xc6, "Fired, Wireless (Control), Fired normally not as control" },
        { 0xc8, "Fired, Slow-sync" },
        { 0xc9, "Fired, Slow-sync, Red-eye reduction" },
        { 0xca, "Fired, Trailing-curtain Sync" },
        { 0xf0, "Did not fire, Normal" },
        { 0xf1, "Did not fire, Red-eye reduction" },
        { 0xf2, "Did not fire, Auto" },
        { 0xf3, "Did not fire, Auto, Red-eye reduction" },
        { 0xf4, "Did not fire, (Unknown 0xf4)" },
        { 0xf5, "Did not fire, Wireless (Master)" },
        { 0xf6, "Did not fire, Wireless (Control)" },
        { 0xf8, "Did not fire, Slow-sync" },
        { 0xf9, "Did not fire, Slow-sync, Red-eye reduction" },
        { 0xfa, "Did not fire, Trailing-curtain Sync" },
    };

    private static readonly Dictionary<int, string> _externalFlashMode = new()
    {
        { 0x00, "n/a - Off-Auto-Aperture" },
        { 0x3f, "Off" },
        { 0x40, "On, Auto" },
        { 0xbf, "On, Flash Problem" },
        { 0xc0, "On, Manual" },
        { 0xc4, "On, P-TTL Auto" },
        { 0xc5, "On, Contrast-control Sync" },
        { 0xc6, "On, High-speed Sync" },
        { 0xcc, "On, Wireless" },
        { 0xcd, "On, Wireless, High-speed Sync" },
        { 0xf0, "Not Connected" },
    };

    private static readonly Dictionary<int, string> _externalFlashExposureComp = new()
    {
        { 0, "n/a" },
        { 144, "n/a (Manual Mode)" },
        { 164, "-3.0" },
        { 167, "-2.5" },
        { 168, "-2.0" },
        { 171, "-1.5" },
        { 172, "-1.0" },
        { 175, "-0.5" },
        { 176, "0.0" },
        { 179, "0.5" },
        { 180, "1.0" },
    };

    private static readonly Dictionary<int, string> _externalFlashBounce = new()
    {
        { 0, "n/a" },
        { 16, "Direct" },
        { 48, "Bounce" },
    };

    public override string? GetDescription(int tagType)
    {
        return tagType switch
        {
            PentaxFlashInfoDirectory.TagFlashStatus => Lookup(Directory, tagType, _flashStatus),
            PentaxFlashInfoDirectory.TagInternalFlashMode => Lookup(Directory, tagType, _internalFlashMode),
            PentaxFlashInfoDirectory.TagExternalFlashMode => Lookup(Directory, tagType, _externalFlashMode),
            PentaxFlashInfoDirectory.TagExternalFlashGuideNumber => GetExternalFlashGuideNumberDescription(),
            PentaxFlashInfoDirectory.TagExternalFlashExposureComp => Lookup(Directory, tagType, _externalFlashExposureComp),
            PentaxFlashInfoDirectory.TagExternalFlashBounce => Lookup(Directory, tagType, _externalFlashBounce),
            _ => base.GetDescription(tagType),
        };
    }

    public string? GetExternalFlashGuideNumberDescription()
    {
        if (!Directory.TryGetInt32(PentaxFlashInfoDirectory.TagExternalFlashGuideNumber, out var value))
            return null;

        if (value == 0)
            return "n/a";

        // A guide number of 14 is stored as 29
        if (value == 29)
            value = -3;

        return ((int)(Math.Pow(2, value / 16.0 + 4) + 0.5)).ToString(CultureInfo.InvariantCulture);
    }
}

/// <summary>Battery information (tag 0x0216) of a Pentax maker note. What is known depends on the model.</summary>
/// <remarks>https://exiftool.org/TagNames/Pentax.html#BatteryInfo</remarks>
public sealed class PentaxBatteryInfoDirectory : Directory
{
    public const int TagPowerSource = 0;
    public const int TagPowerAvailable = 1;
    public const int TagBodyBatteryState = 2;
    public const int TagGripBatteryState = 3;
    public const int TagBodyBatteryAdNoLoad = 4;
    public const int TagBodyBatteryAdLoad = 5;
    public const int TagGripBatteryAdNoLoad = 6;
    public const int TagGripBatteryAdLoad = 7;
    public const int TagBodyBatteryVoltage1 = 8;
    public const int TagBodyBatteryVoltage2 = 9;
    public const int TagBodyBatteryVoltage3 = 10;
    public const int TagBodyBatteryVoltage4 = 11;
    public const int TagBodyBatteryPercent = 12;
    public const int TagBodyBatteryVoltage = 13;
    public const int TagGripBatteryPercent = 14;
    public const int TagGripBatteryVoltage = 15;

    private static readonly Dictionary<int, string> _tagNameMap = new()
    {
        { TagPowerSource, "Power Source" },
        { TagPowerAvailable, "Power Available" },
        { TagBodyBatteryState, "Body Battery State" },
        { TagGripBatteryState, "Grip Battery State" },
        { TagBodyBatteryAdNoLoad, "Body Battery A/D No Load" },
        { TagBodyBatteryAdLoad, "Body Battery A/D Load" },
        { TagGripBatteryAdNoLoad, "Grip Battery A/D No Load" },
        { TagGripBatteryAdLoad, "Grip Battery A/D Load" },
        { TagBodyBatteryVoltage1, "Body Battery Voltage 1" },
        { TagBodyBatteryVoltage2, "Body Battery Voltage 2" },
        { TagBodyBatteryVoltage3, "Body Battery Voltage 3" },
        { TagBodyBatteryVoltage4, "Body Battery Voltage 4" },
        { TagBodyBatteryPercent, "Body Battery Percent" },
        { TagBodyBatteryVoltage, "Body Battery Voltage" },
        { TagGripBatteryPercent, "Grip Battery Percent" },
        { TagGripBatteryVoltage, "Grip Battery Voltage" },
    };

    public PentaxBatteryInfoDirectory() : base(_tagNameMap)
    {
        SetDescriptor(new PentaxBatteryInfoDescriptor(this));
    }

    public override string Name => "Pentax Battery Info";

    /// <summary>The model, which decides how some of the values are decoded.</summary>
    internal string? Model { get; private set; }

    internal bool IsK3MarkIII { get; private set; }

    internal bool IsOldDslr { get; private set; }

    internal static PentaxBatteryInfoDirectory FromReader(IndexedReader reader, int offset, int byteCount, string? model)
    {
        var directory = new PentaxBatteryInfoDirectory { Model = model };

        // The values are stored with the byte order of the file, which is sometimes changed by software
        int Byte(int index) => reader.GetByte(offset + index);

        void SetByte(int tag, int index)
        {
            if (index < byteCount)
                directory.Set(tag, Byte(index));
        }

        void SetUInt16(int tag, int index)
        {
            if (index + 2 <= byteCount)
                directory.Set(tag, ReadUInt16Be(reader, offset + index));
        }

        var isK3III = ModelMatches(model, "K-3 Mark III");
        directory.IsK3MarkIII = isK3III;

        if (byteCount < 1)
            return directory;

        if (isK3III)
        {
            directory.Set(TagPowerSource, Masked(Byte(0), 0x0f));
            directory.Set(TagPowerAvailable, Masked(Byte(0), 0xf0));
            SetByte(TagBodyBatteryState, 2);
            SetByte(TagBodyBatteryPercent, 3);
            if (byteCount >= 8)
                directory.Set(TagBodyBatteryVoltage, ReadUInt32Be(reader, offset + 4));

            SetByte(TagGripBatteryState, 16);
            SetByte(TagGripBatteryPercent, 17);
            if (byteCount >= 22)
                directory.Set(TagGripBatteryVoltage, ReadUInt32Be(reader, offset + 18));

            return directory;
        }

        directory.Set(TagPowerSource, Masked(Byte(0), 0x0f));

        var isOldDslr = ModelMatches(model, @"(\*ist|K100D|K200D|K10D|GX10|K20D|GX20|GX-1[LS]?)\b");
        directory.IsOldDslr = isOldDslr;

        if (byteCount > 1 && (isOldDslr || !ModelMatches(model, @"(K110D|K2000|K-m)\b")))
            directory.Set(TagBodyBatteryState, Masked(Byte(1), 0xf0));

        var hasGrip = ModelMatches(model, @"(K10D|GX10|K20D|GX20)\b");
        if (byteCount > 1 && hasGrip)
            directory.Set(TagGripBatteryState, Masked(Byte(1), 0x0f));

        var hasAdValues = ModelMatches(model, @"(\*ist|K100D|K200D|K10D|GX10|K20D|GX20|GX-1[LS]?)\b");
        if (hasAdValues)
        {
            SetByte(TagBodyBatteryAdNoLoad, 2);
            if (ModelMatches(model, @"(\*ist|K100D|K200D|K10D|GX10|K20D|GX20)\b"))
                SetByte(TagBodyBatteryAdLoad, 3);

            if (ModelMatches(model, @"(\*ist|K10D|GX10|K20D|GX20|GX-1[LS]?)\b"))
                SetByte(TagGripBatteryAdNoLoad, 4);

            if (ModelMatches(model, @"(\*ist|K10D|GX10|K20D|GX20)\b"))
                SetByte(TagGripBatteryAdLoad, 5);
        }

        if (ModelMatches(model, @"(645D|645Z|K-(1|01|3|5|7|30|50|70|500|r|x|S[12])|KF|KP)\b") && !ModelMatches(model, "III"))
        {
            SetUInt16(TagBodyBatteryVoltage1, 2);
            SetUInt16(TagBodyBatteryVoltage2, 4);
        }

        if (ModelMatches(model, @"(K-5|K-r|645D)\b"))
            SetUInt16(TagBodyBatteryVoltage3, 6);

        if (ModelMatches(model, @"(K-5|K-r)\b"))
            SetUInt16(TagBodyBatteryVoltage4, 8);

        return directory;
    }
}

public sealed class PentaxBatteryInfoDescriptor(PentaxBatteryInfoDirectory directory)
    : TagDescriptor<PentaxBatteryInfoDirectory>(directory)
{
    private static readonly Dictionary<int, string> _powerSource = new()
    {
        { 1, "Camera Battery" },
        { 2, "Body Battery" },
        { 3, "Grip Battery" },
        { 4, "External Power Supply" },
    };

    private static readonly Dictionary<int, string> _powerSourceK3III = new()
    {
        { 1, "Body Battery" },
        { 2, "Grip Battery" },
        { 4, "External Power Supply" },
    };

    private static readonly Dictionary<int, string> _powerAvailableBits = new()
    {
        { 0, "Body Battery" },
        { 1, "Grip Battery" },
        { 3, "External Power Supply" },
    };

    private static readonly Dictionary<int, string> _batteryStateOld = new()
    {
        { 1, "Empty or Missing" },
        { 2, "Almost Empty" },
        { 3, "Running Low" },
        { 4, "Full" },
    };

    private static readonly Dictionary<int, string> _batteryState = new()
    {
        { 1, "Empty or Missing" },
        { 2, "Almost Empty" },
        { 3, "Running Low" },
        { 4, "Close to Full" },
        { 5, "Full" },
    };

    private static readonly Dictionary<int, string> _batteryStateK3III = new()
    {
        { 0, "Empty or Missing" },
        { 1, "Almost Empty" },
        { 2, "Running Low" },
        { 3, "Half Full" },
        { 4, "Close to Full" },
        { 5, "Full" },
    };

    public override string? GetDescription(int tagType)
    {
        return tagType switch
        {
            PentaxBatteryInfoDirectory.TagPowerSource => Lookup(Directory, tagType, Directory.IsK3MarkIII ? _powerSourceK3III : _powerSource),
            PentaxBatteryInfoDirectory.TagPowerAvailable => GetPowerAvailableDescription(),
            PentaxBatteryInfoDirectory.TagBodyBatteryState => GetBodyBatteryStateDescription(),
            PentaxBatteryInfoDirectory.TagGripBatteryState => Lookup(Directory, tagType, Directory.IsK3MarkIII ? _batteryStateK3III : _batteryStateOld),
            PentaxBatteryInfoDirectory.TagBodyBatteryAdNoLoad => GetAdDescription(tagType, 155, 35),
            PentaxBatteryInfoDirectory.TagBodyBatteryAdLoad => GetAdDescription(tagType, 152, 34),
            PentaxBatteryInfoDirectory.TagBodyBatteryVoltage1
                or PentaxBatteryInfoDirectory.TagBodyBatteryVoltage2
                or PentaxBatteryInfoDirectory.TagBodyBatteryVoltage3
                or PentaxBatteryInfoDirectory.TagBodyBatteryVoltage4 => GetVoltageDescription(tagType, 100),
            PentaxBatteryInfoDirectory.TagBodyBatteryVoltage or PentaxBatteryInfoDirectory.TagGripBatteryVoltage => GetK3IIIVoltageDescription(tagType),
            _ => base.GetDescription(tagType),
        };
    }

    public string? GetPowerAvailableDescription() => Bitmask(Directory, PentaxBatteryInfoDirectory.TagPowerAvailable, null, _powerAvailableBits);

    public string? GetBodyBatteryStateDescription()
    {
        return Lookup(Directory, PentaxBatteryInfoDirectory.TagBodyBatteryState, Directory.IsK3MarkIII ? _batteryStateK3III : Directory.IsOldDslr ? _batteryStateOld : _batteryState);
    }

    private string? GetAdDescription(int tagType, int empty, int range)
    {
        if (!Directory.TryGetInt32(tagType, out var value))
            return null;

        // The K10D and K20D values are roughly calibrated for a new battery
        if (!ModelMatches(Directory.Model, @"(K10D|GX10|K20D|GX20)\b"))
            return value.ToString(CultureInfo.InvariantCulture);

        return FormattableString.Invariant($"{value} ({value * 8.18 / 186:0.0}V, {(value - empty) * 100 / range}%)");
    }

    private string? GetVoltageDescription(int tagType, int divisor)
    {
        return Directory.TryGetInt32(tagType, out var value)
            ? FormattableString.Invariant($"{value / (double)divisor:0.00} V")
            : null;
    }

    private string? GetK3IIIVoltageDescription(int tagType)
    {
        return Directory.TryGetInt64(tagType, out var value)
            ? FormattableString.Invariant($"{value * 4e-8 + 0.27219:0.00} V")
            : null;
    }
}
