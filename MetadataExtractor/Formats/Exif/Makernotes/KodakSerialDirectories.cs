// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using System.Text;

namespace MetadataExtractor.Formats.Exif.Makernotes;

/// <summary>
/// Kodak maker notes that start with the serial number (ExifTool "Kodak Type7"). Confirmed serial numbers have the
/// format KXXXX########. Other strings that look like one are accepted, as in ExifTool.
/// </summary>
public sealed class KodakType7MakernoteDirectory : Directory
{
    public const int TagSerialNumber = 0;

    internal const int SerialNumberLength = 16;

    private static readonly Dictionary<int, string> _tagNameMap = new()
    {
        { TagSerialNumber, "Serial Number" },
    };

    public KodakType7MakernoteDirectory() : base(_tagNameMap)
    {
    }

    public override string Name => "Kodak Type 7 Makernote";

    /// <summary>Reads the serial number from the start of the note, or returns null if the note doesn't start with one.</summary>
    internal static KodakType7MakernoteDirectory? TryRead(IndexedReader reader, int offset)
    {
        var length = (int)Math.Min(SerialNumberLength + 1, reader.Length - offset);
        if (length <= 4)
            return null;

        var text = Encoding.ASCII.GetString(reader.GetBytes(offset, length));

        if (!System.Text.RegularExpressions.Regex.IsMatch(text, @"^[CK][A-Z\d]{3} ?[A-Z\d]{1,2}\d{2}[A-Z\d]\d{4}[ \0]"))
            return null;

        var serial = text.Substring(0, Math.Min(text.Length, SerialNumberLength)).TrimEnd('\0', ' ');
        if (serial.Length == 0)
            return null;

        var directory = new KodakType7MakernoteDirectory();
        directory.Set(TagSerialNumber, new StringValue(Encoding.ASCII.GetBytes(serial), Encoding.ASCII));
        return directory;
    }
}

/// <summary>The IFD that Kodak KDC files point to from tag 0xFE00 of IFD0.</summary>
public sealed class KodakKdcDirectory : Directory
{
    public const int TagSerialNumber = 0xFA00;

    private static readonly Dictionary<int, string> _tagNameMap = new()
    {
        { TagSerialNumber, "Serial Number" },
    };

    public KodakKdcDirectory() : base(_tagNameMap)
    {
    }

    public override string Name => "Kodak KDC";
}
