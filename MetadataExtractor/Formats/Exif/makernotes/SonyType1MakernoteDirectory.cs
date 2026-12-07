// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MetadataExtractor.Formats.Exif.Makernotes;

/// <summary>Describes tags specific to Sony cameras that use the Sony Type 1 makernote tags.</summary>
/// <author>Drew Noakes https://drewnoakes.com</author>
public class SonyType1MakernoteDirectory : Directory
{
    public const int TagCameraInfo = 0x0010;
    public const int TagFocusInfo = 0x0020;
    public const int TagImageQuality = 0x0102;
    public const int TagFlashExposureComp = 0x0104;
    public const int TagTeleconverter = 0x0105;
    public const int TagWhiteBalanceFineTune = 0x0112;
    public const int TagCameraSettings = 0x0114;
    public const int TagWhiteBalance = 0x0115;
    public const int TagExtraInfo = 0x0116;
    public const int TagPrintImageMatchingInfo = 0x0E00;
    public const int TagMultiBurstMode = 0x1000;
    public const int TagMultiBurstImageWidth = 0x1001;
    public const int TagMultiBurstImageHeight = 0x1002;
    public const int TagPanorama = 0x1003;
    public const int TagPreviewImage = 0x2001;
    public const int TagRating = 0x2002;
    public const int TagContrast = 0x2004;
    public const int TagSaturation = 0x2005;
    public const int TagSharpness = 0x2006;
    public const int TagBrightness = 0x2007;
    public const int TagLongExposureNoiseReduction = 0x2008;
    public const int TagHighIsoNoiseReduction = 0x2009;
    public const int TagHdr = 0x200a;
    public const int TagMultiFrameNoiseReduction = 0x200b;
    public const int TagPictureEffect = 0x200e;
    public const int TagSoftSkinEffect = 0x200f;
    public const int TagVignettingCorrection = 0x2011;
    public const int TagLateralChromaticAberration = 0x2012;
    public const int TagDistortionCorrection = 0x2013;
    public const int TagWbShiftAmberMagenta = 0x2014;
    public const int TagAutoPortraitFramed = 0x2016;
    public const int TagFocusMode = 0x201b;
    public const int TagAfPointSelected = 0x201e;
    public const int TagFlashAction = 0x2017;
    public const int TagElectronicFrontCurtainShutter = 0x201a;
    public const int TagAfTracking = 0x2021;
    public const int TagMultiFrameNrEffect = 0x2023;
    public const int TagFocusLocation = 0x2027;
    public const int TagVariableLowPassFilter = 0x2028;
    public const int TagRawFileType = 0x2029;
    public const int TagPrioritySetInAwb = 0x202b;
    public const int TagMeteringMode2 = 0x202c;
    public const int TagExposureStandardAdjustment = 0x202d;
    public const int TagQuality2 = 0x202e;
    public const int TagShadows = 0x2032;
    public const int TagHighlights = 0x2033;
    public const int TagFade = 0x2034;
    public const int TagSharpnessRange = 0x2035;
    public const int TagClarity = 0x2036;
    public const int TagFocusFrameSize = 0x2037;
    public const int TagJpegHeifSwitch = 0x2039;
    public const int TagFocusLocation2 = 0x204a;
    public const int TagStepCropShooting = 0x205c;
    public const int TagShotInfo = 0x3000;
    public const int TagFileFormat = 0xb000;
    public const int TagSonyModelId = 0xb001;
    public const int TagColorModeSetting = 0xb020;
    public const int TagColorTemperature = 0xb021;
    public const int TagColorCompensationFilter = 0xb022;
    public const int TagSceneMode = 0xb023;
    public const int TagZoneMatching = 0xb024;
    public const int TagDynamicRangeOptimiser = 0xb025;
    public const int TagImageStabilisation = 0xb026;
    public const int TagLensId = 0xb027;

    /// <summary>Not a tag of the file: the internal serial number deciphered from tag 0x9050.</summary>
    public const int TagInternalSerialNumber = 0x19050;
    public const int TagMinoltaMakernote = 0xb028;
    public const int TagColorMode = 0xb029;
    public const int TagLensSpec = 0xb02a;
    public const int TagFullImageSize = 0xb02b;
    public const int TagPreviewImageSize = 0xb02c;
    public const int TagMacro = 0xb040;
    public const int TagExposureMode = 0xb041;
    public const int TagFocusMode2 = 0xb042;
    public const int TagAfMode = 0xb043;
    public const int TagAfIlluminator = 0xb044;
    public const int TagJpegQuality = 0xb047;
    public const int TagFlashLevel = 0xb048;
    public const int TagReleaseMode = 0xb049;
    public const int TagSequenceNumber = 0xb04a;
    public const int TagAntiBlur = 0xb04b;

    /// <summary>
    /// (FocusMode for RX100)
    /// 0 = Manual
    /// 2 = AF-S
    /// 3 = AF-C
    /// 5 = Semi-manual
    /// 6 = Direct Manual Focus
    /// (LongExposureNoiseReduction for other models)
    /// 0 = Off
    /// 1 = On
    /// 2 = On 2
    /// 65535 = n/a
    /// </summary>
    public const int TagLongExposureNoiseReductionOrFocusMode = 0xb04e;

    public const int TagDynamicRangeOptimizer = 0xb04f;
    public const int TagHighIsoNoiseReduction2 = 0xb050;
    public const int TagIntelligentAuto = 0xb052;
    public const int TagWhiteBalance2 = 0xb054;
    public const int TagNoPrint = 0xFFFF;

    private static readonly Dictionary<int, string> _tagNameMap = new()
    {
        { TagFlashAction, "Flash Action" },
        { TagElectronicFrontCurtainShutter, "Electronic Front Curtain Shutter" },
        { TagAfTracking, "AF Tracking" },
        { TagMultiFrameNrEffect, "Multi Frame NR Effect" },
        { TagFocusLocation, "Focus Location" },
        { TagVariableLowPassFilter, "Variable Low Pass Filter" },
        { TagRawFileType, "RAW File Type" },
        { TagPrioritySetInAwb, "Priority Set In AWB" },
        { TagMeteringMode2, "Metering Mode 2" },
        { TagExposureStandardAdjustment, "Exposure Standard Adjustment" },
        { TagQuality2, "Quality 2" },
        { TagShadows, "Shadows" },
        { TagHighlights, "Highlights" },
        { TagFade, "Fade" },
        { TagSharpnessRange, "Sharpness Range" },
        { TagClarity, "Clarity" },
        { TagFocusFrameSize, "Focus Frame Size" },
        { TagJpegHeifSwitch, "JPEG-HEIF Switch" },
        { TagFocusLocation2, "Focus Location 2" },
        { TagStepCropShooting, "Step Crop Shooting" },
        { TagCameraInfo, "Camera Info" },
        { TagFocusInfo, "Focus Info" },
        { TagImageQuality, "Image Quality" },
        { TagFlashExposureComp, "Flash Exposure Compensation" },
        { TagTeleconverter, "Teleconverter Model" },
        { TagWhiteBalanceFineTune, "White Balance Fine Tune Value" },
        { TagCameraSettings, "Camera Settings" },
        { TagWhiteBalance, "White Balance" },
        { TagExtraInfo, "Extra Info" },
        { TagPrintImageMatchingInfo, "Print Image Matching (PIM) Info" },
        { TagMultiBurstMode, "Multi Burst Mode" },
        { TagMultiBurstImageWidth, "Multi Burst Image Width" },
        { TagMultiBurstImageHeight, "Multi Burst Image Height" },
        { TagPanorama, "Panorama" },
        { TagPreviewImage, "Preview Image" },
        { TagRating, "Rating" },
        { TagContrast, "Contrast" },
        { TagSaturation, "Saturation" },
        { TagSharpness, "Sharpness" },
        { TagBrightness, "Brightness" },
        { TagLongExposureNoiseReduction, "Long Exposure Noise Reduction" },
        { TagHighIsoNoiseReduction, "High ISO Noise Reduction" },
        { TagHdr, "HDR" },
        { TagMultiFrameNoiseReduction, "Multi Frame Noise Reduction" },
        { TagPictureEffect, "Picture Effect" },
        { TagSoftSkinEffect, "Soft Skin Effect" },
        { TagVignettingCorrection, "Vignetting Correction" },
        { TagLateralChromaticAberration, "Lateral Chromatic Aberration" },
        { TagDistortionCorrection, "Distortion Correction" },
        { TagWbShiftAmberMagenta, "WB Shift Amber/Magenta" },
        { TagAutoPortraitFramed, "Auto Portrait Framing" },
        { TagFocusMode, "Focus Mode" },
        { TagAfPointSelected, "AF Point Selected" },
        { TagShotInfo, "Shot Info" },
        { TagFileFormat, "File Format" },
        { TagSonyModelId, "Sony Model ID" },
        { TagColorModeSetting, "Color Mode Setting" },
        { TagColorTemperature, "Color Temperature" },
        { TagColorCompensationFilter, "Color Compensation Filter" },
        { TagSceneMode, "Scene Mode" },
        { TagZoneMatching, "Zone Matching" },
        { TagDynamicRangeOptimiser, "Dynamic Range Optimizer" },
        { TagImageStabilisation, "Image Stabilisation" },
        { TagLensId, "Lens ID" },
        { TagInternalSerialNumber, "Internal Serial Number" },
        { TagMinoltaMakernote, "Minolta Makernote" },
        { TagColorMode, "Color Mode" },
        { TagLensSpec, "Lens Spec" },
        { TagFullImageSize, "Full Image Size" },
        { TagPreviewImageSize, "Preview Image Size" },
        { TagMacro, "Macro" },
        { TagExposureMode, "Exposure Mode" },
        { TagFocusMode2, "Focus Mode" },
        { TagAfMode, "AF Mode" },
        { TagAfIlluminator, "AF Illuminator" },
        { TagJpegQuality, "Quality" },
        { TagFlashLevel, "Flash Level" },
        { TagReleaseMode, "Release Mode" },
        { TagSequenceNumber, "Sequence Number" },
        { TagAntiBlur, "Anti Blur" },
        { TagLongExposureNoiseReductionOrFocusMode, "Long Exposure Noise Reduction" },
        { TagDynamicRangeOptimizer, "Dynamic Range Optimizer" },
        { TagHighIsoNoiseReduction2, "High ISO Noise Reduction" },
        { TagIntelligentAuto, "Intelligent Auto" },
        { TagWhiteBalance2, "White Balance 2" },
        { TagNoPrint, "No Print" }
    };

    public SonyType1MakernoteDirectory() : base(_tagNameMap)
    {
        SetDescriptor(new SonyType1MakernoteDescriptor(this));
    }

    public override string Name => "Sony Makernote";
}
