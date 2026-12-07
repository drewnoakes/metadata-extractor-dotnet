// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MetadataExtractor.Formats.Jpeg2000;

/// <summary>The image header of a JPEG 2000 file or codestream.</summary>
public sealed class Jpeg2000Directory : Directory
{
    public const int TagImageWidth = 1;
    public const int TagImageHeight = 2;
    public const int TagComment = 3;

    private static readonly Dictionary<int, string> _tagNameMap = new()
    {
        { TagImageWidth, "Image Width" },
        { TagImageHeight, "Image Height" },
        { TagComment, "Comment" },
    };

    public Jpeg2000Directory() : base(_tagNameMap)
    {
        SetDescriptor(new TagDescriptor<Jpeg2000Directory>(this));
    }

    public override string Name => "JPEG 2000";
}
