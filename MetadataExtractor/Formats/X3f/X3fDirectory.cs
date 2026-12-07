// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MetadataExtractor.Formats.X3f;

/// <summary>The header and properties of a Sigma or Foveon X3F file.</summary>
public sealed class X3fDirectory : Directory
{
    public const int TagImageUniqueId = 1;
    public const int TagImageWidth = 2;
    public const int TagImageHeight = 3;
    public const int TagMake = 4;
    public const int TagModel = 5;
    public const int TagSerialNumber = 6;
    public const int TagFirmwareVersion = 7;
    public const int TagDateTimeOriginal = 8;

    private static readonly Dictionary<int, string> _tagNameMap = new()
    {
        { TagImageUniqueId, "Image Unique ID" },
        { TagImageWidth, "Image Width" },
        { TagImageHeight, "Image Height" },
        { TagMake, "Make" },
        { TagModel, "Model" },
        { TagSerialNumber, "Serial Number" },
        { TagFirmwareVersion, "Firmware Version" },
        { TagDateTimeOriginal, "Date/Time Original" },
    };

    public X3fDirectory() : base(_tagNameMap)
    {
        SetDescriptor(new TagDescriptor<X3fDirectory>(this));
    }

    public override string Name => "Sigma X3F";
}
