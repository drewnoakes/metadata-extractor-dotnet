// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MetadataExtractor.Formats.Mpeg;

/// <summary>The video sequence header of an MPEG-1 or MPEG-2 stream.</summary>
public sealed class MpegVideoDirectory : Directory
{
    public const int TagImageWidth = 1;
    public const int TagImageHeight = 2;

    private static readonly Dictionary<int, string> _tagNameMap = new()
    {
        { TagImageWidth, "Image Width" },
        { TagImageHeight, "Image Height" },
    };

    public MpegVideoDirectory() : base(_tagNameMap)
    {
        SetDescriptor(new TagDescriptor<MpegVideoDirectory>(this));
    }

    public override string Name => "MPEG Video";
}
