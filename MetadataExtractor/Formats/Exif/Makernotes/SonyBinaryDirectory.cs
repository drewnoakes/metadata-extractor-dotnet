// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using System.Buffers.Binary;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace MetadataExtractor.Formats.Exif.Makernotes;

/// <summary>The format of a value in a Sony binary block.</summary>
internal enum SonyFormat
{
    Int8U,
    Int8S,
    Int16U,
    Int16S,
    Int32U,
    Int32S,
    String,
    Rational32U,
}

/// <summary>How a value is converted before it is stored.</summary>
internal enum SonyOp
{
    None,
    Add,
    Multiply,
    Divide,
}

/// <summary>Values that ExifTool remembers while it reads the blocks of a Sony maker note, such as the lens mount.</summary>
internal sealed class SonyState
{
    private readonly Dictionary<string, double> _numbers = new();
    private readonly Dictionary<string, string> _strings = new();

    public string Software { get; set; } = "";

    public string Model { get; set; } = "";

    public double N(string key) => _numbers.TryGetValue(key, out var value) ? value : 0;

    public long I(string key) => (long)N(key);

    /// <summary>The value as text, so that ExifTool's pattern tests on numbers work.</summary>
    public string T(string key) => _numbers.TryGetValue(key, out var value) ? ((long)value).ToString(CultureInfo.InvariantCulture) : S(key);

    public string S(string key) => _strings.TryGetValue(key, out var value) ? value : "";

    public bool Has(string key) => _numbers.TryGetValue(key, out var number) ? number != 0 : _strings.TryGetValue(key, out var text) && text.Length > 0;

    public void Set(string key, double value) => _numbers[key] = value;

    public void Set(string key, string value) => _strings[key] = value;
}

/// <summary>One value of a Sony binary block, as defined by the ExifTool table of the block.</summary>
internal sealed class SonyField(
    int tag,
    int offset,
    SonyFormat format,
    int count = 1,
    Func<string, SonyState, bool>? condition = null,
    uint mask = 0,
    SonyOp op = SonyOp.None,
    double operand = 0,
    string[]? map = null,
    bool otherRaw = false,
    bool hex = false,
    string? printFormat = null,
    bool signedPlus = false,
    Func<double, double>? convert = null,
    string? state = null,
    Func<double, double>? stateConvert = null,
    Func<double, SonyState, bool>? hide = null,
    bool stateOnly = false,
    Func<SonyBinaryDirectory>? nested = null,
    int nestedLength = 0,
    bool focusStatus = false,
    bool faceReorder = false)
{
    public int Tag { get; } = tag;
    public int Offset { get; } = offset;
    public SonyFormat Format { get; } = format;
    public int Count { get; } = count;
    public Func<string, SonyState, bool>? Condition { get; } = condition;
    public uint Mask { get; } = mask;
    public SonyOp Op { get; } = op;
    public double Operand { get; } = operand;

    /// <summary>The descriptions as a flat list of keys and texts.</summary>
    public string[]? Map { get; } = map;

    /// <summary>Whether values that are not in the map are shown as they are.</summary>
    public bool OtherRaw { get; } = otherRaw;

    public bool Hex { get; } = hex;
    public string? PrintFormat { get; } = printFormat;
    public bool SignedPlus { get; } = signedPlus;
    public Func<double, double>? Convert { get; } = convert;

    /// <summary>The name under which the raw value is remembered for the conditions of later fields.</summary>
    public string? State { get; } = state;

    public Func<double, double>? StateConvert { get; } = stateConvert;

    /// <summary>Tells when ExifTool drops the value (RawConv returns undef).</summary>
    public Func<double, SonyState, bool>? Hide { get; } = hide;

    /// <summary>The value is only remembered, it is not a tag.</summary>
    public bool StateOnly { get; } = stateOnly;

    public Func<SonyBinaryDirectory>? Nested { get; } = nested;
    public int NestedLength { get; } = nestedLength;
    public bool FocusStatus { get; } = focusStatus;
    public bool FaceReorder { get; } = faceReorder;

    private Dictionary<string, string>? _lookup;

    public Dictionary<string, string>? Lookup
    {
        get
        {
            if (Map is null)
                return null;
            if (_lookup is null)
            {
                var lookup = new Dictionary<string, string>();
                for (var i = 0; i + 1 < Map.Length; i += 2)
                    lookup[Map[i]] = Map[i + 1];
                _lookup = lookup;
            }

            return _lookup;
        }
    }
}

/// <summary>Base of the directories that describe the binary blocks of the Sony maker note.</summary>
/// <remarks>The blocks and the offsets in them are as ExifTool describes them. Values that depend on the camera model are only read for those models.</remarks>
public abstract class SonyBinaryDirectory : Directory
{
    private readonly IReadOnlyList<SonyField> _fields;

    internal SonyBinaryDirectory(Dictionary<int, string> tagNameMap, IReadOnlyList<SonyField> fields) : base(tagNameMap)
    {
        _fields = fields;
    }

    /// <summary>The directories of the nested tables of this block.</summary>
    internal List<SonyBinaryDirectory> Children { get; } = [];

    internal IEnumerable<SonyField> GetFields(int tag) => _fields.Where(f => f.Tag == tag && f.Nested is null);

    internal virtual void Read(byte[] data, string? model, bool bigEndian, SonyState state)
    {
        model = (model ?? "").TrimEnd('\0', ' ');
        state.Model = model;
        foreach (var field in _fields)
        {
            if (field.Condition is not null && !field.Condition(model, state))
                continue;

            if (field.Nested is { } create)
            {
                if (field.Offset < 0 || field.Offset >= data.Length)
                    continue;
                var length = field.NestedLength > 0 ? Math.Min(field.NestedLength, data.Length - field.Offset) : data.Length - field.Offset;
                var child = create();
                child.Read(data.AsSpan(field.Offset, length).ToArray(), model, bigEndian, state);
                if (child.Tags.Count != 0)
                    Children.Add(child);
                continue;
            }

            if (ReadValue(data, field, bigEndian, state) is { } value)
                Set(field.Tag, value);
        }
    }

    private static int SizeOf(SonyFormat format) => format switch
    {
        SonyFormat.Int8U or SonyFormat.Int8S => 1,
        SonyFormat.Int16U or SonyFormat.Int16S => 2,
        _ => 4,
    };

    private static object? ReadValue(byte[] data, SonyField field, bool bigEndian, SonyState state)
    {
        if (field.Format == SonyFormat.String)
        {
            if (field.Offset + field.Count > data.Length)
                return null;
            var text = Encoding.ASCII.GetString(data, field.Offset, field.Count);
            var end = text.IndexOf('\0');
            text = (end >= 0 ? text.Substring(0, end) : text).Trim();
            if (field.State is { } textKey)
                state.Set(textKey, text);
            return text.Length == 0 || field.StateOnly ? null : text;
        }

        if (field.Format == SonyFormat.Rational32U)
        {
            if (field.Offset < 0 || field.Offset + 4 > data.Length)
                return null;
            var numerator = bigEndian ? BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(field.Offset)) : BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(field.Offset));
            var denominator = bigEndian ? BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(field.Offset + 2)) : BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(field.Offset + 2));
            if (denominator == 0 || field.StateOnly)
                return null;
            var ratio = (double)numerator / denominator;
            return ratio == Math.Floor(ratio) ? (int)ratio : ratio;
        }

        var size = SizeOf(field.Format);
        if (field.Offset < 0 || field.Offset + size * field.Count > data.Length)
            return null;

        long Read(int index)
        {
            var span = data.AsSpan(field.Offset + index * size);
            return field.Format switch
            {
                SonyFormat.Int8U => span[0],
                SonyFormat.Int8S => (sbyte)span[0],
                SonyFormat.Int16U => bigEndian ? BinaryPrimitives.ReadUInt16BigEndian(span) : BinaryPrimitives.ReadUInt16LittleEndian(span),
                SonyFormat.Int16S => bigEndian ? BinaryPrimitives.ReadInt16BigEndian(span) : BinaryPrimitives.ReadInt16LittleEndian(span),
                SonyFormat.Int32U => bigEndian ? BinaryPrimitives.ReadUInt32BigEndian(span) : BinaryPrimitives.ReadUInt32LittleEndian(span),
                _ => bigEndian ? BinaryPrimitives.ReadInt32BigEndian(span) : BinaryPrimitives.ReadInt32LittleEndian(span),
            };
        }

        object? Convert(long raw)
        {
            if (field.Mask != 0)
            {
                raw &= field.Mask;
                var mask = field.Mask;
                while ((mask & 1) == 0)
                {
                    mask >>= 1;
                    raw >>= 1;
                }
            }

            double value = raw;
            if (field.State is { } key)
                state.Set(key, field.StateConvert is null ? value : field.StateConvert(value));
            if (field.Hide is { } hide && hide(value, state))
                return null!;
            if (field.StateOnly)
                return null!;
            if (field.Convert is not null)
                value = field.Convert(value);
            switch (field.Op)
            {
                case SonyOp.Add:
                    value += field.Operand;
                    break;
                case SonyOp.Multiply:
                    value *= field.Operand;
                    break;
                case SonyOp.Divide:
                    value /= field.Operand;
                    break;
            }

            if (value == Math.Floor(value) && Math.Abs(value) < int.MaxValue)
                return (int)value;
            if (value == Math.Floor(value))
                return (long)value;
            return value;
        }

        if (field.Count == 1)
            return Convert(Read(0));

        if (field.Hide is { } hideArray && hideArray(0, state))
            return null;
        if (field.StateOnly)
            return null;

        var values = new long[field.Count];
        for (var i = 0; i < values.Length; i++)
            values[i] = Read(i);
        if (field.FaceReorder && values.Length == 4)
            return new[] { (int)values[1] * 15, (int)values[0] * 15, (int)values[3] * 15, (int)values[2] * 15 };
        return values.Select(v => System.Convert.ToInt32(Math.Max(int.MinValue, Math.Min(int.MaxValue, v)), CultureInfo.InvariantCulture)).ToArray();
    }

    internal static bool Matches(string text, string pattern, RegexOptions options = RegexOptions.None) => Regex.IsMatch(text, pattern, options);

    /// <summary>Tests the bytes of a block as ExifTool does, with every byte as a character.</summary>
    internal static bool MatchesBytes(byte[] data, string pattern, RegexOptions options = RegexOptions.None)
        => Regex.IsMatch(Encoding.GetEncoding(28591).GetString(data), pattern, options);
}

/// <summary>Provides human-readable descriptions of the values of a <see cref="SonyBinaryDirectory"/>.</summary>
public sealed class SonyBinaryDescriptor<T>(T directory) : TagDescriptor<T>(directory)
    where T : SonyBinaryDirectory
{
    public override string? GetDescription(int tagType)
    {
        var field = Directory.GetFields(tagType).FirstOrDefault(f => Directory.ContainsTag(tagType));
        if (field is null || Directory.GetObject(tagType) is not { } value)
            return base.GetDescription(tagType);

        var key = value switch
        {
            int[] array => string.Join(" ", array.Select(v => v.ToString(CultureInfo.InvariantCulture))),
            double d => d.ToString("0.######", CultureInfo.InvariantCulture),
            IFormattable number => number.ToString(null, CultureInfo.InvariantCulture),
            _ => value.ToString() ?? "",
        };

        if (field.Lookup is { } lookup)
        {
            if (lookup.TryGetValue(key, out var text))
                return text;
            if (field.FocusStatus && value is int focus)
                return focus < 0 ? $"Front Focus ({focus})" : $"Back Focus (+{focus})";
            if (field.OtherRaw)
                return key;
            return field.Hex && value is int n ? $"Unknown (0x{n:x})" : $"Unknown ({key})";
        }

        if (field.PrintFormat is { } format && TryDouble(value) is { } number2)
            return Sprintf(format, number2);

        if (field.SignedPlus && TryDouble(value) is { } number3)
            return number3 > 0 ? "+" + key : key;

        return value is string or int[] ? null : key;
    }

    private static double? TryDouble(object value) => value switch
    {
        int i => i,
        long l => l,
        double d => d,
        _ => null,
    };

    // Formats like Perl does for a single %d, %f or %x conversion in the text.
    private static string Sprintf(string format, double value)
    {
        return Regex.Replace(format, @"%(\+?)(0?)(\d*)(?:\.(\d+))?([dfxXs])", match =>
        {
            var plus = match.Groups[1].Value.Length > 0;
            var width = match.Groups[3].Value.Length > 0 ? int.Parse(match.Groups[3].Value, CultureInfo.InvariantCulture) : 0;
            var precision = match.Groups[4].Value.Length > 0 ? int.Parse(match.Groups[4].Value, CultureInfo.InvariantCulture) : -1;
            var pad = match.Groups[2].Value.Length > 0 ? '0' : ' ';
            string text;
            switch (match.Groups[5].Value[0])
            {
                case 'f':
                    text = value.ToString("F" + (precision < 0 ? 6 : precision), CultureInfo.InvariantCulture);
                    break;
                case 'x':
                    text = ((long)value).ToString("x" + Math.Max(precision, 0), CultureInfo.InvariantCulture);
                    break;
                case 'X':
                    text = ((long)value).ToString("X" + Math.Max(precision, 0), CultureInfo.InvariantCulture);
                    break;
                case 's':
                    text = value.ToString(CultureInfo.InvariantCulture);
                    break;
                default:
                    text = ((long)value).ToString(precision > 0 ? "D" + precision : "D", CultureInfo.InvariantCulture);
                    break;
            }

            if (plus && value >= 0)
                text = "+" + text;
            return text.PadLeft(width, pad);
        });
    }
}
