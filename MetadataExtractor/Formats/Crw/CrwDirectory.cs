// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MetadataExtractor.Formats.Crw;

/// <summary>The CIFF heap records of a Canon CRW file.</summary>
public sealed class CrwDirectory : Directory
{
    public const int TagMake = 1;
    public const int TagModel = 2;
    public const int TagSerialNumber = 3;
    public const int TagUserComment = 4;
    public const int TagDateTimeOriginal = 5;
    public const int TagImageWidth = 6;
    public const int TagImageHeight = 7;
    public const int TagThumbnailOffset = 8;
    public const int TagThumbnailLength = 9;
    public const int TagJpgFromRawOffset = 10;
    public const int TagJpgFromRawLength = 11;

    private static readonly Dictionary<int, string> _tagNameMap = new()
    {
        { TagMake, "Make" },
        { TagModel, "Model" },
        { TagSerialNumber, "Serial Number" },
        { TagUserComment, "User Comment" },
        { TagDateTimeOriginal, "Date/Time Original" },
        { TagImageWidth, "Image Width" },
        { TagImageHeight, "Image Height" },
        { TagThumbnailOffset, "Thumbnail Offset" },
        { TagThumbnailLength, "Thumbnail Length" },
        { TagJpgFromRawOffset, "Jpg From Raw Offset" },
        { TagJpgFromRawLength, "Jpg From Raw Length" },
    };

    public CrwDirectory() : base(_tagNameMap)
    {
        SetDescriptor(new TagDescriptor<CrwDirectory>(this));
    }

    public override string Name => "Canon CRW";
}
