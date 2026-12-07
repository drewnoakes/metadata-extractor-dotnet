// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using System.Globalization;
using System.Text.RegularExpressions;

namespace MetadataExtractor.Formats.Exif.Makernotes;

/// <summary>Helpers shared by the binary sub-directories of the Pentax maker note.</summary>
internal static class PentaxBinary
{
    /// <summary>The AF point names that the bits of the AF point masks stand for.</summary>
    public static readonly Dictionary<int, string> AfPointBits = new()
    {
        { 0, "Upper-left" },
        { 1, "Top" },
        { 2, "Upper-right" },
        { 3, "Left" },
        { 4, "Mid-left" },
        { 5, "Center" },
        { 6, "Mid-right" },
        { 7, "Right" },
        { 8, "Lower-left" },
        { 9, "Bottom" },
        { 10, "Lower-right" },
    };

    public static bool ModelMatches(string? model, string pattern) => model is not null && Regex.IsMatch(model, pattern);

    /// <summary>The value of the bits selected by the mask, shifted down to bit zero.</summary>
    public static int Masked(int value, int mask)
    {
        var shift = 0;
        while (mask != 0 && (mask & 1) == 0)
        {
            mask >>= 1;
            shift++;
        }

        return (value >> shift) & mask;
    }

    public static int ReadUInt16Be(IndexedReader reader, int index) => (reader.GetByte(index) << 8) | reader.GetByte(index + 1);

    public static int ReadInt16Be(IndexedReader reader, int index) => (short)ReadUInt16Be(reader, index);

    public static long ReadUInt32Be(IndexedReader reader, int index)
        => ((long)ReadUInt16Be(reader, index) << 16) | (uint)ReadUInt16Be(reader, index + 2);

    /// <summary>Converts the hexadecimal based exposure values of Pentax cameras (8 steps per EV) to a number of EV.</summary>
    public static double PentaxEv(int value)
    {
        double v = value;
        if ((value & 0x01) != 0)
        {
            var sign = value < 0 ? -1 : 1;
            var fraction = (value * sign) & 0x07;
            if (fraction == 0x03)
                v += sign * (8.0 / 3 - fraction);
            else if (fraction == 0x05)
                v += sign * (16.0 / 3 - fraction);
        }

        return v / 8;
    }

    /// <summary>Formats an exposure time in seconds like a camera would, as "1/250" or "2.5".</summary>
    public static string FormatExposureTime(double seconds)
    {
        if (seconds is < 0.25001 and > 0)
            return FormattableString.Invariant($"1/{(int)(0.5 + 1 / seconds)}");

        var text = seconds.ToString("0.0", CultureInfo.InvariantCulture);
        return text.EndsWith(".0", StringComparison.Ordinal) ? text.Substring(0, text.Length - 2) : text;
    }

    public static string FormatNumber(double value) => value.ToString(CultureInfo.InvariantCulture);

    public static string FormatSigned(double value) => value == 0 ? "0" : value.ToString("+0.0;-0.0", CultureInfo.InvariantCulture);

    /// <summary>Lists the names of the bits that are set, like ExifTool does for its BITMASK conversions.</summary>
    public static string DescribeBitmask(int value, string? zeroDescription, Dictionary<int, string> bits)
    {
        if (value == 0)
            return zeroDescription ?? "(none)";

        var names = new List<string>();
        for (var bit = 0; bit < 32; bit++)
        {
            if (((value >> bit) & 1) != 0)
                names.Add(bits.TryGetValue(bit, out var name) ? name : $"[{bit}]");
        }

        return string.Join(", ", names);
    }

    public static string? Lookup(Directory directory, int tagType, Dictionary<int, string> table)
    {
        return directory.TryGetInt32(tagType, out var value)
            ? table.TryGetValue(value, out var description) ? description : $"Unknown ({value})"
            : null;
    }

    public static string? Bitmask(Directory directory, int tagType, string? zeroDescription, Dictionary<int, string> bits)
    {
        return directory.TryGetInt32(tagType, out var value) ? DescribeBitmask(value, zeroDescription, bits) : null;
    }

    public static string? Hex(Directory directory, int tagType)
    {
        return directory.TryGetInt32(tagType, out var value) ? FormattableString.Invariant($"0x{value:x2}") : null;
    }

    public static string? FormatAperture(Directory directory, int tagType, string format)
    {
        // The aperture is stored as 16 steps per doubling of the F number, relative to F1 at 68
        return directory.TryGetInt32(tagType, out var value)
            ? Math.Pow(2, (value - 68) / 16.0).ToString(format, CultureInfo.InvariantCulture)
            : null;
    }

    public static string? FormatShutterSpeed(Directory directory, int tagType, int bias)
    {
        return directory.TryGetInt32(tagType, out var value)
            ? FormatExposureTime(24 * Math.Pow(2, -(value - bias) / 8.0))
            : null;
    }

    public static string? FormatIso(Directory directory, int tagType)
    {
        return directory.TryGetInt32(tagType, out var value)
            ? ((int)(100 * Math.Pow(2, (value - 32) / 8.0) + 0.5)).ToString(CultureInfo.InvariantCulture)
            : null;
    }

    public static string? OffOn(Directory directory, int tagType, string off = "Off", string on = "On")
    {
        return directory.TryGetInt32(tagType, out var value)
            ? value switch { 0 => off, 1 => on, _ => $"Unknown ({value})" }
            : null;
    }
}
