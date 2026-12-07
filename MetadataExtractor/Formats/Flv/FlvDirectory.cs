// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MetadataExtractor.Formats.Flv;

/// <summary>The <c>onMetaData</c> script tag of a Flash video file.</summary>
public sealed class FlvDirectory : Directory
{
    public const int TagImageWidth = 1;
    public const int TagImageHeight = 2;

    private static readonly Dictionary<int, string> _tagNameMap = new()
    {
        { TagImageWidth, "Image Width" },
        { TagImageHeight, "Image Height" },
    };

    public FlvDirectory() : base(_tagNameMap)
    {
        SetDescriptor(new TagDescriptor<FlvDirectory>(this));
    }

    public override string Name => "FLV";
}
