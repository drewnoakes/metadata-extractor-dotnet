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
    public const int TagOwnerName = 12;
    public const int TagFirmwareVersion = 13;
    public const int TagRomOperationMode = 14;
    public const int TagImageType = 15;
    public const int TagOriginalFileName = 16;
    public const int TagThumbnailFileName = 17;
    public const int TagFileDescription = 18;
    public const int TagFileNumber = 19;
    public const int TagModelId = 20;
    public const int TagBaseIso = 21;
    public const int TagColorTemperature = 22;
    public const int TagColorSpace = 23;
    public const int TagRawJpgQuality = 24;
    public const int TagRawJpgSize = 25;
    public const int TagRawJpgWidth = 26;
    public const int TagRawJpgHeight = 27;
    public const int TagFocalType = 28;
    public const int TagFocalLength = 29;
    public const int TagFocalPlaneXSize = 30;
    public const int TagFocalPlaneYSize = 31;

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
        { TagOwnerName, "Owner Name" },
        { TagFirmwareVersion, "Firmware Version" },
        { TagRomOperationMode, "ROM Operation Mode" },
        { TagImageType, "Image Type" },
        { TagOriginalFileName, "Original File Name" },
        { TagThumbnailFileName, "Thumbnail File Name" },
        { TagFileDescription, "File Description" },
        { TagFileNumber, "File Number" },
        { TagModelId, "Canon Model ID" },
        { TagBaseIso, "Base ISO" },
        { TagColorTemperature, "Color Temperature" },
        { TagColorSpace, "Color Space" },
        { TagRawJpgQuality, "Raw Jpg Quality" },
        { TagRawJpgSize, "Raw Jpg Size" },
        { TagRawJpgWidth, "Raw Jpg Width" },
        { TagRawJpgHeight, "Raw Jpg Height" },
        { TagFocalType, "Focal Type" },
        { TagFocalLength, "Focal Length" },
        { TagFocalPlaneXSize, "Focal Plane X Size" },
        { TagFocalPlaneYSize, "Focal Plane Y Size" },
    };

    public CrwDirectory() : base(_tagNameMap)
    {
        SetDescriptor(new CrwDescriptor(this));
    }

    public override string Name => "Canon CRW";
}
