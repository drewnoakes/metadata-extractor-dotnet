// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MetadataExtractor.Formats.Asf;

/// <summary>The header object of an ASF (WMV, WMA) file.</summary>
public sealed class AsfDirectory : Directory
{
    public const int TagCreationDate = 1;
    public const int TagTitle = 2;
    public const int TagAuthor = 3;
    public const int TagCopyright = 4;
    public const int TagDescription = 5;
    public const int TagImageWidth = 6;
    public const int TagImageHeight = 7;

    private static readonly Dictionary<int, string> _tagNameMap = new()
    {
        { TagCreationDate, "Creation Date" },
        { TagTitle, "Title" },
        { TagAuthor, "Author" },
        { TagCopyright, "Copyright" },
        { TagDescription, "Description" },
        { TagImageWidth, "Image Width" },
        { TagImageHeight, "Image Height" },
    };

    public AsfDirectory() : base(_tagNameMap)
    {
        SetDescriptor(new TagDescriptor<AsfDirectory>(this));
    }

    public override string Name => "ASF";
}
