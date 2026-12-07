// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MetadataExtractor.Formats.Exif.Makernotes;

/// <summary>
/// The maker note of Motorola phones, which starts with "MOT" and a NUL byte.
/// </summary>
/// <remarks>
/// https://exiftool.org/TagNames/Motorola.html
/// </remarks>
public sealed class MotorolaMakernoteDirectory : Directory
{
    public const int TagSerialNumber = 0x5501;

    private static readonly Dictionary<int, string> _tagNameMap = new()
    {
        { TagSerialNumber, "Serial Number" },
    };

    public MotorolaMakernoteDirectory() : base(_tagNameMap)
    {
    }

    public override string Name => "Motorola Makernote";
}
