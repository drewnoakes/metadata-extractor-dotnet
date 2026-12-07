// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MetadataExtractor.Formats.Exif.Makernotes;

/// <summary>Describes tags specific to Sigma / Foveon cameras.</summary>
/// <author>Drew Noakes https://drewnoakes.com</author>
public class SigmaMakernoteDirectory : Directory
{
    public const int TagSerialNumber = 0x2;
    public const int TagDriveMode = 0x3;
    public const int TagResolutionMode = 0x4;
    public const int TagAutoFocusMode = 0x5;
    public const int TagFocusSetting = 0x6;
    public const int TagWhiteBalance = 0x7;
    public const int TagExposureMode = 0x8;
    public const int TagMeteringMode = 0x9;
    public const int TagLensRange = 0xa;
    public const int TagColorSpace = 0xb;
    public const int TagExposure = 0xc;
    public const int TagContrast = 0xd;
    public const int TagShadow = 0xe;
    public const int TagHighlight = 0xf;
    public const int TagSaturation = 0x10;
    public const int TagSharpness = 0x11;
    public const int TagFillLight = 0x12;
    public const int TagColorAdjustment = 0x14;
    public const int TagAdjustmentMode = 0x15;
    public const int TagQuality = 0x16;
    public const int TagFirmware = 0x17;
    public const int TagSoftware = 0x18;
    public const int TagAutoBracket = 0x19;

    public const int TagFileFormat = 0x0026;
    public const int TagLensType = 0x0027;
    public const int TagLensFocalRange = 0x002a;
    public const int TagLensMaxApertureRange = 0x002b;
    public const int TagColorMode = 0x002c;
    public const int TagPictureMode = 0x003d;
    public const int TagExposureCompensation = 0x0047;
    public const int TagFirmware2 = 0x0057;
    public const int TagDigitalFilter = 0x0059;
    public const int TagCameraModelName = 0x0084;
    public const int TagIso = 0x0086;
    public const int TagQuattroResolutionMode = 0x0087;
    public const int TagQuattroWhiteBalance = 0x0088;
    public const int TagQuattroFirmware = 0x008c;
    public const int TagPictureModeStrength = 0x0113;
    public const int TagCameraCalibration = 0x011f;
    public const int TagFade = 0x0138;
    public const int TagVignette = 0x0139;

    private static readonly Dictionary<int, string> _tagNameMap = new()
    {
        { TagFileFormat, "File Format" },
        { TagLensType, "Lens Type" },
        { TagLensFocalRange, "Lens Focal Range" },
        { TagLensMaxApertureRange, "Lens Max Aperture Range" },
        { TagColorMode, "Color Mode" },
        { TagPictureMode, "Picture Mode" },
        { TagExposureCompensation, "Exposure Compensation" },
        { TagFirmware2, "Firmware 2" },
        { TagDigitalFilter, "Digital Filter" },
        { TagCameraModelName, "Camera Model Name" },
        { TagIso, "ISO" },
        { TagQuattroResolutionMode, "Resolution Mode (Quattro)" },
        { TagQuattroWhiteBalance, "White Balance (Quattro)" },
        { TagQuattroFirmware, "Firmware (Quattro)" },
        { TagPictureModeStrength, "Picture Mode Strength" },
        { TagCameraCalibration, "Camera Calibration" },
        { TagFade, "Fade" },
        { TagVignette, "Vignette" },
        { TagSerialNumber, "Serial Number" },
        { TagDriveMode, "Drive Mode" },
        { TagResolutionMode, "Resolution Mode" },
        { TagAutoFocusMode, "Auto Focus Mode" },
        { TagFocusSetting, "Focus Setting" },
        { TagWhiteBalance, "White Balance" },
        { TagExposureMode, "Exposure Mode" },
        { TagMeteringMode, "Metering Mode" },
        { TagLensRange, "Lens Range" },
        { TagColorSpace, "Color Space" },
        { TagExposure, "Exposure" },
        { TagContrast, "Contrast" },
        { TagShadow, "Shadow" },
        { TagHighlight, "Highlight" },
        { TagSaturation, "Saturation" },
        { TagSharpness, "Sharpness" },
        { TagFillLight, "Fill Light" },
        { TagColorAdjustment, "Color Adjustment" },
        { TagAdjustmentMode, "Adjustment Mode" },
        { TagQuality, "Quality" },
        { TagFirmware, "Firmware" },
        { TagSoftware, "Software" },
        { TagAutoBracket, "Auto Bracket" }
    };

    public SigmaMakernoteDirectory() : base(_tagNameMap)
    {
        SetDescriptor(new SigmaMakernoteDescriptor(this));
    }

    public override string Name => "Sigma Makernote";
}
