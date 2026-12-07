// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MetadataExtractor.Formats.Pdf;

/// <summary>The document information dictionary of a PDF file.</summary>
public sealed class PdfDirectory : Directory
{
    public const int TagTitle = 1;
    public const int TagAuthor = 2;
    public const int TagSubject = 3;
    public const int TagKeywords = 4;
    public const int TagCreator = 5;
    public const int TagProducer = 6;
    public const int TagCreationDate = 7;
    public const int TagModifyDate = 8;

    private static readonly Dictionary<int, string> _tagNameMap = new()
    {
        { TagTitle, "Title" },
        { TagAuthor, "Author" },
        { TagSubject, "Subject" },
        { TagKeywords, "Keywords" },
        { TagCreator, "Creator" },
        { TagProducer, "Producer" },
        { TagCreationDate, "Creation Date" },
        { TagModifyDate, "Modify Date" },
    };

    public PdfDirectory() : base(_tagNameMap)
    {
        SetDescriptor(new TagDescriptor<PdfDirectory>(this));
    }

    public override string Name => "PDF";
}
