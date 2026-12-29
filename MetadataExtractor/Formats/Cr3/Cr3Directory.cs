// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MetadataExtractor.Formats.Cr3;

/// <summary>Canon CR3 container metadata, including compressor version and embedded image dimensions.</summary>
/// <remarks>File-type brands and camera metadata remain in their QuickTime, Exif and Canon makernote directories.</remarks>
public sealed class Cr3Directory : Directory
{
    public const int TagCompressorVersion = 1;
    public const int TagThumbnailWidth = 2;
    public const int TagThumbnailHeight = 3;
    public const int TagPreviewWidth = 4;
    public const int TagPreviewHeight = 5;

    private static readonly Dictionary<int, string> _tagNameMap = new()
    {
        { TagCompressorVersion, "Compressor Version" },
        { TagThumbnailWidth, "Thumbnail Width" },
        { TagThumbnailHeight, "Thumbnail Height" },
        { TagPreviewWidth, "Preview Width" },
        { TagPreviewHeight, "Preview Height" }
    };

    public Cr3Directory() : base(_tagNameMap)
    {
        SetDescriptor(new TagDescriptor<Cr3Directory>(this));
    }

    public override string Name => "CR3";
}
