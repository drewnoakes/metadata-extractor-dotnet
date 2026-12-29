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

    // Header
    public const int TagFileVersion = 9;
    public const int TagMarkBits = 10;
    public const int TagRotation = 11;
    public const int TagWhiteBalance = 12;
    public const int TagSceneCaptureType = 13;

    // Extended header of versions 2.1 and later
    public const int TagExposureAdjust = 14;
    public const int TagContrast = 15;
    public const int TagShadow = 16;
    public const int TagHighlight = 17;
    public const int TagSaturation = 18;
    public const int TagSharpness = 19;
    public const int TagRedAdjust = 20;
    public const int TagGreenAdjust = 21;
    public const int TagBlueAdjust = 22;
    public const int TagX3FillLight = 23;

    // Properties
    public const int TagMeteringMode = 24;
    public const int TagAFArea = 25;
    public const int TagAFInFocus = 26;
    public const int TagFocusMode = 27;
    public const int TagApertureDisplayed = 28;
    public const int TagFNumber = 29;
    public const int TagBracketShot = 30;
    public const int TagBurstShot = 31;
    public const int TagCameraName = 32;
    public const int TagColorSpace = 33;
    public const int TagDriveMode = 34;
    public const int TagEvalState = 35;
    public const int TagExposureCompensation = 36;
    public const int TagNetExposureCompensation = 37;
    public const int TagIntegrationTime = 38;
    public const int TagFlashMode = 39;
    public const int TagFlashExpComp = 40;
    public const int TagFlashPower = 41;
    public const int TagFlashTtlMode = 42;
    public const int TagFlashType = 43;
    public const int TagFocalLength = 44;
    public const int TagFocalLengthIn35mmFormat = 45;
    public const int TagFocus = 46;
    public const int TagImagerBoardId = 47;
    public const int TagSensorTemperature = 48;
    public const int TagImageBoardId = 49;
    public const int TagIso = 50;
    public const int TagLensApertureRange = 51;
    public const int TagLensFocalRange = 52;
    public const int TagLensType = 53;
    public const int TagExposureProgram = 54;
    public const int TagQuality = 55;
    public const int TagSensorId = 56;
    public const int TagShutterSpeedDisplayed = 57;
    public const int TagExposureTime = 58;
    public const int TagVersionBf = 59;

    public const int TagHeaderWhiteBalance = 62;
    public const int TagHeaderSceneCaptureType = 63;

    // Where the embedded JPEG images are, relative to the start of the file
    public const int TagPreviewImageOffset = 60;
    public const int TagJpgFromRawOffset = 61;
    public const int TagPreviewImageLength = 64;
    public const int TagJpgFromRawLength = 65;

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
        { TagFileVersion, "File Version" },
        { TagMarkBits, "Mark Bits" },
        { TagRotation, "Rotation" },
        { TagWhiteBalance, "White Balance" },
        { TagSceneCaptureType, "Scene Capture Type" },
        { TagExposureAdjust, "Exposure Adjust" },
        { TagContrast, "Contrast" },
        { TagShadow, "Shadow" },
        { TagHighlight, "Highlight" },
        { TagSaturation, "Saturation" },
        { TagSharpness, "Sharpness" },
        { TagRedAdjust, "Red Adjust" },
        { TagGreenAdjust, "Green Adjust" },
        { TagBlueAdjust, "Blue Adjust" },
        { TagX3FillLight, "X3 Fill Light" },
        { TagMeteringMode, "Metering Mode" },
        { TagAFArea, "AF Area" },
        { TagAFInFocus, "AF In Focus" },
        { TagFocusMode, "Focus Mode" },
        { TagApertureDisplayed, "Aperture Displayed" },
        { TagFNumber, "F Number" },
        { TagBracketShot, "Bracket Shot" },
        { TagBurstShot, "Burst Shot" },
        { TagCameraName, "Camera Name" },
        { TagColorSpace, "Color Space" },
        { TagDriveMode, "Drive Mode" },
        { TagEvalState, "Eval State" },
        { TagExposureCompensation, "Exposure Compensation" },
        { TagNetExposureCompensation, "Net Exposure Compensation" },
        { TagIntegrationTime, "Integration Time" },
        { TagFlashMode, "Flash Mode" },
        { TagFlashExpComp, "Flash Exposure Compensation" },
        { TagFlashPower, "Flash Power" },
        { TagFlashTtlMode, "Flash TTL Mode" },
        { TagFlashType, "Flash Type" },
        { TagFocalLength, "Focal Length" },
        { TagFocalLengthIn35mmFormat, "Focal Length In 35mm Format" },
        { TagFocus, "Focus" },
        { TagImagerBoardId, "Imager Board ID" },
        { TagSensorTemperature, "Sensor Temperature" },
        { TagImageBoardId, "Image Board ID" },
        { TagIso, "ISO" },
        { TagLensApertureRange, "Lens Aperture Range" },
        { TagLensFocalRange, "Lens Focal Range" },
        { TagLensType, "Lens Type" },
        { TagExposureProgram, "Exposure Program" },
        { TagQuality, "Quality" },
        { TagSensorId, "Sensor ID" },
        { TagShutterSpeedDisplayed, "Shutter Speed Displayed" },
        { TagExposureTime, "Exposure Time" },
        { TagVersionBf, "Version BF" },
        { TagPreviewImageOffset, "Preview Image Offset" },
        { TagPreviewImageLength, "Preview Image Length" },
        { TagJpgFromRawOffset, "Jpg From Raw Offset" },
        { TagJpgFromRawLength, "Jpg From Raw Length" },
        { TagHeaderWhiteBalance, "White Balance (Header)" },
        { TagHeaderSceneCaptureType, "Scene Capture Type (Header)" },
    };

    public X3fDirectory() : base(_tagNameMap)
    {
        SetDescriptor(new X3fDescriptor(this));
    }

    public override string Name => "Sigma X3F";
}
