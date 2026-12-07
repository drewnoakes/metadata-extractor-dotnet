// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using System.Globalization;
using static MetadataExtractor.Formats.Exif.Makernotes.PentaxBinary;

namespace MetadataExtractor.Formats.Exif.Makernotes;

// More binary blocks of the Pentax maker note. Their values are the raw ones; the descriptors convert them.
// https://exiftool.org/TagNames/Pentax.html

/// <summary>Shake reduction information (tag 0x005C) of a Pentax maker note.</summary>
public sealed class PentaxSRInfoDirectory : Directory
{
    public const int TagSRResult = 0;
    public const int TagShakeReduction = 1;
    public const int TagSRHalfPressTime = 2;
    public const int TagSRFocalLength = 3;

    private static readonly Dictionary<int, string> _tagNameMap = new()
    {
        { TagSRResult, "SR Result" },
        { TagShakeReduction, "Shake Reduction" },
        { TagSRHalfPressTime, "SR Half Press Time" },
        { TagSRFocalLength, "SR Focal Length" },
    };

    public PentaxSRInfoDirectory() : base(_tagNameMap)
    {
        SetDescriptor(new PentaxSRInfoDescriptor(this));
    }

    public override string Name => "Pentax SR Info";

    /// <summary>The four byte layout of most cameras, rather than the two byte one of the K-3.</summary>
    internal bool IsFourByteLayout { get; private set; }

    internal static PentaxSRInfoDirectory FromReader(IndexedReader reader, int offset, int byteCount)
    {
        var directory = new PentaxSRInfoDirectory { IsFourByteLayout = byteCount == 4 };

        for (var i = 0; i < Math.Min(byteCount, directory.IsFourByteLayout ? 4 : 2); i++)
            directory.Set(i, (int)reader.GetByte(offset + i));

        return directory;
    }
}

public sealed class PentaxSRInfoDescriptor(PentaxSRInfoDirectory directory)
    : TagDescriptor<PentaxSRInfoDirectory>(directory)
{
    private static readonly Dictionary<int, string> _srResultBits = new()
    {
        { 0, "Stabilized" },
        { 6, "Not ready" },
    };

    private static readonly Dictionary<int, string> _shakeReduction = new()
    {
        { 0, "Off" },
        { 1, "On" },
        { 4, "Off (4)" },
        { 5, "On but Disabled" },
        { 6, "On (Video)" },
        { 7, "On (7)" },
        { 15, "On (15)" },
        { 39, "On (mode 2)" },
        { 135, "On (135)" },
        { 167, "On (mode 1)" },
    };

    private static readonly Dictionary<int, string> _shakeReductionK3 = new()
    {
        { 0, "Off" },
        { 1, "On" },
        { 4, "Off (AA simulation off)" },
        { 5, "On but Disabled" },
        { 6, "On (Video)" },
        { 7, "On (AA simulation off)" },
        { 8, "Off (AA simulation type 1) (8)" },
        { 12, "Off (AA simulation type 1)" },
        { 15, "On (AA simulation type 1)" },
        { 16, "Off (AA simulation type 2) (16)" },
        { 20, "Off (AA simulation type 2)" },
        { 23, "On (AA simulation type 2)" },
    };

    public override string? GetDescription(int tagType)
    {
        return tagType switch
        {
            PentaxSRInfoDirectory.TagSRResult => GetSRResultDescription(),
            PentaxSRInfoDirectory.TagShakeReduction => GetShakeReductionDescription(),
            PentaxSRInfoDirectory.TagSRHalfPressTime => GetSRHalfPressTimeDescription(),
            PentaxSRInfoDirectory.TagSRFocalLength => GetSRFocalLengthDescription(),
            _ => base.GetDescription(tagType),
        };
    }

    public string? GetSRResultDescription()
    {
        // The meaning of the bits is not known for the two byte layout
        return Directory.IsFourByteLayout
            ? Bitmask(Directory, PentaxSRInfoDirectory.TagSRResult, "Not stabilized", _srResultBits)
            : null;
    }

    public string? GetShakeReductionDescription()
    {
        return Lookup(Directory, PentaxSRInfoDirectory.TagShakeReduction, Directory.IsFourByteLayout ? _shakeReduction : _shakeReductionK3);
    }

    public string? GetSRHalfPressTimeDescription()
    {
        // The time from half pressing the shutter button to the release, in 1/60 s
        if (!Directory.TryGetInt32(PentaxSRInfoDirectory.TagSRHalfPressTime, out var value))
            return null;

        var seconds = value / 60.0;
        return seconds.ToString("0.00", CultureInfo.InvariantCulture) + " s" + (seconds > 254.5 / 60 ? " or longer" : "");
    }

    public string? GetSRFocalLengthDescription()
    {
        return Directory.TryGetInt32(PentaxSRInfoDirectory.TagSRFocalLength, out var value)
            ? FormatNumber((value & 0x01) != 0 ? value * 4 : value / 2.0) + " mm"
            : null;
    }
}

/// <summary>Auto focus information (tag 0x021F) of a Pentax maker note.</summary>
/// <remarks>Only the values that are known to be valid for the model are read.</remarks>
public sealed class PentaxAFInfoDirectory : Directory
{
    public const int TagAFPredictor = 0;
    public const int TagAFDefocus = 1;
    public const int TagAFIntegrationTime = 2;
    public const int TagAFPointsInFocus = 3;
    public const int TagLiveView = 4;
    public const int TagAFHold = 5;
    public const int TagFirstFrameActionInAFC = 6;
    public const int TagActionInAFCCont = 7;
    public const int TagAFCHold = 8;
    public const int TagAFCPointTracking = 9;
    public const int TagAFCSensitivity = 10;
    public const int TagSubjectRecognition = 11;

    /// <summary>The values related to each AF point of the K-3 Mark III, 69 signed numbers. Not well understood.</summary>
    public const int TagAFPointValues = 12;

    /// <summary>The selected AF points of the K-3 Mark III, one byte for each of the 101 points of the grid.</summary>
    public const int TagAFPointsSelected = 13;

    /// <summary>One byte for each of the 101 AF points of the K-3 Mark III. Not well understood.</summary>
    public const int TagAFPointsUnknown = 14;

    private static readonly Dictionary<int, string> _tagNameMap = new()
    {
        { TagAFPointValues, "AF Point Values" },
        { TagAFPointsSelected, "AF Points Selected" },
        { TagAFPointsUnknown, "AF Points Unknown" },
        { TagAFPredictor, "AF Predictor" },
        { TagAFDefocus, "AF Defocus" },
        { TagAFIntegrationTime, "AF Integration Time" },
        { TagAFPointsInFocus, "AF Points In Focus" },
        { TagLiveView, "Live View" },
        { TagAFHold, "AF Hold" },
        { TagFirstFrameActionInAFC, "First Frame Action In AFC" },
        { TagActionInAFCCont, "Action In AFC Cont" },
        { TagAFCHold, "AFC Hold" },
        { TagAFCPointTracking, "AFC Point Tracking" },
        { TagAFCSensitivity, "AFC Sensitivity" },
        { TagSubjectRecognition, "Subject Recognition" },
    };

    public PentaxAFInfoDirectory() : base(_tagNameMap)
    {
        SetDescriptor(new PentaxAFInfoDescriptor(this));
    }

    public override string Name => "Pentax AF Info";

    internal static PentaxAFInfoDirectory FromReader(IndexedReader reader, int offset, int byteCount, string? model)
    {
        var directory = new PentaxAFInfoDirectory();

        void SetByte(int tag, int index, int mask = 0xff)
        {
            if (index < byteCount)
                directory.Set(tag, Masked(reader.GetByte(offset + index), mask));
        }

        var isK3III = ModelMatches(model, "K-3 Mark III");

        // The values are stored in big endian order
        if (byteCount >= 6)
            directory.Set(TagAFPredictor, ReadInt16Be(reader, offset + 4));

        SetByte(TagAFDefocus, 6);
        SetByte(TagAFIntegrationTime, 7);

        if (!ModelMatches(model, @"(K-(1|3|70|S1|S2)|KF|KP)\b"))
            SetByte(TagAFPointsInFocus, 0x0b);

        if (isK3III)
        {
            // 69 signed values that are stored in little endian order
            if (0x14 + 69 * 2 <= byteCount)
            {
                var values = new int[69];
                for (var i = 0; i < values.Length; i++)
                    values[i] = (short)(reader.GetByte(offset + 0x14 + i * 2) | (reader.GetByte(offset + 0x14 + i * 2 + 1) << 8));

                directory.Set(TagAFPointValues, values);
            }

            if (0x12a + 101 <= byteCount)
                directory.Set(TagAFPointsSelected, reader.GetBytes(offset + 0x12a, 101));

            if (0x18f + 101 <= byteCount)
                directory.Set(TagAFPointsUnknown, reader.GetBytes(offset + 0x18f, 101));

            SetByte(TagLiveView, 0x1fa);
            SetByte(TagFirstFrameActionInAFC, 0x21f);
            SetByte(TagActionInAFCCont, 0x220);
            SetByte(TagAFCHold, 545, 0x03);
            SetByte(TagAFCPointTracking, 545, 0x0c);
            SetByte(TagAFCSensitivity, 545, 0x70);
            SetByte(TagSubjectRecognition, 0x960);
        }

        if (model == "PENTAX K-3 II")
            SetByte(TagAFHold, 0x1fd);

        return directory;
    }
}

public sealed class PentaxAFInfoDescriptor(PentaxAFInfoDirectory directory)
    : TagDescriptor<PentaxAFInfoDirectory>(directory)
{
    private static readonly Dictionary<int, string> _afPointsInFocus = new()
    {
        { 0, "None" },
        { 1, "Lower-left, Bottom" },
        { 2, "Bottom" },
        { 3, "Lower-right, Bottom" },
        { 4, "Mid-left, Center" },
        { 5, "Center (horizontal)" },
        { 6, "Mid-right, Center" },
        { 7, "Upper-left, Top" },
        { 8, "Top" },
        { 9, "Upper-right, Top" },
        { 10, "Right" },
        { 11, "Lower-left, Mid-left" },
        { 12, "Upper-left, Mid-left" },
        { 13, "Bottom, Center" },
        { 14, "Top, Center" },
        { 15, "Lower-right, Mid-right" },
        { 16, "Upper-right, Mid-right" },
        { 17, "Left" },
        { 18, "Mid-left" },
        { 19, "Center (vertical)" },
        { 20, "Mid-right" },
    };

    private static readonly Dictionary<int, string> _afHold = new()
    {
        { 0, "Off" },
        { 1, "Short" },
        { 2, "Medium" },
        { 3, "Long" },
    };

    private static readonly Dictionary<int, string> _firstFrameActionInAFC = new()
    {
        { 0, "Auto" },
        { 1, "Release Priority" },
        { 2, "Focus Priority" },
    };

    private static readonly Dictionary<int, string> _actionInAFCCont = new()
    {
        { 0, "Auto" },
        { 1, "Focus Priority" },
        { 2, "FPS Priority" },
    };

    private static readonly Dictionary<int, string> _afcHold = new()
    {
        { 0, "Low" },
        { 1, "Medium" },
        { 2, "High" },
        { 3, "Off" },
    };

    private static readonly Dictionary<int, string> _afcPointTracking = new()
    {
        { 0, "Type 1" },
        { 1, "Type 2" },
        { 2, "Type 3" },
    };

    public override string? GetDescription(int tagType)
    {
        return tagType switch
        {
            PentaxAFInfoDirectory.TagAFIntegrationTime => GetAFIntegrationTimeDescription(),
            PentaxAFInfoDirectory.TagAFPointsInFocus => Lookup(Directory, tagType, _afPointsInFocus),
            PentaxAFInfoDirectory.TagLiveView => GetIndexedDescription(tagType, "Off", "On"),
            PentaxAFInfoDirectory.TagAFHold => Lookup(Directory, tagType, _afHold),
            PentaxAFInfoDirectory.TagFirstFrameActionInAFC => Lookup(Directory, tagType, _firstFrameActionInAFC),
            PentaxAFInfoDirectory.TagActionInAFCCont => Lookup(Directory, tagType, _actionInAFCCont),
            PentaxAFInfoDirectory.TagAFCHold => Lookup(Directory, tagType, _afcHold),
            PentaxAFInfoDirectory.TagAFCPointTracking => Lookup(Directory, tagType, _afcPointTracking),
            PentaxAFInfoDirectory.TagAFCSensitivity => GetAFCSensitivityDescription(),
            PentaxAFInfoDirectory.TagSubjectRecognition => GetIndexedDescription(tagType, "Off", "On"),
            PentaxAFInfoDirectory.TagAFPointValues => GetAFPointValuesDescription(),
            PentaxAFInfoDirectory.TagAFPointsSelected or PentaxAFInfoDirectory.TagAFPointsUnknown => GetAFPointNamesDescription(tagType),
            _ => base.GetDescription(tagType),
        };
    }

    /// <summary>
    /// The AF points of the K-3 Mark III: 41 selectable points of the 101 in a grid of 13 columns (A to M) and 9 rows, in
    /// the order of the data. The centre point is G5.
    /// </summary>
    private static readonly string[] _k3IIIAfPoints = (
        "C1 E1 G1 I1 K1 C3 E3 G3 I3 K3 C5 E5 G5 I5 K5 C7 E7 G7 I7 K7 C9 E9 G9 I9 K9 A5 M5 B3 "
        + "L3 B5 L5 B7 L7 B1 L1 B9 L9 A3 M3 A7 M7 D1 F1 H1 J1 D3 F3 H3 J3 D5 F5 H5 J5 D7 "
        + "F7 H7 J7 D9 F9 H9 J9 C2 E2 G2 I2 K2 C4 E4 G4 I4 K4 C6 E6 G6 I6 K6 C8 E8 G8 I8 "
        + "K8 B2 L2 B4 L4 B6 L6 B8 L8 A1 M1 A2 M2 A4 M4 A6 M6 A8 M8 A9 M9").Split(' ');

    private static string PointName(int index) => index >= 0 && index < _k3IIIAfPoints.Length ? _k3IIIAfPoints[index] : $"Unknown({index})";

    public string? GetAFPointNamesDescription(int tagType)
    {
        if (Directory.GetByteArray(tagType) is not { } bytes)
            return null;

        var points = new List<string>();
        for (var i = 0; i < bytes.Length; i++)
        {
            if (bytes[i] != 0)
                points.Add(PointName(i));
        }

        points.Sort(StringComparer.Ordinal);
        return points.Count == 0 ? "(none)" : string.Join(",", points);
    }

    /// <summary>Lists the points with a value. The second value of a point is stored 28 places later.</summary>
    public string? GetAFPointValuesDescription()
    {
        if (Directory.GetInt32Array(PentaxAFInfoDirectory.TagAFPointValues) is not { } values)
            return null;

        var used = new bool[values.Length];
        var result = new List<string>();
        for (var i = 0; i < values.Length; i++)
        {
            if (values[i] == 0 || used[i])
                continue;

            var text = FormattableString.Invariant($"{PointName(i)}={values[i]}");
            if (i + 28 < values.Length && values[i + 28] != 0)
            {
                text += FormattableString.Invariant($"/{values[i + 28]}");
                used[i + 28] = true;
            }

            result.Add(text);
        }

        result.Sort(StringComparer.Ordinal);
        return result.Count == 0 ? "(none)" : string.Join(",", result);
    }

    public string? GetAFIntegrationTimeDescription()
    {
        // The effective exposure time of the AF sensors in steps of 2 ms
        return Directory.TryGetInt32(PentaxAFInfoDirectory.TagAFIntegrationTime, out var value)
            ? FormattableString.Invariant($"{value * 2} ms")
            : null;
    }

    public string? GetAFCSensitivityDescription()
    {
        return Directory.TryGetInt32(PentaxAFInfoDirectory.TagAFCSensitivity, out var value)
            ? (5 - value).ToString(CultureInfo.InvariantCulture)
            : null;
    }
}

/// <summary>White balance gains as a function of the colour temperature (tag 0x0221) of a Pentax maker note.</summary>
public sealed class PentaxKelvinWBDirectory : Directory
{
    /// <summary>The tag of the daylight entry. The entries 1 to 16 follow it.</summary>
    public const int TagKelvinWBDaylight = 0;

    private static readonly Dictionary<int, string> _tagNameMap = CreateTagNameMap();

    private static Dictionary<int, string> CreateTagNameMap()
    {
        var map = new Dictionary<int, string> { { TagKelvinWBDaylight, "Kelvin WB Daylight" } };
        for (var i = 1; i <= 16; i++)
            map[i] = FormattableString.Invariant($"Kelvin WB {i:00}");

        return map;
    }

    public PentaxKelvinWBDirectory() : base(_tagNameMap)
    {
        SetDescriptor(new PentaxKelvinWBDescriptor(this));
    }

    public override string Name => "Pentax Kelvin WB";

    internal static PentaxKelvinWBDirectory FromReader(IndexedReader reader, int offset, int byteCount)
    {
        var directory = new PentaxKelvinWBDirectory();

        // Entries of four 16 bit values, after a 16 bit header
        for (var i = 0; i <= 16 && 2 + (i + 1) * 8 <= byteCount; i++)
        {
            var index = offset + 2 + i * 8;
            directory.Set(i, new[] { (int)reader.GetUInt16(index), reader.GetUInt16(index + 2), reader.GetUInt16(index + 4), reader.GetUInt16(index + 6) });
        }

        return directory;
    }
}

public sealed class PentaxKelvinWBDescriptor(PentaxKelvinWBDirectory directory)
    : TagDescriptor<PentaxKelvinWBDirectory>(directory)
{
    public override string? GetDescription(int tagType)
    {
        // The colour temperature, a shift and the blue and red gains
        if (Directory.GetInt32Array(tagType) is not { Length: 4 } v)
            return base.GetDescription(tagType);

        return FormattableString.Invariant($"{53190 - v[0]} {v[1]} {FormatNumber(v[2] / 8192.0)} {FormatNumber(v[3] / 8192.0)}");
    }
}

/// <summary>White balance shift information (tag 0x0222) of a Pentax maker note.</summary>
public sealed class PentaxColorInfoDirectory : Directory
{
    /// <summary>A positive value is a shift toward blue.</summary>
    public const int TagWBShiftAB = 0;

    /// <summary>A positive value is a shift toward green.</summary>
    public const int TagWBShiftGM = 1;

    private static readonly Dictionary<int, string> _tagNameMap = new()
    {
        { TagWBShiftAB, "WB Shift AB" },
        { TagWBShiftGM, "WB Shift GM" },
    };

    public PentaxColorInfoDirectory() : base(_tagNameMap)
    {
    }

    public override string Name => "Pentax Color Info";

    internal static PentaxColorInfoDirectory FromReader(IndexedReader reader, int offset, int byteCount)
    {
        var directory = new PentaxColorInfoDirectory();

        if (byteCount > 16)
            directory.Set(TagWBShiftAB, (int)reader.GetSByte(offset + 16));

        if (byteCount > 17)
            directory.Set(TagWBShiftGM, (int)reader.GetSByte(offset + 17));

        return directory;
    }
}

/// <summary>Step size information (tag 0x0224) of a Pentax maker note.</summary>
public sealed class PentaxEVStepInfoDirectory : Directory
{
    public const int TagEvSteps = 0;
    public const int TagSensitivitySteps = 1;
    public const int TagLiveView = 2;

    private static readonly Dictionary<int, string> _tagNameMap = new()
    {
        { TagEvSteps, "EV Steps" },
        { TagSensitivitySteps, "Sensitivity Steps" },
        { TagLiveView, "Live View" },
    };

    public PentaxEVStepInfoDirectory() : base(_tagNameMap)
    {
        SetDescriptor(new PentaxEVStepInfoDescriptor(this));
    }

    public override string Name => "Pentax EV Step Info";

    internal static PentaxEVStepInfoDirectory FromReader(IndexedReader reader, int offset, int byteCount)
    {
        var directory = new PentaxEVStepInfoDirectory();

        // The Q and Q10 write much larger blocks that are something else
        if (byteCount > 200)
            return directory;

        if (byteCount > 0)
            directory.Set(TagEvSteps, (int)reader.GetByte(offset));

        if (byteCount > 1)
            directory.Set(TagSensitivitySteps, (int)reader.GetByte(offset + 1));

        if (byteCount > 3)
            directory.Set(TagLiveView, (int)reader.GetByte(offset + 3));

        return directory;
    }
}

public sealed class PentaxEVStepInfoDescriptor(PentaxEVStepInfoDirectory directory)
    : TagDescriptor<PentaxEVStepInfoDirectory>(directory)
{
    public override string? GetDescription(int tagType)
    {
        return tagType switch
        {
            PentaxEVStepInfoDirectory.TagEvSteps => GetIndexedDescription(tagType, "1/2 EV Steps", "1/3 EV Steps"),
            PentaxEVStepInfoDirectory.TagSensitivitySteps => GetIndexedDescription(tagType, "1 EV Steps", "As EV Steps"),
            PentaxEVStepInfoDirectory.TagLiveView => GetIndexedDescription(tagType, "Off", "On"),
            _ => base.GetDescription(tagType),
        };
    }
}

/// <summary>Shot information (tag 0x0226) of a Pentax maker note.</summary>
public sealed class PentaxShotInfoDirectory : Directory
{
    public const int TagCameraOrientation = 0;

    private static readonly Dictionary<int, string> _tagNameMap = new()
    {
        { TagCameraOrientation, "Camera Orientation" },
    };

    public PentaxShotInfoDirectory() : base(_tagNameMap)
    {
        SetDescriptor(new PentaxShotInfoDescriptor(this));
    }

    public override string Name => "Pentax Shot Info";

    internal static PentaxShotInfoDirectory FromReader(IndexedReader reader, int offset, int byteCount, string? model)
    {
        var directory = new PentaxShotInfoDirectory();

        // Only known to be valid for the K-5, K-7, K-r and K-x
        if (byteCount > 1 && ModelMatches(model, @"K-(5|7|r|x)\b"))
            directory.Set(TagCameraOrientation, (int)reader.GetByte(offset + 1));

        return directory;
    }
}

public sealed class PentaxShotInfoDescriptor(PentaxShotInfoDirectory directory)
    : TagDescriptor<PentaxShotInfoDirectory>(directory)
{
    private static readonly Dictionary<int, string> _cameraOrientation = new()
    {
        { 0x10, "Horizontal (normal)" },
        { 0x20, "Rotate 180" },
        { 0x30, "Rotate 90 CW" },
        { 0x40, "Rotate 270 CW" },
        { 0x50, "Upwards" },
        { 0x60, "Downwards" },
    };

    public override string? GetDescription(int tagType)
    {
        return tagType switch
        {
            PentaxShotInfoDirectory.TagCameraOrientation => Lookup(Directory, tagType, _cameraOrientation),
            _ => base.GetDescription(tagType),
        };
    }
}

/// <summary>Electronic level information (tag 0x022B) of a Pentax maker note, decoded for the K-5 and similar models.</summary>
public sealed class PentaxLevelInfoDirectory : Directory
{
    public const int TagLevelOrientation = 0;
    public const int TagCompositionAdjust = 1;

    /// <summary>The clockwise rotation of the camera, in half degrees.</summary>
    public const int TagRollAngle = 2;

    /// <summary>The upward tilt of the camera, in half degrees.</summary>
    public const int TagPitchAngle = 3;

    public const int TagCompositionAdjustX = 4;
    public const int TagCompositionAdjustY = 5;
    public const int TagCompositionAdjustRotation = 6;

    private static readonly Dictionary<int, string> _tagNameMap = new()
    {
        { TagLevelOrientation, "Level Orientation" },
        { TagCompositionAdjust, "Composition Adjust" },
        { TagRollAngle, "Roll Angle" },
        { TagPitchAngle, "Pitch Angle" },
        { TagCompositionAdjustX, "Composition Adjust X" },
        { TagCompositionAdjustY, "Composition Adjust Y" },
        { TagCompositionAdjustRotation, "Composition Adjust Rotation" },
    };

    public PentaxLevelInfoDirectory() : base(_tagNameMap)
    {
        SetDescriptor(new PentaxLevelInfoDescriptor(this));
    }

    public override string Name => "Pentax Level Info";

    internal static PentaxLevelInfoDirectory FromReader(IndexedReader reader, int offset, int byteCount, string? model)
    {
        var directory = new PentaxLevelInfoDirectory();

        // The layout of the K-3 Mark III is different
        if (ModelMatches(model, "K-3 Mark III"))
            return directory;

        if (byteCount > 0)
        {
            directory.Set(TagLevelOrientation, Masked(reader.GetByte(offset), 0x0f));
            directory.Set(TagCompositionAdjust, Masked(reader.GetByte(offset), 0xf0));
        }

        if (byteCount > 1)
            directory.Set(TagRollAngle, (int)reader.GetSByte(offset + 1));

        if (byteCount > 2)
            directory.Set(TagPitchAngle, (int)reader.GetSByte(offset + 2));

        if (byteCount > 5)
            directory.Set(TagCompositionAdjustX, (int)reader.GetSByte(offset + 5));

        if (byteCount > 6)
            directory.Set(TagCompositionAdjustY, (int)reader.GetSByte(offset + 6));

        if (byteCount > 7)
            directory.Set(TagCompositionAdjustRotation, (int)reader.GetSByte(offset + 7));

        return directory;
    }
}

public sealed class PentaxLevelInfoDescriptor(PentaxLevelInfoDirectory directory)
    : TagDescriptor<PentaxLevelInfoDirectory>(directory)
{
    private static readonly Dictionary<int, string> _levelOrientation = new()
    {
        { 0, "n/a" },
        { 1, "Horizontal (normal)" },
        { 2, "Rotate 180" },
        { 3, "Rotate 90 CW" },
        { 4, "Rotate 270 CW" },
        { 9, "Horizontal; Off Level" },
        { 10, "Rotate 180; Off Level" },
        { 11, "Rotate 90 CW; Off Level" },
        { 12, "Rotate 270 CW; Off Level" },
        { 13, "Upwards" },
        { 14, "Downwards" },
    };

    private static readonly Dictionary<int, string> _compositionAdjust = new()
    {
        { 0, "Off" },
        { 2, "Composition Adjust" },
        { 10, "Composition Adjust + Horizon Correction" },
        { 12, "Horizon Correction" },
    };

    public override string? GetDescription(int tagType)
    {
        return tagType switch
        {
            PentaxLevelInfoDirectory.TagLevelOrientation => Lookup(Directory, tagType, _levelOrientation),
            PentaxLevelInfoDirectory.TagCompositionAdjust => Lookup(Directory, tagType, _compositionAdjust),
            PentaxLevelInfoDirectory.TagRollAngle or PentaxLevelInfoDirectory.TagPitchAngle or PentaxLevelInfoDirectory.TagCompositionAdjustRotation
                => GetHalfDegreesDescription(tagType),
            PentaxLevelInfoDirectory.TagCompositionAdjustX or PentaxLevelInfoDirectory.TagCompositionAdjustY => GetNegatedDescription(tagType),
            _ => base.GetDescription(tagType),
        };
    }

    public string? GetHalfDegreesDescription(int tagType)
    {
        // Converted to degrees of clockwise rotation, upward tilt, or steps clockwise
        return Directory.TryGetInt32(tagType, out var value) ? FormatNumber(-value / 2.0) : null;
    }

    public string? GetNegatedDescription(int tagType)
    {
        return Directory.TryGetInt32(tagType, out var value) ? (-value).ToString(CultureInfo.InvariantCulture) : null;
    }
}

/// <summary>White balance levels (tag 0x022D) of a Pentax maker note, as the red, green, green and blue levels.</summary>
public sealed class PentaxWBLevelsDirectory : Directory
{
    public const int TagWBRggbLevelsDaylight = 0;
    public const int TagWBRggbLevelsShade = 1;
    public const int TagWBRggbLevelsCloudy = 2;
    public const int TagWBRggbLevelsTungsten = 3;
    public const int TagWBRggbLevelsFluorescentD = 4;
    public const int TagWBRggbLevelsFluorescentN = 5;
    public const int TagWBRggbLevelsFluorescentW = 6;
    public const int TagWBRggbLevelsFlash = 7;
    public const int TagWBRggbLevelsFluorescentL = 8;
    public const int TagWBRggbLevelsUserSelected = 9;

    private static readonly Dictionary<int, string> _tagNameMap = new()
    {
        { TagWBRggbLevelsDaylight, "WB RGGB Levels Daylight" },
        { TagWBRggbLevelsShade, "WB RGGB Levels Shade" },
        { TagWBRggbLevelsCloudy, "WB RGGB Levels Cloudy" },
        { TagWBRggbLevelsTungsten, "WB RGGB Levels Tungsten" },
        { TagWBRggbLevelsFluorescentD, "WB RGGB Levels Fluorescent D" },
        { TagWBRggbLevelsFluorescentN, "WB RGGB Levels Fluorescent N" },
        { TagWBRggbLevelsFluorescentW, "WB RGGB Levels Fluorescent W" },
        { TagWBRggbLevelsFlash, "WB RGGB Levels Flash" },
        { TagWBRggbLevelsFluorescentL, "WB RGGB Levels Fluorescent L" },
        { TagWBRggbLevelsUserSelected, "WB RGGB Levels User-Selected" },
    };

    private static readonly int[] _offsets = [2, 11, 20, 29, 38, 47, 56, 65, 74, 92];

    public PentaxWBLevelsDirectory() : base(_tagNameMap)
    {
    }

    public override string Name => "Pentax WB Levels";

    internal static PentaxWBLevelsDirectory FromReader(IndexedReader reader, int offset, int byteCount)
    {
        var directory = new PentaxWBLevelsDirectory();

        // Only blocks of 100 bytes were seen
        if (byteCount != 100)
            return directory;

        for (var tag = 0; tag < _offsets.Length; tag++)
        {
            var index = offset + _offsets[tag];
            directory.Set(tag, new[] { (int)reader.GetUInt16(index), reader.GetUInt16(index + 2), reader.GetUInt16(index + 4), reader.GetUInt16(index + 6) });
        }

        return directory;
    }
}

/// <summary>More lens information (tag 0x0239) stored by the Pentax Q.</summary>
public sealed class PentaxLensInfoQDirectory : Directory
{
    public const int TagLensModel = 0;
    public const int TagLensInfo = 1;

    private static readonly Dictionary<int, string> _tagNameMap = new()
    {
        { TagLensModel, "Lens Model" },
        { TagLensInfo, "Lens Info" },
    };

    public PentaxLensInfoQDirectory() : base(_tagNameMap)
    {
    }

    public override string Name => "Pentax Lens Info Q";

    internal static PentaxLensInfoQDirectory FromReader(IndexedReader reader, int offset, int byteCount)
    {
        var directory = new PentaxLensInfoQDirectory();

        if (byteCount >= 0x0c + 30)
            directory.Set(TagLensModel, reader.GetNullTerminatedString(offset + 0x0c, 30));

        if (byteCount >= 0x2a + 20)
            directory.Set(TagLensInfo, reader.GetNullTerminatedString(offset + 0x2a, 20).Replace("mm", "mm "));

        return directory;
    }
}

/// <summary>Pixel shift information (tag 0x0243) stored by the K-3 II.</summary>
public sealed class PentaxPixelShiftInfoDirectory : Directory
{
    public const int TagPixelShiftResolution = 0;

    private static readonly Dictionary<int, string> _tagNameMap = new()
    {
        { TagPixelShiftResolution, "Pixel Shift Resolution" },
    };

    public PentaxPixelShiftInfoDirectory() : base(_tagNameMap)
    {
        SetDescriptor(new PentaxPixelShiftInfoDescriptor(this));
    }

    public override string Name => "Pentax Pixel Shift Info";

    internal static PentaxPixelShiftInfoDirectory FromReader(IndexedReader reader, int offset, int byteCount)
    {
        var directory = new PentaxPixelShiftInfoDirectory();

        if (byteCount > 0)
            directory.Set(TagPixelShiftResolution, (int)reader.GetByte(offset));

        return directory;
    }
}

public sealed class PentaxPixelShiftInfoDescriptor(PentaxPixelShiftInfoDirectory directory)
    : TagDescriptor<PentaxPixelShiftInfoDirectory>(directory)
{
    public override string? GetDescription(int tagType)
    {
        return tagType switch
        {
            PentaxPixelShiftInfoDirectory.TagPixelShiftResolution => GetIndexedDescription(tagType, "Off", "On"),
            _ => base.GetDescription(tagType),
        };
    }
}

/// <summary>Temperature readings (tag 0x03FF) of the K-01, K-3, K-30, K-5, K-50 and K-500.</summary>
public sealed class PentaxTempInfoDirectory : Directory
{
    public const int TagShotNumber = 0;

    /// <summary>In tenths of a degree Celsius.</summary>
    public const int TagSensorTemperature = 1;

    /// <summary>In tenths of a degree Celsius.</summary>
    public const int TagSensorTemperature2 = 2;

    /// <summary>In degrees Celsius.</summary>
    public const int TagCameraTemperature4 = 3;

    /// <summary>In degrees Celsius.</summary>
    public const int TagCameraTemperature5 = 4;

    private static readonly Dictionary<int, string> _tagNameMap = new()
    {
        { TagShotNumber, "Shot Number" },
        { TagSensorTemperature, "Sensor Temperature" },
        { TagSensorTemperature2, "Sensor Temperature 2" },
        { TagCameraTemperature4, "Camera Temperature 4" },
        { TagCameraTemperature5, "Camera Temperature 5" },
    };

    public PentaxTempInfoDirectory() : base(_tagNameMap)
    {
        SetDescriptor(new PentaxTempInfoDescriptor(this));
    }

    public override string Name => "Pentax Temp Info";

    internal static PentaxTempInfoDirectory? FromReader(IndexedReader reader, int offset, int byteCount, string? model)
    {
        if (!ModelMatches(model, @"K-(01|3|30|5|50|500)\b"))
            return null;

        var directory = new PentaxTempInfoDirectory();

        void SetInt16(int tag, int index)
        {
            if (index + 2 <= byteCount)
                directory.Set(tag, (int)reader.GetInt16(offset + index));
        }

        if (ModelMatches(model, "K-3 Mark III"))
        {
            // The shot number counts from zero
            if (byteCount > 0x0a)
                directory.Set(TagShotNumber, reader.GetByte(offset + 0x0a) + 1);

            SetInt16(TagSensorTemperature, 0x2a);
        }
        else
        {
            SetInt16(TagSensorTemperature, 0x0c);
            SetInt16(TagSensorTemperature2, 0x0e);
        }

        if (ModelMatches(model, @"K-5\b"))
        {
            SetInt16(TagCameraTemperature4, 0x14);
            SetInt16(TagCameraTemperature5, 0x16);
        }

        return directory;
    }
}

public sealed class PentaxTempInfoDescriptor(PentaxTempInfoDirectory directory)
    : TagDescriptor<PentaxTempInfoDirectory>(directory)
{
    public override string? GetDescription(int tagType)
    {
        return tagType switch
        {
            PentaxTempInfoDirectory.TagSensorTemperature or PentaxTempInfoDirectory.TagSensorTemperature2 => GetTenthsDescription(tagType),
            PentaxTempInfoDirectory.TagCameraTemperature4 or PentaxTempInfoDirectory.TagCameraTemperature5 => GetDegreesDescription(tagType),
            _ => base.GetDescription(tagType),
        };
    }

    public string? GetTenthsDescription(int tagType)
    {
        return Directory.TryGetInt32(tagType, out var value)
            ? (value / 10.0).ToString("0.0", CultureInfo.InvariantCulture) + " C"
            : null;
    }

    public string? GetDegreesDescription(int tagType)
    {
        return Directory.TryGetInt32(tagType, out var value) ? value.ToString(CultureInfo.InvariantCulture) + " C" : null;
    }
}
