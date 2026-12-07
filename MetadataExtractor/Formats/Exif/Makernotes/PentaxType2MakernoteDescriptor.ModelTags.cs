// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using System.Globalization;
using System.Text.RegularExpressions;
using static MetadataExtractor.Formats.Exif.Makernotes.PentaxType2MakernoteDirectory;

namespace MetadataExtractor.Formats.Exif.Makernotes;

// Tags whose meaning depends on the camera make or model, or that hold several values with a table each.
// Value tables are taken from ExifTool's Pentax.pm.
public sealed partial class PentaxType2MakernoteDescriptor
{
    private string? GetModelDependentDescription(int tagType)
    {
        return tagType switch
        {
            TagPictureMode => GetPictureModeDescription(),
            TagFlashMode => GetFlashModeDescription(),
            TagFocusMode => GetFocusModeDescription(),
            TagAFPointSelected => GetAFPointSelectedDescription(),
            TagAFPointsInFocus => GetAFPointsInFocusDescription(),
            TagPictureMode2 => GetPictureMode2Description(),
            TagDriveMode => GetDriveModeDescription(),
            TagAFPointsInFocus2 => GetAFPointsInFocus2Description(),
            _ => null,
        };
    }

    private bool ModelMatches(string pattern) => Directory.Model is { } model && Regex.IsMatch(model, pattern, RegexOptions.CultureInvariant);

    private int[]? GetValues(int tagType)
    {
        if (Directory.GetInt32Array(tagType) is { Length: > 0 } values)
            return values;
        return Directory.TryGetInt32(tagType, out var single) ? [single] : null;
    }

    private static string Describe(int value, Dictionary<int, string> table, bool hex)
    {
        if (table.TryGetValue(value, out var text))
            return text;
        return hex ? FormattableString.Invariant($"Unknown (0x{value:x})") : FormattableString.Invariant($"Unknown ({value})");
    }

    /// <summary>Describes each value with the table at the same position, like a Perl PrintConv list. Values without a table are shown as they are.</summary>
    private string? DescribeList(int tagType, bool hex, params Dictionary<int, string>[] tables)
    {
        if (GetValues(tagType) is not { } values)
            return null;

        return string.Join(", ", values.Select((v, i) => i < tables.Length
            ? Describe(v, tables[i], hex)
            : v.ToString(CultureInfo.InvariantCulture)));
    }

    // 0x000b

    public string? GetPictureModeDescription()
    {
        if (GetValues(TagPictureMode) is not { } values)
            return null;

        // The Optio 555 uses a different set of names for the first four modes
        var optio555 = values[0] is >= 0 and < 4 && ModelMatches(@"Optio 555\b");
        var first = optio555
            ? _optio555PictureModes.TryGetValue(values[0], out var special) ? special : Describe(values[0], _pictureModes, false)
            : Describe(values[0], _pictureModes, false);

        return values.Length > 1
            ? first + ", " + string.Join(", ", values.Skip(1).Select(v => v.ToString(CultureInfo.InvariantCulture)))
            : first;
    }

    // 0x000c

    public string? GetFlashModeDescription() => DescribeList(TagFlashMode, true, _flashModes, _flashModes2);

    // 0x000d

    public string? GetFocusModeDescription()
    {
        if (!Directory.TryGetInt32(TagFocusMode, out var value))
            return null;

        // Asahi models use a much simpler set of focus modes
        var asahi = Directory.Make is { } make && make.StartsWith("Asahi", StringComparison.Ordinal);
        return Describe(value, asahi ? _asahiFocusModes : _focusModes, !asahi);
    }

    // 0x000e

    public string? GetAFPointSelectedDescription()
    {
        Dictionary<int, string> points, modes;
        if (ModelMatches(@"(K-1|645Z)\b"))
        {
            points = _afPointSelectedK1;
            modes = _afAreaModesK1;
        }
        else if (ModelMatches(@"(K-3|KP)\b"))
        {
            points = _afPointSelectedK3;
            modes = _afAreaModesK3;
        }
        else
        {
            points = _afPointSelectedOther;
            modes = _afAreaModesOther;
        }

        return DescribeList(TagAFPointSelected, false, points, modes);
    }

    // 0x000f

    public string? GetAFPointsInFocusDescription()
    {
        if (!Directory.TryGetInt32(TagAFPointsInFocus, out var value))
            return null;

        if (ModelMatches(@"K-(3|S1|S2)\b"))
            return PentaxBinary.DescribeBitmask(value, "(none)", _afPointsInFocusK3);

        return Describe(value, _afPointsInFocusOther, true);
    }

    // 0x0033

    public string? GetPictureMode2Description()
    {
        if (GetValues(TagPictureMode2) is not { } values)
            return null;

        // The first two values together select the mode and the third the exposure step size
        var mode = values.Length >= 2
            ? _pictureModes2.TryGetValue(values[0] * 256 + values[1], out var text)
                ? text
                : FormattableString.Invariant($"Unknown ({values[0]} {values[1]})")
            : FormattableString.Invariant($"Unknown ({values[0]})");

        return values.Length >= 3
            ? mode + ", " + Describe(values[2], _evSteps, false)
            : mode;
    }

    // 0x0034

    public string? GetDriveModeDescription() => DescribeList(TagDriveMode, false, _driveModes, _driveModes2, _driveModes3, _driveModes4);

    // 0x003c

    public string? GetAFPointsInFocus2Description()
    {
        // Only the lowest eleven bits are understood
        return Directory.TryGetInt32(TagAFPointsInFocus2, out var value)
            ? PentaxBinary.DescribeBitmask(value & 0x7ff, "(none)", _afPointsInFocusIstD)
            : null;
    }

    private static Dictionary<int, string> FromList(int firstKey, params string[] names)
    {
        var table = new Dictionary<int, string>();
        for (var i = 0; i < names.Length; i++)
            table[firstKey + i] = names[i];
        return table;
    }

    private static Dictionary<int, string> WithZones(Dictionary<int, string> table, int firstZoneKey, params string[] names)
    {
        for (var i = 0; i < names.Length; i++)
            table[firstZoneKey + i] = "Zone Select " + names[i];
        return table;
    }

    private static Dictionary<int, string> AfPointSpecials(bool auto2)
    {
        var table = new Dictionary<int, string>
        {
            [0xffff] = "Auto",
            [0xfffe] = "Fixed Center",
            [0xfffd] = "Automatic Tracking AF",
            [0xfffc] = "Face Detect AF",
            [0xfffb] = "AF Select",
            [0] = "None",
        };
        if (auto2)
            table[0xfffa] = "Auto 2";
        return table;
    }

    private static Dictionary<int, string> Merge(Dictionary<int, string> target, Dictionary<int, string> source)
    {
        foreach (var pair in source)
            target[pair.Key] = pair.Value;
        return target;
    }

    // The 27 point layout of the K-3 and its relatives, row by row
    private static readonly string[] _k3PointNames =
    [
        "Top-left", "Top Near-left", "Top", "Top Near-right", "Top-right",
        "Upper-left", "Upper Near-left", "Upper-middle", "Upper Near-right", "Upper-right",
        "Far Left", "Left", "Near-left", "Center", "Near-right", "Right", "Far Right",
        "Lower-left", "Lower Near-left", "Lower-middle", "Lower Near-right", "Lower-right",
        "Bottom-left", "Bottom Near-left", "Bottom", "Bottom Near-right", "Bottom-right",
    ];

    private static readonly Dictionary<int, string> _pictureModes = new()
    {
        [0] = "Program", [1] = "Shutter Speed Priority", [2] = "Program AE", [3] = "Manual",
        [5] = "Portrait", [6] = "Landscape", [8] = "Sport", [9] = "Night Scene", [11] = "Soft",
        [12] = "Surf & Snow", [13] = "Candlelight", [14] = "Autumn", [15] = "Macro", [17] = "Fireworks",
        [18] = "Text", [19] = "Panorama", [20] = "3-D", [21] = "Black & White", [22] = "Sepia",
        [23] = "Red", [24] = "Pink", [25] = "Purple", [26] = "Blue", [27] = "Green", [28] = "Yellow",
        [30] = "Self Portrait", [31] = "Illustrations", [33] = "Digital Filter", [35] = "Night Scene Portrait",
        [37] = "Museum", [38] = "Food", [39] = "Underwater", [40] = "Green Mode", [49] = "Light Pet",
        [50] = "Dark Pet", [51] = "Medium Pet", [53] = "Underwater", [54] = "Candlelight",
        [55] = "Natural Skin Tone", [56] = "Synchro Sound Record", [58] = "Frame Composite", [59] = "Report",
        [60] = "Kids", [61] = "Blur Reduction", [63] = "Panorama 2", [65] = "Half-length Portrait",
        [66] = "Portrait 2", [74] = "Digital Microscope", [75] = "Blue Sky", [80] = "Miniature",
        [81] = "HDR", [83] = "Fisheye", [85] = "Digital Filter 4", [221] = "P", [255] = "PICT",
    };

    private static readonly Dictionary<int, string> _optio555PictureModes = new()
    {
        [0] = "Av", [1] = "M", [2] = "Tv", [3] = "USER",
    };

    private static readonly Dictionary<int, string> _flashModes = new()
    {
        [0x000] = "Auto, Did not fire", [0x001] = "Off, Did not fire", [0x002] = "On, Did not fire",
        [0x003] = "Auto, Did not fire, Red-eye reduction", [0x005] = "On, Did not fire, Wireless (Master)",
        [0x100] = "Auto, Fired", [0x102] = "On, Fired", [0x103] = "Auto, Fired, Red-eye reduction",
        [0x104] = "On, Red-eye reduction", [0x105] = "On, Wireless (Master)", [0x106] = "On, Wireless (Control)",
        [0x108] = "On, Soft", [0x109] = "On, Slow-sync", [0x10a] = "On, Slow-sync, Red-eye reduction",
        [0x10b] = "On, Trailing-curtain Sync",
    };

    private static readonly Dictionary<int, string> _flashModes2 = new()
    {
        [0x000] = "n/a - Off-Auto-Aperture", [0x03f] = "Internal", [0x100] = "External, Auto",
        [0x23f] = "External, Flash Problem", [0x300] = "External, Manual", [0x304] = "External, P-TTL Auto",
        [0x305] = "External, Contrast-control Sync", [0x306] = "External, High-speed Sync",
        [0x30c] = "External, Wireless", [0x30d] = "External, Wireless, High-speed Sync",
    };

    private static readonly Dictionary<int, string> _focusModes = new()
    {
        [0x00] = "Normal", [0x01] = "Macro", [0x02] = "Infinity", [0x03] = "Manual", [0x04] = "Super Macro",
        [0x05] = "Pan Focus", [0x06] = "Auto-area", [0x07] = "Zone Select", [0x08] = "Select", [0x09] = "Pinpoint",
        [0x0a] = "Tracking", [0x0b] = "Continuous", [0x0c] = "Snap", [0x10] = "AF-S (Focus-priority)",
        [0x11] = "AF-C (Focus-priority)", [0x12] = "AF-A (Focus-priority)",
        [0x20] = "Contrast-detect (Focus-priority)", [0x21] = "Tracking Contrast-detect (Focus-priority)",
        [0x110] = "AF-S (Release-priority)", [0x111] = "AF-C (Release-priority)", [0x112] = "AF-A (Release-priority)",
        [0x120] = "Contrast-detect (Release-priority)", [0x8003] = "Manual (Macro)", [0x8006] = "Auto-area (Macro)",
        [0x8007] = "Zone Select (Macro)", [0x8008] = "Select (Macro)", [0x8009] = "Pinpoint (Macro)",
        [0x800a] = "Tracking (Macro)", [0x800b] = "Continuous (Macro)",
    };

    private static readonly Dictionary<int, string> _asahiFocusModes = new()
    {
        [0] = "Normal", [1] = "Macro (1)", [2] = "Macro (2)", [3] = "Infinity",
    };

    private static readonly Dictionary<int, string> _afPointSelectedK1 = WithZones(WithZones(WithZones(
        Merge(AfPointSpecials(false), FromList(1,
            "Top-left", "Top Near-left", "Top", "Top Near-right", "Top-right",
            "Upper Far-left", "Upper-left", "Upper Near-left", "Upper-middle", "Upper Near-right", "Upper-right", "Upper Far-right",
            "Far Far Left", "Far Left", "Left", "Near-left", "Center", "Near-right", "Right", "Far Right", "Far Far Right",
            "Lower Far-left", "Lower-left", "Lower Near-left", "Lower-middle", "Lower Near-right", "Lower-right", "Lower Far-right",
            "Bottom-left", "Bottom Near-left", "Bottom", "Bottom Near-right", "Bottom-right")),
        263, "Upper-left", "Upper Near-left", "Upper Middle", "Upper Near-right", "Upper-right"),
        270, "Far Left", "Left", "Near-left", "Center", "Near-right", "Right", "Far Right"),
        279, "Lower-left", "Lower Near-left", "Lower-middle", "Lower Near-right", "Lower-right");

    private static readonly Dictionary<int, string> _afAreaModesK1 = new()
    {
        [0] = "Single Point", [1] = "Expanded Area 9-point (S)", [3] = "Expanded Area 25-point (M)", [5] = "Expanded Area 33-point (L)",
    };

    private static readonly Dictionary<int, string> _afPointSelectedK3 = WithZones(
        Merge(AfPointSpecials(false), FromList(1, _k3PointNames)), 257, _k3PointNames);

    private static readonly Dictionary<int, string> _afAreaModesK3 = new()
    {
        [0] = "Single Point", [1] = "Expanded Area 9-point (S)", [3] = "Expanded Area 25-point (M)", [5] = "Expanded Area 27-point (L)",
    };

    private static readonly Dictionary<int, string> _afPointSelectedOther = Merge(AfPointSpecials(true), FromList(1,
        "Upper-left", "Top", "Upper-right", "Left", "Mid-left", "Center", "Mid-right", "Right", "Lower-left", "Bottom", "Lower-right"));

    private static readonly Dictionary<int, string> _afAreaModesOther = new()
    {
        [0] = "Single Point", [1] = "Expanded Area",
    };

    private static readonly Dictionary<int, string> _afPointsInFocusOther = new()
    {
        [0xffff] = "None", [0] = "Fixed Center or Multiple", [1] = "Top-left", [2] = "Top-center", [3] = "Top-right",
        [4] = "Left", [5] = "Center", [6] = "Right", [7] = "Bottom-left", [8] = "Bottom-center", [9] = "Bottom-right",
    };

    private static readonly Dictionary<int, string> _afPointsInFocusK3 = FromList(0, _k3PointNames);

    private static readonly Dictionary<int, string> _afPointsInFocusIstD = FromList(0,
        "Upper-left", "Top", "Upper-right", "Left", "Mid-left", "Center", "Mid-right", "Right", "Lower-left", "Bottom", "Lower-right");

    private static readonly Dictionary<int, string> _evSteps = new()
    {
        [0] = "1/2 EV steps", [1] = "1/3 EV steps",
    };

    // Keys are the first value times 256 plus the second
    private static readonly Dictionary<int, string> _pictureModes2 = BuildPictureModes2();

    private static Dictionary<int, string> BuildPictureModes2()
    {
        var table = new Dictionary<int, string>();
        void Add(int a, int b, string name) => table[a * 256 + b] = name;

        string[] first =
        [
            "Program", "Hi-speed Program", "DOF Program", "MTF Program", "Standard", "Portrait", "Landscape", "Macro",
            "Sport", "Night Scene Portrait", "No Flash", "Night Scene", "Surf & Snow", "Text", "Sunset", "Kids", "Pet",
            "Candlelight", "Museum", "Food", "Stage Lighting", "Night Snap",
        ];
        for (var i = 0; i < first.Length; i++)
            Add(0, i, first[i]);
        Add(0, 23, "Blue Sky"); Add(0, 24, "Sunset"); Add(0, 26, "Night Scene HDR"); Add(0, 27, "HDR");
        Add(0, 28, "Quick Macro"); Add(0, 29, "Forest"); Add(0, 30, "Backlight Silhouette");
        Add(0, 31, "Max. Aperture Priority"); Add(0, 32, "DOF");
        Add(1, 4, "Auto PICT (Standard)"); Add(1, 5, "Auto PICT (Portrait)"); Add(1, 6, "Auto PICT (Landscape)");
        Add(1, 7, "Auto PICT (Macro)"); Add(1, 8, "Auto PICT (Sport)");
        Add(2, 0, "Program (HyP)"); Add(2, 1, "Hi-speed Program (HyP)"); Add(2, 2, "DOF Program (HyP)");
        Add(2, 3, "MTF Program (HyP)"); Add(2, 22, "Shallow DOF (HyP)");
        Add(3, 0, "Green Mode");
        Add(4, 0, "Shutter Speed Priority"); Add(4, 2, "Shutter Speed Priority 2"); Add(4, 31, "Shutter Speed Priority 31");
        Add(5, 0, "Aperture Priority"); Add(5, 2, "Aperture Priority 2"); Add(5, 31, "Aperture Priority 31");
        Add(6, 0, "Program Tv Shift"); Add(7, 0, "Program Av Shift"); Add(8, 0, "Manual"); Add(9, 0, "Bulb");
        Add(10, 0, "Aperture Priority, Off-Auto-Aperture"); Add(11, 0, "Manual, Off-Auto-Aperture");
        Add(12, 0, "Bulb, Off-Auto-Aperture"); Add(19, 0, "Astrotracer");
        Add(13, 0, "Shutter & Aperture Priority AE"); Add(14, 0, "Shutter Priority AE"); Add(15, 0, "Sensitivity Priority AE");
        Add(16, 0, "Flash X-Sync Speed AE"); Add(17, 0, "Flash X-Sync Speed");
        Add(18, 0, "Auto Program (Normal)"); Add(18, 1, "Auto Program (Hi-speed)"); Add(18, 2, "Auto Program (DOF)");
        Add(18, 3, "Auto Program (MTF)"); Add(18, 22, "Auto Program (Shallow DOF)");
        Add(20, 22, "Blur Control");
        Add(24, 0, "Aperture Priority (Adv.Hyp)"); Add(25, 0, "Manual Exposure (Adv.Hyp)");
        Add(26, 0, "Shutter and Aperture Priority (TAv)");
        Add(249, 0, "Movie (TAv)"); Add(250, 0, "Movie (TAv, Auto Aperture)"); Add(251, 0, "Movie (Manual)");
        Add(252, 0, "Movie (Manual, Auto Aperture)"); Add(253, 0, "Movie (Av)"); Add(254, 0, "Movie (Av, Auto Aperture)");
        Add(255, 0, "Movie (P, Auto Aperture)"); Add(255, 4, "Video (4)");
        return table;
    }

    private static readonly Dictionary<int, string> _driveModes = new()
    {
        [0] = "Single-frame", [1] = "Continuous", [2] = "Continuous (Lo)", [3] = "Burst",
        [4] = "Continuous (Medium)", [5] = "Continuous (Low)", [255] = "Video",
    };

    private static readonly Dictionary<int, string> _driveModes2 = new()
    {
        [0] = "No Timer", [1] = "Self-timer (12 s)", [2] = "Self-timer (2 s)", [15] = "Video",
        [16] = "Mirror Lock-up", [255] = "n/a",
    };

    private static readonly Dictionary<int, string> _driveModes3 = new()
    {
        [0] = "Shutter Button", [1] = "Remote Control (3 s delay)", [2] = "Remote Control", [4] = "Remote Continuous Shooting",
    };

    private static readonly Dictionary<int, string> _driveModes4 = new()
    {
        [0x00] = "Single Exposure", [0x01] = "Multiple Exposure", [0x02] = "Composite Average",
        [0x03] = "Composite Additive", [0x04] = "Composite Bright", [0x08] = "Interval Shooting",
        [0x0a] = "Interval Composite Average", [0x0b] = "Interval Composite Additive",
        [0x0c] = "Interval Composite Bright", [0x0f] = "Interval Movie", [0x10] = "HDR",
        [0x20] = "HDR Strong 1", [0x30] = "HDR Strong 2", [0x40] = "HDR Strong 3", [0x50] = "HDR Manual",
        [0xe0] = "HDR Auto", [0xff] = "Video",
    };
}
