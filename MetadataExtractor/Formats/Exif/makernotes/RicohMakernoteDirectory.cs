// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MetadataExtractor.Formats.Exif.Makernotes;

/// <summary>Describes tags specific to Ricoh cameras.</summary>
/// <author>Drew Noakes https://drewnoakes.com</author>
public class RicohMakernoteDirectory : Directory
{
    public const int TagMakernoteDataType = 0x0001;
    public const int TagVersion = 0x0002;
    public const int TagSerialNumber = 0x0005;
    public const int TagPrintImageMatchingInfo = 0x0E00;
    public const int TagRicohCameraInfoMakernoteSubIfdPointer = 0x2001;
    public const int TagRecordingFormat = 0x1000;
    public const int TagDriveMode = 0x1002;
    public const int TagFocusMode = 0x1006;
    public const int TagAutoBracketing = 0x1007;
    public const int TagMacroMode = 0x1009;
    public const int TagFlashMode = 0x100A;
    public const int TagFlashExposureComp = 0x100B;
    public const int TagManualFlashOutput = 0x100C;
    public const int TagFullPressSnap = 0x100D;
    public const int TagDynamicRangeExpansion = 0x100E;
    public const int TagNoiseReduction = 0x100F;
    public const int TagImageEffects = 0x1010;
    public const int TagVignetting = 0x1011;
    public const int TagContrast = 0x1012;
    public const int TagSaturation = 0x1013;
    public const int TagSharpness = 0x1014;
    public const int TagToningEffect = 0x1015;
    public const int TagHueAdjust = 0x1016;
    public const int TagWideAdapter = 0x1017;
    public const int TagCropMode = 0x1018;
    public const int TagNDFilter = 0x1019;
    public const int TagWbBracketShotNumber = 0x101A;
    public const int TagAFStatus = 0x1200;
    public const int TagAFAreaXPosition1 = 0x1201;
    public const int TagAFAreaYPosition1 = 0x1202;
    public const int TagAFAreaXPosition = 0x1203;
    public const int TagAFAreaYPosition = 0x1204;
    public const int TagAFAreaMode = 0x1205;
    public const int TagColorTempKelvin = 0x1307;
    public const int TagColorTemperature = 0x1308;
    public const int TagFocalLength = 0x1500;
    public const int TagSensorWidth = 0x1601;
    public const int TagSensorHeight = 0x1602;
    public const int TagCroppedImageWidth = 0x1603;
    public const int TagCroppedImageHeight = 0x1604;

    private static readonly Dictionary<int, string> _tagNameMap = new()
    {
        { TagMakernoteDataType, "Makernote Data Type" },
        { TagVersion, "Version" },
        { TagSerialNumber, "Serial Number" },
        { TagPrintImageMatchingInfo, "Print Image Matching (PIM) Info" },
        { TagRicohCameraInfoMakernoteSubIfdPointer, "Ricoh Camera Info Makernote Sub-IFD" },
        { TagRecordingFormat, "Recording Format" },
        { TagDriveMode, "Drive Mode" },
        { TagFocusMode, "Focus Mode" },
        { TagAutoBracketing, "Auto Bracketing" },
        { TagMacroMode, "Macro Mode" },
        { TagFlashMode, "Flash Mode" },
        { TagFlashExposureComp, "Flash Exposure Compensation" },
        { TagManualFlashOutput, "Manual Flash Output" },
        { TagFullPressSnap, "Full Press Snap" },
        { TagDynamicRangeExpansion, "Dynamic Range Expansion" },
        { TagNoiseReduction, "Noise Reduction" },
        { TagImageEffects, "Image Effects" },
        { TagVignetting, "Vignetting" },
        { TagContrast, "Contrast" },
        { TagSaturation, "Saturation" },
        { TagSharpness, "Sharpness" },
        { TagToningEffect, "Toning Effect" },
        { TagHueAdjust, "Hue Adjust" },
        { TagWideAdapter, "Wide Adapter" },
        { TagCropMode, "Crop Mode" },
        { TagNDFilter, "ND Filter" },
        { TagWbBracketShotNumber, "WB Bracket Shot Number" },
        { TagAFStatus, "AF Status" },
        { TagAFAreaXPosition1, "AF Area X Position 1" },
        { TagAFAreaYPosition1, "AF Area Y Position 1" },
        { TagAFAreaXPosition, "AF Area X Position" },
        { TagAFAreaYPosition, "AF Area Y Position" },
        { TagAFAreaMode, "AF Area Mode" },
        { TagColorTempKelvin, "Color Temperature (Kelvin)" },
        { TagColorTemperature, "Color Temperature" },
        { TagFocalLength, "Focal Length" },
        { TagSensorWidth, "Sensor Width" },
        { TagSensorHeight, "Sensor Height" },
        { TagCroppedImageWidth, "Cropped Image Width" },
        { TagCroppedImageHeight, "Cropped Image Height" }
    };

    public RicohMakernoteDirectory() : base(_tagNameMap)
    {
        SetDescriptor(new RicohMakernoteDescriptor(this));
    }

    public override string Name => "Ricoh Makernote";
}
