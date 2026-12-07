// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using System.Globalization;

namespace MetadataExtractor.Formats.Exif.Makernotes;

// The Fujifilm tags 0x102b, 0x102d, 0x102e and 0x1103 each hold a number with several settings in separate bit fields.

/// <summary>Describes the priority settings of Fujifilm cameras (maker note tag 0x102b).</summary>
public sealed class FujifilmPrioritySettingsDirectory : Directory
{
    public const int TagAfSPriority = 1;
    public const int TagAfCPriority = 2;

    private static readonly Dictionary<int, string> _tagNameMap = new()
    {
        { TagAfSPriority, "AF-S Priority" },
        { TagAfCPriority, "AF-C Priority" },
    };

    public FujifilmPrioritySettingsDirectory() : base(_tagNameMap)
    {
        SetDescriptor(new FujifilmPrioritySettingsDescriptor(this));
    }

    public override string Name => "Fujifilm Priority Settings";

    internal static FujifilmPrioritySettingsDirectory FromValue(uint value)
    {
        var directory = new FujifilmPrioritySettingsDirectory();
        directory.Set(TagAfSPriority, (int)(value & 0x0f));
        directory.Set(TagAfCPriority, (int)((value >> 4) & 0x0f));
        return directory;
    }
}

public sealed class FujifilmPrioritySettingsDescriptor(FujifilmPrioritySettingsDirectory directory)
    : TagDescriptor<FujifilmPrioritySettingsDirectory>(directory)
{
    public override string? GetDescription(int tagType)
    {
        return tagType switch
        {
            FujifilmPrioritySettingsDirectory.TagAfSPriority or FujifilmPrioritySettingsDirectory.TagAfCPriority => GetIndexedDescription(tagType, 1, "Release", "Focus"),
            _ => base.GetDescription(tagType),
        };
    }
}

/// <summary>Describes the focus settings of Fujifilm cameras (maker note tag 0x102d).</summary>
public sealed class FujifilmFocusSettingsDirectory : Directory
{
    public const int TagFocusMode2 = 1;
    public const int TagPreAf = 2;
    public const int TagAfAreaMode = 3;
    public const int TagAfAreaPointSize = 4;
    public const int TagAfAreaZoneSize = 5;

    private static readonly Dictionary<int, string> _tagNameMap = new()
    {
        { TagFocusMode2, "Focus Mode 2" },
        { TagPreAf, "Pre AF" },
        { TagAfAreaMode, "AF Area Mode" },
        { TagAfAreaPointSize, "AF Area Point Size" },
        { TagAfAreaZoneSize, "AF Area Zone Size" },
    };

    public FujifilmFocusSettingsDirectory() : base(_tagNameMap)
    {
        SetDescriptor(new FujifilmFocusSettingsDescriptor(this));
    }

    public override string Name => "Fujifilm Focus Settings";

    internal static FujifilmFocusSettingsDirectory FromValue(uint value)
    {
        var directory = new FujifilmFocusSettingsDirectory();
        directory.Set(TagFocusMode2, (int)(value & 0x0f));
        directory.Set(TagPreAf, (int)((value >> 4) & 0x0f));
        directory.Set(TagAfAreaMode, (int)((value >> 8) & 0x0f));
        directory.Set(TagAfAreaPointSize, (int)((value >> 12) & 0x0f));
        directory.Set(TagAfAreaZoneSize, (int)((value >> 16) & 0xff));
        return directory;
    }
}

public sealed class FujifilmFocusSettingsDescriptor(FujifilmFocusSettingsDirectory directory)
    : TagDescriptor<FujifilmFocusSettingsDirectory>(directory)
{
    public override string? GetDescription(int tagType)
    {
        return tagType switch
        {
            FujifilmFocusSettingsDirectory.TagFocusMode2 => GetIndexedDescription(tagType, "AF-M", "AF-S", "AF-C"),
            FujifilmFocusSettingsDirectory.TagPreAf => GetIndexedDescription(tagType, "Off", "On"),
            FujifilmFocusSettingsDirectory.TagAfAreaMode => GetIndexedDescription(tagType, "Single Point", "Zone", "Wide/Tracking"),
            FujifilmFocusSettingsDirectory.TagAfAreaPointSize => GetSize(tagType, zone: false),
            FujifilmFocusSettingsDirectory.TagAfAreaZoneSize => GetSize(tagType, zone: true),
            _ => base.GetDescription(tagType),
        };
    }

    private string? GetSize(int tagType, bool zone)
    {
        if (!Directory.TryGetInt32(tagType, out var value))
            return null;
        if (value == 0)
            return "n/a";
        return zone
            ? string.Format(CultureInfo.InvariantCulture, "{0} x {1}", value & 0x0f, value >> 5)
            : value.ToString(CultureInfo.InvariantCulture);
    }
}

/// <summary>Describes the continuous autofocus settings of Fujifilm cameras (maker note tag 0x102e).</summary>
public sealed class FujifilmAfcSettingsDirectory : Directory
{
    public const int TagAfCSetting = 1;
    public const int TagAfCTrackingSensitivity = 2;
    public const int TagAfCSpeedTrackingSensitivity = 3;
    public const int TagAfCZoneAreaSwitching = 4;

    private static readonly Dictionary<int, string> _tagNameMap = new()
    {
        { TagAfCSetting, "AF-C Setting" },
        { TagAfCTrackingSensitivity, "AF-C Tracking Sensitivity" },
        { TagAfCSpeedTrackingSensitivity, "AF-C Speed Tracking Sensitivity" },
        { TagAfCZoneAreaSwitching, "AF-C Zone Area Switching" },
    };

    public FujifilmAfcSettingsDirectory() : base(_tagNameMap)
    {
        SetDescriptor(new FujifilmAfcSettingsDescriptor(this));
    }

    public override string Name => "Fujifilm AF-C Settings";

    internal static FujifilmAfcSettingsDirectory FromValue(uint value)
    {
        var directory = new FujifilmAfcSettingsDirectory();
        directory.Set(TagAfCSetting, (int)value);
        directory.Set(TagAfCTrackingSensitivity, (int)(value & 0x0f));
        directory.Set(TagAfCSpeedTrackingSensitivity, (int)((value >> 4) & 0x0f));
        directory.Set(TagAfCZoneAreaSwitching, (int)((value >> 8) & 0x0f));
        return directory;
    }
}

public sealed class FujifilmAfcSettingsDescriptor(FujifilmAfcSettingsDirectory directory)
    : TagDescriptor<FujifilmAfcSettingsDirectory>(directory)
{
    public override string? GetDescription(int tagType)
    {
        return tagType switch
        {
            FujifilmAfcSettingsDirectory.TagAfCSetting => GetSettingDescription(),
            FujifilmAfcSettingsDirectory.TagAfCZoneAreaSwitching => GetIndexedDescription(tagType, "Front", "Auto", "Center"),
            _ => base.GetDescription(tagType),
        };
    }

    // The presets of the X-T3
    private string? GetSettingDescription()
    {
        if (!Directory.TryGetInt32(FujifilmAfcSettingsDirectory.TagAfCSetting, out var value))
            return null;

        return value switch
        {
            0x102 => "Set 1 (multi-purpose)",
            0x203 => "Set 2 (ignore obstacles)",
            0x122 => "Set 3 (accelerating subject)",
            0x010 => "Set 4 (suddenly appearing subject)",
            0x123 => "Set 5 (erratic motion)",
            _ => string.Format(CultureInfo.InvariantCulture, "Set 6 (custom 0x{0:x3})", value),
        };
    }
}

/// <summary>Describes the drive settings of Fujifilm cameras (maker note tag 0x1103).</summary>
public sealed class FujifilmDriveSettingsDirectory : Directory
{
    public const int TagDriveMode = 1;
    public const int TagDriveSpeed = 2;

    private static readonly Dictionary<int, string> _tagNameMap = new()
    {
        { TagDriveMode, "Drive Mode" },
        { TagDriveSpeed, "Drive Speed" },
    };

    public FujifilmDriveSettingsDirectory() : base(_tagNameMap)
    {
        SetDescriptor(new FujifilmDriveSettingsDescriptor(this));
    }

    public override string Name => "Fujifilm Drive Settings";

    internal static FujifilmDriveSettingsDirectory FromValue(uint value)
    {
        var directory = new FujifilmDriveSettingsDirectory();
        directory.Set(TagDriveMode, (int)(value & 0xff));
        directory.Set(TagDriveSpeed, (int)(value >> 24));
        return directory;
    }
}

public sealed class FujifilmDriveSettingsDescriptor(FujifilmDriveSettingsDirectory directory)
    : TagDescriptor<FujifilmDriveSettingsDirectory>(directory)
{
    public override string? GetDescription(int tagType)
    {
        return tagType switch
        {
            FujifilmDriveSettingsDirectory.TagDriveMode => GetIndexedDescription(tagType, "Single", "Continuous Low", "Continuous High"),
            FujifilmDriveSettingsDirectory.TagDriveSpeed => GetDriveSpeedDescription(),
            _ => base.GetDescription(tagType),
        };
    }

    private string? GetDriveSpeedDescription()
    {
        if (!Directory.TryGetInt32(FujifilmDriveSettingsDirectory.TagDriveSpeed, out var value))
            return null;
        return value == 0 ? "n/a" : value.ToString(CultureInfo.InvariantCulture) + " fps";
    }
}
