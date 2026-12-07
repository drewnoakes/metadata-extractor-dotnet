// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MetadataExtractor.Formats.Exif.Makernotes;

/// <summary>Describes tags specific to Fujifilm cameras.</summary>
/// <author>Drew Noakes https://drewnoakes.com</author>
public class FujifilmMakernoteDirectory : Directory
{
    public const int TagMakernoteVersion = 0x0000;
    public const int TagSerialNumber = 0x0010;
    public const int TagQuality = 0x1000;
    public const int TagSharpness = 0x1001;
    public const int TagWhiteBalance = 0x1002;
    public const int TagColorSaturation = 0x1003;
    public const int TagTone = 0x1004;
    public const int TagColorTemperature = 0x1005;
    public const int TagContrast = 0x1006;
    public const int TagWhiteBalanceFineTune = 0x100a;
    public const int TagNoiseReduction = 0x100b;
    public const int TagHighIsoNoiseReduction = 0x100e;
    public const int TagFlashMode = 0x1010;
    public const int TagFlashEv = 0x1011;
    public const int TagMacro = 0x1020;
    public const int TagFocusMode = 0x1021;
    public const int TagFocusPixel = 0x1023;
    public const int TagSlowSync = 0x1030;
    public const int TagPictureMode = 0x1031;
    public const int TagExrAuto = 0x1033;
    public const int TagExrMode = 0x1034;
    public const int TagAutoBracketing = 0x1100;
    public const int TagSequenceNumber = 0x1101;
    public const int TagFinePixColor = 0x1210;
    public const int TagBlurWarning = 0x1300;
    public const int TagFocusWarning = 0x1301;
    public const int TagAutoExposureWarning = 0x1302;
    public const int TagGeImageSize = 0x1304;
    public const int TagDynamicRange = 0x1400;
    public const int TagFilmMode = 0x1401;
    public const int TagDynamicRangeSetting = 0x1402;
    public const int TagDevelopmentDynamicRange = 0x1403;
    public const int TagMinFocalLength = 0x1404;
    public const int TagMaxFocalLength = 0x1405;
    public const int TagMaxApertureAtMinFocal = 0x1406;
    public const int TagMaxApertureAtMaxFocal = 0x1407;
    public const int TagAutoDynamicRange = 0x140b;
    public const int TagImageNumber = 0x1438;
    public const int TagFacesDetected = 0x4100;
    /// <summary>Left, top, right and bottom coordinates in full-sized image for each face detected.</summary>
    public const int TagFacePositions = 0x4103;
    public const int TagFaceRecInfo = 0x4282;
    public const int TagFileSource = 0x8000;
    public const int TagOrderNumber = 0x8002;
    public const int TagFrameNumber = 0x8003;
    public const int TagParallax = 0xb211;

    public const int TagClarity = 0x100f;
    public const int TagAfMode = 0x1022;
    public const int TagExposureCount = 0x1032;
    public const int TagMultipleExposure = 0x1037;
    public const int TagShadowTone = 0x1040;
    public const int TagHighlightTone = 0x1041;
    public const int TagDigitalZoom = 0x1044;
    public const int TagLensModulationOptimizer = 0x1045;
    public const int TagGrainEffectRoughness = 0x1047;
    public const int TagColorChromeEffect = 0x1048;
    public const int TagBwAdjustment = 0x1049;
    public const int TagBwMagentaGreen = 0x104b;
    public const int TagGrainEffectSize = 0x104c;
    public const int TagCropMode = 0x104d;
    public const int TagColorChromeFxBlue = 0x104e;
    public const int TagShutterType = 0x1050;
    public const int TagCropFlag = 0x1051;
    public const int TagCropTopLeft = 0x1052;
    public const int TagCropSize = 0x1053;
    public const int TagWhiteBalanceBracketing = 0x1102;
    public const int TagPixelShiftShots = 0x1105;
    public const int TagPixelShiftOffset = 0x1106;
    public const int TagCompositeImageMode = 0x1150;
    public const int TagCompositeImageCount1 = 0x1151;
    public const int TagCompositeImageCount2 = 0x1152;
    public const int TagPanoramaAngle = 0x1153;
    public const int TagPanoramaDirection = 0x1154;
    public const int TagAdvancedFilter = 0x1201;
    public const int TagSceneRecognition = 0x1425;
    public const int TagFujiRating = 0x1431;
    public const int TagImageGeneration = 0x1436;
    public const int TagDRangePriority = 0x1443;
    public const int TagDRangePriorityAuto = 0x1444;
    public const int TagDRangePriorityFixed = 0x1445;
    public const int TagFlickerReduction = 0x1446;
    public const int TagFujiModel = 0x1447;
    public const int TagFujiModel2 = 0x1448;
    public const int TagWbRed = 0x144a;
    public const int TagWbGreen = 0x144b;
    public const int TagWbBlue = 0x144c;
    public const int TagRollAngle = 0x144d;
    public const int TagVideoRecordingMode = 0x3803;
    public const int TagPeripheralLighting = 0x3804;
    public const int TagVideoCompression = 0x3806;
    public const int TagFrameRate = 0x3820;
    public const int TagFrameWidth = 0x3821;
    public const int TagFrameHeight = 0x3822;
    public const int TagFullHdHighSpeedRec = 0x3824;
    public const int TagFaceElementSelected = 0x4005;
    public const int TagNumFaceElements = 0x4200;
    public const int TagFaceElementTypes = 0x4201;
    public const int TagFaceElementPositions = 0x4203;

    private static readonly Dictionary<int, string> _tagNameMap = new()
    {
        { TagClarity, "Clarity" },
        { TagAfMode, "AF Mode" },
        { TagExposureCount, "Exposure Count" },
        { TagMultipleExposure, "Multiple Exposure" },
        { TagShadowTone, "Shadow Tone" },
        { TagHighlightTone, "Highlight Tone" },
        { TagDigitalZoom, "Digital Zoom" },
        { TagLensModulationOptimizer, "Lens Modulation Optimizer" },
        { TagGrainEffectRoughness, "Grain Effect Roughness" },
        { TagColorChromeEffect, "Color Chrome Effect" },
        { TagBwAdjustment, "BW Adjustment" },
        { TagBwMagentaGreen, "BW Magenta Green" },
        { TagGrainEffectSize, "Grain Effect Size" },
        { TagCropMode, "Crop Mode" },
        { TagColorChromeFxBlue, "Color Chrome FX Blue" },
        { TagShutterType, "Shutter Type" },
        { TagCropFlag, "Crop Flag" },
        { TagCropTopLeft, "Crop Top Left" },
        { TagCropSize, "Crop Size" },
        { TagWhiteBalanceBracketing, "White Balance Bracketing" },
        { TagPixelShiftShots, "Pixel Shift Shots" },
        { TagPixelShiftOffset, "Pixel Shift Offset" },
        { TagCompositeImageMode, "Composite Image Mode" },
        { TagCompositeImageCount1, "Composite Image Count 1" },
        { TagCompositeImageCount2, "Composite Image Count 2" },
        { TagPanoramaAngle, "Panorama Angle" },
        { TagPanoramaDirection, "Panorama Direction" },
        { TagAdvancedFilter, "Advanced Filter" },
        { TagSceneRecognition, "Scene Recognition" },
        { TagFujiRating, "Rating" },
        { TagImageGeneration, "Image Generation" },
        { TagDRangePriority, "D-Range Priority" },
        { TagDRangePriorityAuto, "D-Range Priority Auto" },
        { TagDRangePriorityFixed, "D-Range Priority Fixed" },
        { TagFlickerReduction, "Flicker Reduction" },
        { TagFujiModel, "Fuji Model" },
        { TagFujiModel2, "Fuji Model 2" },
        { TagWbRed, "WB Red" },
        { TagWbGreen, "WB Green" },
        { TagWbBlue, "WB Blue" },
        { TagRollAngle, "Roll Angle" },
        { TagVideoRecordingMode, "Video Recording Mode" },
        { TagPeripheralLighting, "Peripheral Lighting" },
        { TagVideoCompression, "Video Compression" },
        { TagFrameRate, "Frame Rate" },
        { TagFrameWidth, "Frame Width" },
        { TagFrameHeight, "Frame Height" },
        { TagFullHdHighSpeedRec, "Full HD High Speed Rec" },
        { TagFaceElementSelected, "Face Element Selected" },
        { TagNumFaceElements, "Num Face Elements" },
        { TagFaceElementTypes, "Face Element Types" },
        { TagFaceElementPositions, "Face Element Positions" },
        { TagMakernoteVersion, "Makernote Version" },
        { TagSerialNumber, "Serial Number" },
        { TagQuality, "Quality" },
        { TagSharpness, "Sharpness" },
        { TagWhiteBalance, "White Balance" },
        { TagColorSaturation, "Color Saturation" },
        { TagTone, "Tone (Contrast)" },
        { TagColorTemperature, "Color Temperature" },
        { TagContrast, "Contrast" },
        { TagWhiteBalanceFineTune, "White Balance Fine Tune" },
        { TagNoiseReduction, "Noise Reduction" },
        { TagHighIsoNoiseReduction, "High ISO Noise Reduction" },
        { TagFlashMode, "Flash Mode" },
        { TagFlashEv, "Flash Strength" },
        { TagMacro, "Macro" },
        { TagFocusMode, "Focus Mode" },
        { TagFocusPixel, "Focus Pixel" },
        { TagSlowSync, "Slow Sync" },
        { TagPictureMode, "Picture Mode" },
        { TagExrAuto, "EXR Auto" },
        { TagExrMode, "EXR Mode" },
        { TagAutoBracketing, "Auto Bracketing" },
        { TagSequenceNumber, "Sequence Number" },
        { TagFinePixColor, "FinePix Color Setting" },
        { TagBlurWarning, "Blur Warning" },
        { TagFocusWarning, "Focus Warning" },
        { TagAutoExposureWarning, "AE Warning" },
        { TagGeImageSize, "GE Image Size" },
        { TagDynamicRange, "Dynamic Range" },
        { TagFilmMode, "Film Mode" },
        { TagDynamicRangeSetting, "Dynamic Range Setting" },
        { TagDevelopmentDynamicRange, "Development Dynamic Range" },
        { TagMinFocalLength, "Minimum Focal Length" },
        { TagMaxFocalLength, "Maximum Focal Length" },
        { TagMaxApertureAtMinFocal, "Maximum Aperture at Minimum Focal Length" },
        { TagMaxApertureAtMaxFocal, "Maximum Aperture at Maximum Focal Length" },
        { TagAutoDynamicRange, "Auto Dynamic Range" },
        { TagImageNumber, "Image Number" },
        { TagFacesDetected, "Faces Detected" },
        { TagFacePositions, "Face Positions" },
        { TagFaceRecInfo, "Face Detection Data" },
        { TagFileSource, "File Source" },
        { TagOrderNumber, "Order Number" },
        { TagFrameNumber, "Frame Number" },
        { TagParallax, "Parallax" }
    };

    public FujifilmMakernoteDirectory() : base(_tagNameMap)
    {
        SetDescriptor(new FujifilmMakernoteDescriptor(this));
    }

    public override string Name => "Fujifilm Makernote";
}
