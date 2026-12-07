// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MetadataExtractor.Formats.RealMedia;

/// <summary>The content description of a RealMedia file.</summary>
public sealed class RealMediaDirectory : Directory
{
    public const int TagTitle = 1;
    public const int TagAuthor = 2;
    public const int TagCopyright = 3;
    public const int TagComment = 4;

    private static readonly Dictionary<int, string> _tagNameMap = new()
    {
        { TagTitle, "Title" },
        { TagAuthor, "Author" },
        { TagCopyright, "Copyright" },
        { TagComment, "Comment" },
    };

    public RealMediaDirectory() : base(_tagNameMap)
    {
        SetDescriptor(new TagDescriptor<RealMediaDirectory>(this));
    }

    public override string Name => "RealMedia";
}
