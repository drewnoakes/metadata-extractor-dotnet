// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using System.Globalization;
using static MetadataExtractor.Formats.Exif.Makernotes.PentaxBinary;

namespace MetadataExtractor.Formats.Exif.Makernotes;

/// <summary>Centres of the detected faces (tag 0x0227) of a Pentax maker note, in the full sized image.</summary>
/// <remarks>https://exiftool.org/TagNames/Pentax.html#FacePos</remarks>
public sealed class PentaxFacePosDirectory : Directory
{
    /// <summary>The maximum number of faces.</summary>
    public const int MaxFaces = 32;

    private static readonly Dictionary<int, string> _tagNameMap = CreateTagNameMap();

    private static Dictionary<int, string> CreateTagNameMap()
    {
        var map = new Dictionary<int, string>();
        for (var face = 1; face <= MaxFaces; face++)
            map[face] = FormattableString.Invariant($"Face {face} Position");

        return map;
    }

    public PentaxFacePosDirectory() : base(_tagNameMap)
    {
    }

    public override string Name => "Pentax Face Position";

    /// <summary>Reads the X and Y coordinates of the faces. The tag of face N is N.</summary>
    internal static PentaxFacePosDirectory FromReader(IndexedReader reader, int offset, int byteCount, int facesDetected)
    {
        var directory = new PentaxFacePosDirectory();
        PentaxFaceSizeDirectory.ReadFaces(reader, offset, byteCount, facesDetected, directory);
        return directory;
    }
}

/// <summary>Sizes of the detected faces (tag 0x0228) of a Pentax maker note.</summary>
/// <remarks>https://exiftool.org/TagNames/Pentax.html#FaceSize</remarks>
public sealed class PentaxFaceSizeDirectory : Directory
{
    private static readonly Dictionary<int, string> _tagNameMap = CreateTagNameMap();

    private static Dictionary<int, string> CreateTagNameMap()
    {
        var map = new Dictionary<int, string>();
        for (var face = 1; face <= PentaxFacePosDirectory.MaxFaces; face++)
            map[face] = FormattableString.Invariant($"Face {face} Size");

        return map;
    }

    public PentaxFaceSizeDirectory() : base(_tagNameMap)
    {
    }

    public override string Name => "Pentax Face Size";

    /// <summary>Reads the width and height of the faces. The tag of face N is N.</summary>
    internal static PentaxFaceSizeDirectory FromReader(IndexedReader reader, int offset, int byteCount, int facesDetected)
    {
        var directory = new PentaxFaceSizeDirectory();
        ReadFaces(reader, offset, byteCount, facesDetected, directory);
        return directory;
    }

    /// <summary>Reads pairs of 16 bit values, one for each face that was detected.</summary>
    internal static void ReadFaces(IndexedReader reader, int offset, int byteCount, int facesDetected, Directory directory)
    {
        var faces = Math.Min(Math.Min(facesDetected, PentaxFacePosDirectory.MaxFaces), byteCount / 4);
        for (var face = 1; face <= faces; face++)
        {
            var index = offset + (face - 1) * 4;
            directory.Set(face, new[] { (int)reader.GetUInt16(index), reader.GetUInt16(index + 2) });
        }
    }
}

/// <summary>Digital filters that were applied (tag 0x022A) of a Pentax maker note, with their parameters.</summary>
/// <remarks>
/// Filters that are off are not read. The tag of filter N is N + 1, the tags 0 and 1 are the index of the source folder and
/// file. https://exiftool.org/TagNames/Pentax.html#FilterInfo
/// </remarks>
public sealed class PentaxFilterInfoDirectory : Directory
{
    public const int TagSourceDirectoryIndex = 0;
    public const int TagSourceFileIndex = 1;

    /// <summary>The tag of the first filter. The other filters follow it.</summary>
    public const int TagDigitalFilter01 = 2;

    /// <summary>The number of filters.</summary>
    public const int FilterCount = 20;

    private static readonly Dictionary<int, string> _tagNameMap = CreateTagNameMap();

    private static Dictionary<int, string> CreateTagNameMap()
    {
        var map = new Dictionary<int, string>
        {
            { TagSourceDirectoryIndex, "Source Directory Index" },
            { TagSourceFileIndex, "Source File Index" },
        };

        for (var i = 0; i < FilterCount; i++)
            map[TagDigitalFilter01 + i] = FormattableString.Invariant($"Digital Filter {i + 1:00}");

        return map;
    }

    public PentaxFilterInfoDirectory() : base(_tagNameMap)
    {
        SetDescriptor(new PentaxFilterInfoDescriptor(this));
    }

    public override string Name => "Pentax Filter Info";

    // The Ricoh models write the values in little endian order, the other models in big endian order
    internal static PentaxFilterInfoDirectory FromReader(IndexedReader reader, int offset, int byteCount, bool littleEndian)
    {
        var directory = new PentaxFilterInfoDirectory();

        int UInt16(int index) => littleEndian
            ? reader.GetByte(offset + index) | (reader.GetByte(offset + index + 1) << 8)
            : ReadUInt16Be(reader, offset + index);

        if (byteCount >= 2)
            directory.Set(TagSourceDirectoryIndex, UInt16(0));

        if (byteCount >= 4)
            directory.Set(TagSourceFileIndex, UInt16(2));

        for (var i = 0; i < FilterCount; i++)
        {
            var index = 0x05 + i * 0x11;
            if (index + 0x11 > byteCount)
                break;

            // The filter type, which is zero for filters that are not used, and 16 signed parameters
            var type = reader.GetByte(offset + index);
            if (type == 0)
                continue;

            var values = new int[17];
            values[0] = type;
            for (var j = 1; j < values.Length; j++)
                values[j] = reader.GetSByte(offset + index + j);

            directory.Set(TagDigitalFilter01 + i, values);
        }

        return directory;
    }
}

public sealed class PentaxFilterInfoDescriptor(PentaxFilterInfoDirectory directory)
    : TagDescriptor<PentaxFilterInfoDirectory>(directory)
{
    private static readonly Dictionary<int, string> _filters = new()
    {
        { 0, "Off" },
        { 1, "Base Parameter Adjust" },
        { 2, "Soft Focus" },
        { 3, "High Contrast" },
        { 4, "Color Filter" },
        { 5, "Extract Color" },
        { 6, "Monochrome" },
        { 7, "Slim" },
        { 9, "Fisheye" },
        { 10, "Toy Camera" },
        { 11, "Retro" },
        { 12, "Pastel" },
        { 13, "Water Color" },
        { 14, "HDR" },
        { 16, "Miniature" },
        { 17, "Starburst" },
        { 18, "Posterization" },
        { 19, "Sketch Filter" },
        { 20, "Shading" },
        { 21, "Invert Color" },
        { 23, "Tone Expansion" },
        { 27, "Unicolor Bold" },
        { 28, "Bold Monochrome" },
        { 29, "Replace Color" },
        { 254, "Custom Filter" },
    };

    private static readonly Dictionary<int, string> _colors = new()
    {
        { 1, "Red" }, { 2, "Magenta" }, { 3, "Blue" }, { 4, "Cyan" }, { 5, "Green" }, { 6, "Yellow" },
    };

    private static readonly Dictionary<int, string> _extractedColors = new()
    {
        { 0, "Off" }, { 1, "Red" }, { 2, "Magenta" }, { 3, "Blue" }, { 4, "Cyan" }, { 5, "Green" }, { 6, "Yellow" },
    };

    private static readonly Dictionary<int, string> _offOn = new() { { 0, "Off" }, { 1, "On" } };
    private static readonly Dictionary<int, string> _weakMediumStrong = new() { { 1, "Weak" }, { 2, "Medium" }, { 3, "Strong" } };
    private static readonly Dictionary<int, string> _lowMediumHigh = new() { { 1, "Low" }, { 2, "Medium" }, { 3, "High" } };

    /// <summary>The settings of the filters. A setting is a name and either a format for the number or a table of values.</summary>
    private static readonly Dictionary<int, (string Name, string? Format, Dictionary<int, string>? Values)> _settings = new()
    {
        { 1, ("Brightness", "{0:+0;-0}", null) },
        { 2, ("Saturation", "{0:+0;-0}", null) },
        { 3, ("Hue", "{0:+0;-0}", null) },
        { 4, ("Contrast", "{0:+0;-0}", null) },
        { 5, ("Sharpness", "{0:+0;-0}", null) },
        { 6, ("SoftFocus", "{0}", null) },
        { 7, ("ShadowBlur", null, _offOn) },
        { 8, ("HighContrast", "{0}", null) },
        { 9, ("Color", null, _colors) },
        { 10, ("Density", null, new() { { 1, "Light" }, { 2, "Standard" }, { 3, "Dark" } }) },
        { 11, ("ExtractedColor", null, _extractedColors) },
        { 12, ("ColorRange", "{0:+0;-0}", null) },
        { 13, ("FilterEffect", null, new() { { 0, "Off" }, { 1, "Red" }, { 2, "Green" }, { 3, "Blue" }, { 4, "Infrared" } }) },
        { 14, ("ToningBA", "{0:+0;-0}", null) },
        { 15, ("InvertColor", null, _offOn) },
        { 16, ("Slim", "{0:+0;-0}", null) },
        { 17, ("EffectDensity", null, new() { { 1, "Sparse" }, { 2, "Normal" }, { 3, "Dense" } }) },
        { 18, ("Size", null, new() { { 1, "Small" }, { 2, "Medium" }, { 3, "Large" } }) },
        { 19, ("Angle", null, new() { { 0, "0deg" }, { 2, "30deg" }, { 3, "45deg" }, { 4, "60deg" } }) },
        { 20, ("Fisheye", null, _weakMediumStrong) },
        { 21, ("DistortionType", "{0}", null) },
        { 22, ("DistortionLevel", null, new() { { 0, "Off" }, { 1, "Weak" }, { 2, "Medium" }, { 3, "Strong" } }) },
        { 23, ("ShadingType", "{0}", null) },
        { 24, ("ShadingLevel", "{0:+0;-0}", null) },
        { 25, ("Shading", "{0}", null) },
        { 26, ("Blur", "{0}", null) },
        { 27, ("ToneBreak", null, new() { { 0, "Off" }, { 1, "Red" }, { 2, "Green" }, { 3, "Blue" }, { 4, "Yellow" } }) },
        { 28, ("Toning", "{0:+0;-0}", null) },
        { 29, ("FrameComposite", null, new() { { 0, "None" }, { 1, "Thin" }, { 2, "Medium" }, { 3, "Thick" } }) },
        { 30, ("PastelStrength", null, _weakMediumStrong) },
        { 31, ("Intensity", "{0}", null) },
        { 32, ("Saturation2", null, new() { { 0, "Off" }, { 1, "Low" }, { 2, "Medium" }, { 3, "High" } }) },
        { 33, ("HDR", null, _weakMediumStrong) },
        { 35, ("FocusPlane", "{0:+0;-0}", null) },
        { 36, ("FocusWidth", null, new() { { 1, "Narrow" }, { 2, "Middle" }, { 3, "Wide" } }) },
        { 37, ("PlaneAngle", null, new() { { 0, "Horizontal" }, { 1, "Vertical" }, { 2, "Positive slope" }, { 3, "Negative slope" } }) },
        { 38, ("Blur2", "{0}", null) },
        { 39, ("Shape", null, new() { { 1, "Cross" }, { 2, "Star" }, { 3, "Snowflake" }, { 4, "Heart" }, { 5, "Note" } }) },
        { 40, ("Posterization", "{0}", null) },
        { 41, ("Contrast2", null, _lowMediumHigh) },
        { 42, ("ScratchEffect", null, _offOn) },
        { 45, ("ToneExpansion", null, _lowMediumHigh) },
        { 47, ("UnicolorBold", null, _colors) },
        { 48, ("BoldMonochrome", "{0}", null) },
        { 49, ("OriginalColor", null, _colors) },
        { 50, ("NewColor", null, _colors) },
        { 51, ("ColorScale", "{0}", null) },
        { 52, ("Toning2", "{0:+0;-0}", null) },
    };

    public override string? GetDescription(int tagType)
    {
        if (tagType >= PentaxFilterInfoDirectory.TagDigitalFilter01 && Directory.GetInt32Array(tagType) is { Length: 17 } values)
            return DescribeFilter(values);

        return base.GetDescription(tagType);
    }

    private static string DescribeFilter(int[] values)
    {
        var parts = new List<string>
        {
            _filters.TryGetValue(values[0], out var name) ? name : FormattableString.Invariant($"Unknown ({values[0]})"),
        };

        // The parameters are pairs of a setting and its value, with the settings that are not used set to zero
        for (var i = 1; i + 1 < values.Length; i += 2)
        {
            var setting = values[i];
            var value = values[i + 1];
            if (setting == 0)
                continue;

            if (!_settings.TryGetValue(setting, out var info))
            {
                parts.Add(FormattableString.Invariant($"Unknown({setting})={value}"));
                continue;
            }

            string text;
            if (info.Values is not null)
                text = info.Values.TryGetValue(value, out var valueName) ? valueName : FormattableString.Invariant($"Unknown({value})");
            else if (value != 0)
                text = string.Format(CultureInfo.InvariantCulture, info.Format!, value);
            else
                text = "0";

            parts.Add($"{info.Name}={text}");
        }

        return string.Join(", ", parts);
    }
}

/// <summary>Electronic level information (tag 0x022B) of the Pentax K-3 Mark III.</summary>
/// <remarks>https://exiftool.org/TagNames/Pentax.html#LevelInfoK3III</remarks>
public sealed class PentaxLevelInfoK3IIIDirectory : Directory
{
    public const int TagCameraOrientation = 0;

    /// <summary>The clockwise rotation of the camera, in half degrees.</summary>
    public const int TagRollAngle = 1;

    /// <summary>The upward tilt of the camera, in half degrees.</summary>
    public const int TagPitchAngle = 2;

    private static readonly Dictionary<int, string> _tagNameMap = new()
    {
        { TagCameraOrientation, "Camera Orientation" },
        { TagRollAngle, "Roll Angle" },
        { TagPitchAngle, "Pitch Angle" },
    };

    public PentaxLevelInfoK3IIIDirectory() : base(_tagNameMap)
    {
        SetDescriptor(new PentaxLevelInfoK3IIIDescriptor(this));
    }

    public override string Name => "Pentax Level Info K-3 III";

    internal static PentaxLevelInfoK3IIIDirectory FromReader(IndexedReader reader, int offset, int byteCount)
    {
        var directory = new PentaxLevelInfoK3IIIDirectory();

        if (byteCount > 1)
            directory.Set(TagCameraOrientation, (int)reader.GetSByte(offset + 1));

        if (byteCount >= 5)
            directory.Set(TagRollAngle, (int)reader.GetInt16(offset + 3));

        if (byteCount >= 7)
            directory.Set(TagPitchAngle, (int)reader.GetInt16(offset + 5));

        return directory;
    }
}

public sealed class PentaxLevelInfoK3IIIDescriptor(PentaxLevelInfoK3IIIDirectory directory)
    : TagDescriptor<PentaxLevelInfoK3IIIDirectory>(directory)
{
    private static readonly Dictionary<int, string> _cameraOrientation = new()
    {
        { 0, "Horizontal (normal)" },
        { 1, "Rotate 270 CW" },
        { 2, "Rotate 180" },
        { 3, "Rotate 90 CW" },
        { 4, "Upwards" },
        { 5, "Downwards" },
    };

    public override string? GetDescription(int tagType)
    {
        return tagType switch
        {
            PentaxLevelInfoK3IIIDirectory.TagCameraOrientation => Lookup(Directory, tagType, _cameraOrientation),
            PentaxLevelInfoK3IIIDirectory.TagRollAngle or PentaxLevelInfoK3IIIDirectory.TagPitchAngle => GetHalfDegreesDescription(tagType),
            _ => base.GetDescription(tagType),
        };
    }

    public string? GetHalfDegreesDescription(int tagType)
    {
        return Directory.TryGetInt32(tagType, out var value) ? FormatNumber(-value / 2.0) : null;
    }
}

/// <summary>Face detection information (tag 0x040B) of the Pentax K-3 Mark III, with the areas of the faces and eyes.</summary>
/// <remarks>
/// The areas are read for the faces of two sets, A and B, each of up to 10 faces, as left, top, width and height. See
/// <see cref="GetFaceTag"/> for the tags. https://exiftool.org/TagNames/Pentax.html#FaceInfoK3III
/// </remarks>
public sealed class PentaxFaceInfoK3IIIDirectory : Directory
{
    public const int TagFaceImageSize = 0;

    /// <summary>The top, left, width and height of the contrast detect AF area.</summary>
    public const int TagCafArea = 1;

    public const int TagFacesDetectedA = 2;
    public const int TagFacesDetectedB = 3;

    /// <summary>The number of faces in a set.</summary>
    public const int MaxFaces = 10;

    /// <summary>The area of the face.</summary>
    public const int PartArea = 0;

    /// <summary>The area of the first eye.</summary>
    public const int PartEye1 = 1;

    /// <summary>The area of the second eye.</summary>
    public const int PartEye2 = 2;

    private static readonly Dictionary<int, string> _tagNameMap = CreateTagNameMap();

    private static Dictionary<int, string> CreateTagNameMap()
    {
        var map = new Dictionary<int, string>
        {
            { TagFaceImageSize, "Face Image Size" },
            { TagCafArea, "CAF Area" },
            { TagFacesDetectedA, "Faces Detected A" },
            { TagFacesDetectedB, "Faces Detected B" },
        };

        foreach (var set in new[] { 'A', 'B' })
        {
            for (var face = 1; face <= MaxFaces; face++)
            {
                map[GetFaceTag(set, face, PartArea)] = FormattableString.Invariant($"Face {face}{set} Area");
                map[GetFaceTag(set, face, PartEye1)] = FormattableString.Invariant($"Face {face}{set} Eye 1");
                map[GetFaceTag(set, face, PartEye2)] = FormattableString.Invariant($"Face {face}{set} Eye 2");
            }
        }

        return map;
    }

    public PentaxFaceInfoK3IIIDirectory() : base(_tagNameMap)
    {
    }

    public override string Name => "Pentax Face Info K-3 III";

    /// <summary>The tag of the area of a face or one of its eyes.</summary>
    /// <param name="set">'A' or 'B'.</param>
    /// <param name="face">The number of the face, from 1 to <see cref="MaxFaces"/>.</param>
    /// <param name="part"><see cref="PartArea"/>, <see cref="PartEye1"/> or <see cref="PartEye2"/>.</param>
    public static int GetFaceTag(char set, int face, int part) => (set == 'A' ? 100 : 200) + face * 10 + part;

    internal static PentaxFaceInfoK3IIIDirectory FromReader(IndexedReader reader, int offset, int byteCount)
    {
        var directory = new PentaxFaceInfoK3IIIDirectory();

        // The values are 32 bit numbers, the index is the number of the value
        bool Has(int index, int count) => (index + count) * 4 <= byteCount;

        int[]? Read(int index, int count)
        {
            if (!Has(index, count))
                return null;

            var values = new int[count];
            for (var i = 0; i < count; i++)
                values[i] = (int)reader.GetUInt32(offset + (index + i) * 4);

            return values;
        }

        if (Read(0, 2) is { } size)
            directory.Set(TagFaceImageSize, size);

        if (Read(2, 4) is { } area)
            directory.Set(TagCafArea, area);

        var facesA = Read(6, 1) is { } a ? a[0] : 0;
        var facesB = Read(8, 1) is { } b ? b[0] : 0;

        if (Has(6, 1))
            directory.Set(TagFacesDetectedA, facesA);

        if (Has(8, 1))
            directory.Set(TagFacesDetectedB, facesB);

        foreach (var (set, firstIndex, faces) in new[] { ('A', 10, facesA), ('B', 210, facesB) })
        {
            for (var face = 1; face <= Math.Min(faces, MaxFaces); face++)
            {
                for (var part = PartArea; part <= PartEye2; part++)
                {
                    if (Read(firstIndex + (face - 1) * 20 + part * 4, 4) is { } values)
                        directory.Set(GetFaceTag(set, face, part), values);
                }
            }
        }

        return directory;
    }
}

/// <summary>Contrast detect AF point information (tag 0x0238) of a Pentax maker note, written by the K-01 and later models.</summary>
/// <remarks>https://exiftool.org/TagNames/Pentax.html#CAFPointInfo</remarks>
public sealed class PentaxCafPointInfoDirectory : Directory
{
    public const int TagNumCafPoints = 0;

    /// <summary>The width and height of the grid of points.</summary>
    public const int TagCafGridSize = 1;

    /// <summary>A mask with two bits for each point.</summary>
    public const int TagCafPointsInFocus = 2;

    /// <summary>A mask with two bits for each point.</summary>
    public const int TagCafPointsSelected = 3;

    private static readonly Dictionary<int, string> _tagNameMap = new()
    {
        { TagNumCafPoints, "Num CAF Points" },
        { TagCafGridSize, "CAF Grid Size" },
        { TagCafPointsInFocus, "CAF Points In Focus" },
        { TagCafPointsSelected, "CAF Points Selected" },
    };

    public PentaxCafPointInfoDirectory() : base(_tagNameMap)
    {
        SetDescriptor(new PentaxCafPointInfoDescriptor(this));
    }

    public override string Name => "Pentax CAF Point Info";

    internal static PentaxCafPointInfoDirectory FromReader(IndexedReader reader, int offset, int byteCount)
    {
        var directory = new PentaxCafPointInfoDirectory();

        if (byteCount < 2)
            return directory;

        var grid = reader.GetByte(offset + 1);
        var points = (grid >> 4) * (grid & 0x0f);
        directory.Set(TagNumCafPoints, points);
        directory.Set(TagCafGridSize, new[] { grid >> 4, grid & 0x0f });

        var length = Math.Min((points + 3) / 4, byteCount - 2);
        if (length > 0)
        {
            var mask = reader.GetBytes(offset + 2, length);
            directory.Set(TagCafPointsInFocus, mask);
            directory.Set(TagCafPointsSelected, mask);
        }

        return directory;
    }
}

public sealed class PentaxCafPointInfoDescriptor(PentaxCafPointInfoDirectory directory)
    : TagDescriptor<PentaxCafPointInfoDirectory>(directory)
{
    public override string? GetDescription(int tagType)
    {
        return tagType switch
        {
            PentaxCafPointInfoDirectory.TagCafGridSize => GetCafGridSizeDescription(),
            PentaxCafPointInfoDirectory.TagCafPointsInFocus => PentaxAfPoints.Describe(Directory.GetByteArray(tagType), GetPointCount(), 0x02, null),
            PentaxCafPointInfoDirectory.TagCafPointsSelected => PentaxAfPoints.Describe(Directory.GetByteArray(tagType), GetPointCount(), 0x03, null),
            _ => base.GetDescription(tagType),
        };
    }

    public string? GetCafGridSizeDescription()
    {
        return Directory.GetInt32Array(PentaxCafPointInfoDirectory.TagCafGridSize) is { Length: 2 } v
            ? FormattableString.Invariant($"{v[0]}x{v[1]}")
            : null;
    }

    private int GetPointCount() => Directory.TryGetInt32(PentaxCafPointInfoDirectory.TagNumCafPoints, out var count) ? count : 0;
}

/// <summary>AF point information (tag 0x0245) of a Pentax maker note, written by the K-1, KF, KP and K-70.</summary>
/// <remarks>https://exiftool.org/TagNames/Pentax.html#AFPointInfo</remarks>
public sealed class PentaxAfPointInfoDirectory : Directory
{
    public const int TagNumAfPoints = 0;

    /// <summary>A mask with two bits for each point.</summary>
    public const int TagAfPointsInFocus = 1;

    /// <summary>A mask with two bits for each point.</summary>
    public const int TagAfPointsSelected = 2;

    /// <summary>A mask with two bits for each point.</summary>
    public const int TagAfPointsSpecial = 3;

    private static readonly Dictionary<int, string> _tagNameMap = new()
    {
        { TagNumAfPoints, "Num AF Points" },
        { TagAfPointsInFocus, "AF Points In Focus" },
        { TagAfPointsSelected, "AF Points Selected" },
        { TagAfPointsSpecial, "AF Points Special" },
    };

    public PentaxAfPointInfoDirectory() : base(_tagNameMap)
    {
        SetDescriptor(new PentaxAfPointInfoDescriptor(this));
    }

    public override string Name => "Pentax AF Point Info";

    internal static PentaxAfPointInfoDirectory FromReader(IndexedReader reader, int offset, int byteCount, string? model)
    {
        var directory = new PentaxAfPointInfoDirectory();

        if (byteCount < 4)
            return directory;

        // The count is in the byte order of the maker note
        var points = (int)reader.GetUInt16(offset + 2);
        directory.Set(TagNumAfPoints, points);

        if (!ModelMatches(model, @"K(F|P|-1|-70)\b"))
            return directory;

        var length = Math.Min((points + 3) / 4, byteCount - 4);
        if (length > 0)
        {
            var mask = reader.GetBytes(offset + 4, length);
            directory.Set(TagAfPointsInFocus, mask);
            directory.Set(TagAfPointsSelected, mask);
            directory.Set(TagAfPointsSpecial, mask);
        }

        return directory;
    }
}

public sealed class PentaxAfPointInfoDescriptor(PentaxAfPointInfoDirectory directory)
    : TagDescriptor<PentaxAfPointInfoDirectory>(directory)
{
    public override string? GetDescription(int tagType)
    {
        return tagType switch
        {
            PentaxAfPointInfoDirectory.TagAfPointsInFocus => Describe(tagType, 0x02, null),
            PentaxAfPointInfoDirectory.TagAfPointsSelected => Describe(tagType, 0x03, null),
            PentaxAfPointInfoDirectory.TagAfPointsSpecial => Describe(tagType, 0x03, 0x03),
            _ => base.GetDescription(tagType),
        };
    }

    private string? Describe(int tagType, int mask, int? value)
    {
        var count = Directory.TryGetInt32(PentaxAfPointInfoDirectory.TagNumAfPoints, out var n) ? n : 0;
        return PentaxAfPoints.Describe(Directory.GetByteArray(tagType), count, mask, value);
    }
}

/// <summary>Decoding of the AF point masks, where each point has two bits.</summary>
internal static class PentaxAfPoints
{
    /// <summary>Lists the numbers of the points whose bits match.</summary>
    /// <param name="bytes">The mask, with the first point in the two highest bits of the first byte.</param>
    /// <param name="count">The number of points.</param>
    /// <param name="mask">The bits to look at.</param>
    /// <param name="value">The value the bits must have, or null if any of the bits may be set.</param>
    public static string? Describe(byte[]? bytes, int count, int mask, int? value)
    {
        if (bytes is null || bytes.Length == 0)
            return null;

        var points = new List<string>();
        for (var i = 0; i < count && i / 4 < bytes.Length; i++)
        {
            var bits = (bytes[i / 4] >> (6 - (i % 4) * 2)) & mask;
            if (value is { } expected ? bits == expected : bits != 0)
                points.Add((i + 1).ToString(CultureInfo.InvariantCulture));
        }

        return points.Count == 0 ? "(none)" : string.Join(",", points);
    }
}

/// <summary>AF information (tag 0x040C) of the Pentax K-3 Mark III, GR III, GR IIIx and GR IV, with the positions of the AF areas.</summary>
/// <remarks>https://exiftool.org/TagNames/Pentax.html#AFInfoK3III</remarks>
public sealed class PentaxAFInfoK3IIIDirectory : Directory
{
    public const int TagAFMode = 0;
    public const int TagAFSelectionMode = 1;
    public const int TagMaxNumAFPoints = 2;
    public const int TagNumAFPoints = 3;

    /// <summary>The width and height of the frame, which is the same for all of the areas.</summary>
    public const int TagAFFrameSize = 4;

    /// <summary>The areas, seven values for each: frame width and height, X and Y, width and height, and the flags.</summary>
    public const int TagAFAreas = 5;

    /// <summary>The width and height of the areas for contrast detect modes.</summary>
    public const int TagAFAreaSize = 6;

    private static readonly Dictionary<int, string> _tagNameMap = new()
    {
        { TagAFMode, "AF Mode" },
        { TagAFSelectionMode, "AF Selection Mode" },
        { TagMaxNumAFPoints, "Max Num AF Points" },
        { TagNumAFPoints, "Num AF Points" },
        { TagAFFrameSize, "AF Frame Size" },
        { TagAFAreas, "AF Areas" },
        { TagAFAreaSize, "AF Area Size" },
    };

    public PentaxAFInfoK3IIIDirectory() : base(_tagNameMap)
    {
        SetDescriptor(new PentaxAFInfoK3IIIDescriptor(this));
    }

    public override string Name => "Pentax AF Info K-3 III";

    internal static PentaxAFInfoK3IIIDirectory FromReader(IndexedReader reader, int offset, int byteCount)
    {
        var directory = new PentaxAFInfoK3IIIDirectory();

        // The values are 16 bit numbers, the index is the number of the value
        var valueCount = byteCount / 2;
        int Value(int index) => reader.GetUInt16(offset + index * 2);

        if (valueCount > 0)
            directory.Set(TagAFMode, Value(0));

        if (valueCount > 1)
            directory.Set(TagAFSelectionMode, Value(1));

        if (valueCount > 2)
            directory.Set(TagMaxNumAFPoints, Value(2));

        if (valueCount <= 3)
            return directory;

        var points = Value(3);
        directory.Set(TagNumAFPoints, points);

        if (points <= 0 || valueCount < 9)
            return directory;

        directory.Set(TagAFFrameSize, new[] { Value(7), Value(8) });

        var areaCount = Math.Min(points, (valueCount - 7) / 7);
        var areas = new int[areaCount * 7];
        for (var i = 0; i < areas.Length; i++)
            areas[i] = Value(7 + i);

        directory.Set(TagAFAreas, areas);

        // Only the contrast detect modes have a size for the areas
        if (valueCount >= 13 && (Value(11) != 0 || Value(12) != 0))
            directory.Set(TagAFAreaSize, new[] { Value(11), Value(12) });

        return directory;
    }
}

public sealed class PentaxAFInfoK3IIIDescriptor(PentaxAFInfoK3IIIDirectory directory)
    : TagDescriptor<PentaxAFInfoK3IIIDirectory>(directory)
{
    private static readonly Dictionary<int, string> _afMode = new()
    {
        { 0, "Phase Detect" },
        { 2, "Contrast Detect" },
        { 255, "Manual Focus" },
    };

    private static readonly Dictionary<int, string> _afSelectionMode = new()
    {
        { 0x00, "Manual Focus" },
        { 0x01, "Spot" },
        { 0x02, "Select (5-points)" },
        { 0x03, "Expanded Area (S)" },
        { 0x04, "Expanded Area (M)" },
        { 0x05, "Expanded Area (L)" },
        { 0x06, "Select (S)" },
        { 0x07, "Zone Select (21-point)" },
        { 0x08, "Select XS" },
        { 0xff, "Auto Area" },
        { 0x2001, "Contrast-detect Auto Area" },
        { 0x2002, "Contrast-detect Select" },
        { 0x2003, "Pinpoint" },
        { 0x2004, "Tracking" },
        { 0x2005, "Continuous" },
        { 0x2006, "Face Detection" },
        { 0x2007, "Contrast-detect Select (S)" },
        { 0x2008, "Contrast-detect Select (M)" },
        { 0x2009, "Contrast-detect Select (L)" },
        { 0x200a, "Contrast-detect Zone Select" },
        { 0x200b, "Contrast-detect Spot" },
    };

    public override string? GetDescription(int tagType)
    {
        return tagType switch
        {
            PentaxAFInfoK3IIIDirectory.TagAFMode => Lookup(Directory, tagType, _afMode),
            PentaxAFInfoK3IIIDirectory.TagAFSelectionMode => GetAFSelectionModeDescription(),
            PentaxAFInfoK3IIIDirectory.TagAFFrameSize or PentaxAFInfoK3IIIDirectory.TagAFAreaSize => GetSizeDescription(tagType),
            PentaxAFInfoK3IIIDirectory.TagAFAreas => GetAFAreasDescription(),
            _ => base.GetDescription(tagType),
        };
    }

    public string? GetAFSelectionModeDescription()
    {
        if (!Directory.TryGetInt32(PentaxAFInfoK3IIIDirectory.TagAFSelectionMode, out var value))
            return null;

        return _afSelectionMode.TryGetValue(value, out var description) ? description : FormattableString.Invariant($"Unknown (0x{value:x})");
    }

    public string? GetSizeDescription(int tagType)
    {
        return Directory.GetInt32Array(tagType) is { Length: 2 } v ? FormattableString.Invariant($"{v[0]}x{v[1]}") : null;
    }

    /// <summary>The X and Y position of each area, with "central" for the centre of the selected area, "peripheral" for areas outside of it, and "in-focus".</summary>
    public string? GetAFAreasDescription()
    {
        if (Directory.GetInt32Array(PentaxAFInfoK3IIIDirectory.TagAFAreas) is not { Length: >= 7 } values)
            return "(none)";

        var areas = new List<string>();
        for (var i = 0; i + 7 <= values.Length; i += 7)
        {
            var flags = values[i + 6];
            var names = new List<string>();
            if ((flags & 0x10) == 0x10)
                names.Add("central");

            if ((flags & 0x08) == 0)
                names.Add("peripheral");

            if ((flags & 0x04) == 0x04)
                names.Add("in-focus");

            var area = FormattableString.Invariant($"{values[i + 2]},{values[i + 3]}");
            areas.Add(names.Count == 0 ? area : $"{area}({string.Join(",", names)})");
        }

        return string.Join(", ", areas);
    }
}

/// <summary>Image control settings (tag 0x0247) of a Pentax maker note, written by the Ricoh GR III.</summary>
/// <remarks>Values that are not used are not read. https://github.com/richadams/ricoh-gr3-metadata/blob/master/Pentax_0x0247.md</remarks>
public sealed class PentaxImageControlDirectory : Directory
{
    // The tags are the number of the 16 bit value
    public const int TagSaturation = 0;
    public const int TagHue = 1;
    public const int TagHighLowKey = 2;
    public const int TagContrast = 3;
    public const int TagContrastHighlight = 4;
    public const int TagContrastShadow = 5;
    public const int TagSharpness = 6;
    public const int TagRetroToning = 8;
    public const int TagShading = 9;
    public const int TagClarity = 10;
    public const int TagBWToning = 13;
    public const int TagBleachBypassToning = 14;
    public const int TagHDRToning = 15;
    public const int TagHDRToneLevel = 16;

    /// <summary>The red, green and blue filter, as four bytes: flags and the three values.</summary>
    public const int TagBWFilter = 17;

    public const int TagBWGrainEffect = 19;
    public const int TagCrossProcessingColorTone = 21;

    private static readonly Dictionary<int, string> _tagNameMap = new()
    {
        { TagSaturation, "Saturation" },
        { TagHue, "Hue" },
        { TagHighLowKey, "High Low Key" },
        { TagContrast, "Contrast" },
        { TagContrastHighlight, "Contrast Highlight" },
        { TagContrastShadow, "Contrast Shadow" },
        { TagSharpness, "Sharpness" },
        { TagRetroToning, "Retro Toning" },
        { TagShading, "Shading" },
        { TagClarity, "Clarity" },
        { TagBWToning, "BW Toning" },
        { TagBleachBypassToning, "Bleach Bypass Toning" },
        { TagHDRToning, "HDR Toning" },
        { TagHDRToneLevel, "HDR Tone Level" },
        { TagBWFilter, "BW Filter" },
        { TagBWGrainEffect, "BW Grain Effect" },
        { TagCrossProcessingColorTone, "Cross Processing Color Tone" },
    };

    public PentaxImageControlDirectory() : base(_tagNameMap)
    {
        SetDescriptor(new PentaxImageControlDescriptor(this));
    }

    public override string Name => "Pentax Image Control";

    internal static PentaxImageControlDirectory FromReader(IndexedReader reader, int offset, int byteCount)
    {
        var directory = new PentaxImageControlDirectory();

        bool Has(int index) => (index + 1) * 2 <= byteCount;

        // -32768 means that the setting is not available
        foreach (var tag in new[] { TagSaturation, TagHue, TagHighLowKey, TagContrast, TagContrastHighlight, TagContrastShadow, TagSharpness, TagRetroToning, TagShading, TagClarity })
        {
            if (Has(tag) && reader.GetInt16(offset + tag * 2) != short.MinValue)
                directory.Set(tag, (int)reader.GetInt16(offset + tag * 2));
        }

        // -1 means that the setting is not available
        foreach (var tag in new[] { TagBWToning, TagBleachBypassToning, TagHDRToning, TagHDRToneLevel, TagCrossProcessingColorTone })
        {
            if (Has(tag) && reader.GetInt16(offset + tag * 2) != -1)
                directory.Set(tag, (int)reader.GetInt16(offset + tag * 2));
        }

        if (Has(TagBWFilter + 1))
        {
            var bytes = reader.GetBytes(offset + TagBWFilter * 2, 4);

            // The flag 0x08 means that the filter is not available
            if ((bytes[0] & 0x08) == 0)
                directory.Set(TagBWFilter, new[] { (int)bytes[0], bytes[1], bytes[2], bytes[3] });
        }

        if (Has(TagBWGrainEffect) && reader.GetInt16(offset + TagBWGrainEffect * 2) != 8)
            directory.Set(TagBWGrainEffect, (int)reader.GetInt16(offset + TagBWGrainEffect * 2));

        return directory;
    }
}

public sealed class PentaxImageControlDescriptor(PentaxImageControlDirectory directory)
    : TagDescriptor<PentaxImageControlDirectory>(directory)
{
    private static readonly Dictionary<int, string> _bwToning = new()
    {
        { 0, "Off" }, { 1, "Sepia" }, { 2, "Red" }, { 3, "Green" }, { 4, "Blue" }, { 5, "Purple" },
    };

    private static readonly Dictionary<int, string> _bleachBypassToning = new() { { 0, "Off" }, { 1, "Cold" }, { 2, "Warm" } };
    private static readonly Dictionary<int, string> _hdrToning = new() { { 0, "Off" }, { 1, "B&W" }, { 2, "Sepia" } };
    private static readonly Dictionary<int, string> _hdrToneLevel = new() { { 0, "Low" }, { 1, "Med" }, { 2, "High" } };
    private static readonly Dictionary<int, string> _bwGrainEffect = new() { { 0, "Off" }, { 1, "3 (strong)" }, { 3, "2 (medium)" }, { 5, "1 (weak)" } };
    private static readonly Dictionary<int, string> _crossProcessingColorTone = new() { { 1, "Blue" }, { 2, "Magenta" }, { 3, "Yellow" } };

    public override string? GetDescription(int tagType)
    {
        return tagType switch
        {
            PentaxImageControlDirectory.TagBWToning => Lookup(Directory, tagType, _bwToning),
            PentaxImageControlDirectory.TagBleachBypassToning => Lookup(Directory, tagType, _bleachBypassToning),
            PentaxImageControlDirectory.TagHDRToning => Lookup(Directory, tagType, _hdrToning),
            PentaxImageControlDirectory.TagHDRToneLevel => Lookup(Directory, tagType, _hdrToneLevel),
            PentaxImageControlDirectory.TagBWFilter => GetBWFilterDescription(),
            PentaxImageControlDirectory.TagBWGrainEffect => Lookup(Directory, tagType, _bwGrainEffect),
            PentaxImageControlDirectory.TagCrossProcessingColorTone => Lookup(Directory, tagType, _crossProcessingColorTone),
            _ => base.GetDescription(tagType),
        };
    }

    public string? GetBWFilterDescription()
    {
        if (Directory.GetInt32Array(PentaxImageControlDirectory.TagBWFilter) is not { Length: 4 } v)
            return null;

        if (v[0] == 0)
            return "Off";

        // The flags say which of the values are negative
        var parts = new List<string>();
        var mask = 0x10;
        for (var i = 0; i < 3; i++, mask <<= 1)
        {
            var value = (v[0] & mask) != 0 ? -v[i + 1] : v[i + 1];
            parts.Add(FormattableString.Invariant($"{"RGB"[i]}{value:+0;-0;+0}%"));
        }

        return string.Join(", ", parts);
    }
}
