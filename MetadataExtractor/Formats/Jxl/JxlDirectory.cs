// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MetadataExtractor.Formats.Jxl;

/// <summary>The codestream header of a JPEG XL file.</summary>
public sealed class JxlDirectory : Directory
{
    public const int TagImageWidth = 1;
    public const int TagImageHeight = 2;
    public const int TagOrientation = 3;

    private static readonly Dictionary<int, string> _tagNameMap = new()
    {
        { TagImageWidth, "Image Width" },
        { TagImageHeight, "Image Height" },
        { TagOrientation, "Orientation" },
    };

    public JxlDirectory() : base(_tagNameMap)
    {
        SetDescriptor(new TagDescriptor<JxlDirectory>(this));
    }

    public override string Name => "JPEG XL";
}
