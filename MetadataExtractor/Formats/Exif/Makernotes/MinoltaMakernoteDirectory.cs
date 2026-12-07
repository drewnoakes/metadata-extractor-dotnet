// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MetadataExtractor.Formats.Exif.Makernotes;

/// <summary>Describes tags specific to Konica Minolta cameras (not the Sony models, which use <see cref="SonyType1MakernoteDirectory"/>).</summary>
public sealed class MinoltaMakernoteDirectory : Directory
{
    public const int TagMakerNoteVersion = 0x0000;

    public const int TagCompressedImageSize = 0x0040;
    public const int TagPreviewImageStart = 0x0088;
    public const int TagPreviewImageLength = 0x0089;
    public const int TagSceneMode = 0x0100;
    public const int TagColorMode = 0x0101;
    public const int TagQuality = 0x0102;
    public const int TagFlashExposureComp = 0x0104;
    public const int TagTeleconverter = 0x0105;
    public const int TagImageStabilization = 0x0107;
    public const int TagRawAndJpgRecording = 0x0109;
    public const int TagZoneMatching = 0x010a;
    public const int TagColorTemperature = 0x010b;
    public const int TagLensType = 0x010c;
    public const int TagColorCompensationFilter = 0x0111;
    public const int TagWhiteBalanceFineTune = 0x0112;
    public const int TagWhiteBalance = 0x0115;

    private static readonly Dictionary<int, string> _tagNameMap = new()
    {
        { TagCompressedImageSize, "Compressed Image Size" },
        { TagPreviewImageStart, "Preview Image Start" },
        { TagPreviewImageLength, "Preview Image Length" },
        { TagSceneMode, "Scene Mode" },
        { TagColorMode, "Color Mode" },
        { TagQuality, "Quality" },
        { TagFlashExposureComp, "Flash Exposure Compensation" },
        { TagTeleconverter, "Teleconverter" },
        { TagImageStabilization, "Image Stabilization" },
        { TagRawAndJpgRecording, "Raw And JPG Recording" },
        { TagZoneMatching, "Zone Matching" },
        { TagColorTemperature, "Color Temperature" },
        { TagLensType, "Lens Type" },
        { TagColorCompensationFilter, "Color Compensation Filter" },
        { TagWhiteBalanceFineTune, "White Balance Fine Tune" },
        { TagWhiteBalance, "White Balance" },
        { TagMakerNoteVersion, "Maker Note Version" },
    };

    public MinoltaMakernoteDirectory() : base(_tagNameMap)
    {
        SetDescriptor(new MinoltaMakernoteDescriptor(this));
    }

    public override string Name => "Minolta Makernote";
}
