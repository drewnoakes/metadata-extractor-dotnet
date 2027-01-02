// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MetadataExtractor.Formats.FileType;

/// <author>Drew Noakes https://drewnoakes.com</author>
public class FileTypeDirectory : Directory
{
    public const int TagDetectedFileTypeName = 1;
    public const int TagDetectedFileTypeLongName = 2;
    public const int TagDetectedFileMimeType = 3;
    public const int TagExpectedFileNameExtension = 4;

    private static readonly Dictionary<int, string> _tagNameMap = new()
    {
        { TagDetectedFileTypeName, "Detected File Type Name" },
        { TagDetectedFileTypeLongName, "Detected File Type Long Name" },
        { TagDetectedFileMimeType, "Detected MIME Type" },
        { TagExpectedFileNameExtension, "Expected File Name Extension" },
    };

    public FileTypeDirectory(Util.FileType fileType) : base(_tagNameMap)
    {
        SetDescriptor(new FileTypeDescriptor(this));

        var name = fileType.GetName();

        Set(TagDetectedFileTypeName, name);
        Set(TagDetectedFileTypeLongName, fileType.GetLongName());

        var mimeType = fileType.GetMimeType();
        if (mimeType is not null)
            Set(TagDetectedFileMimeType, mimeType);

        var extension = fileType.GetCommonExtension();
        if (extension is not null)
            Set(TagExpectedFileNameExtension, extension);
    }

    public override string Name => "File Type";

    /// <summary>Gets the short name of the detected file type, or <see langword="null"/> if unavailable.</summary>
    public string? DetectedFileTypeName => this.GetString(TagDetectedFileTypeName);

    /// <summary>Gets the long name of the detected file type, or <see langword="null"/> if unavailable.</summary>
    public string? DetectedFileTypeLongName => this.GetString(TagDetectedFileTypeLongName);

    /// <summary>Gets the MIME type of the detected file, or <see langword="null"/> if unavailable.</summary>
    public string? DetectedFileMimeType => this.GetString(TagDetectedFileMimeType);

    /// <summary>Gets the expected file name extension, without a leading dot, or <see langword="null"/> if unavailable.</summary>
    public string? ExpectedFileNameExtension => this.GetString(TagExpectedFileNameExtension);
}
