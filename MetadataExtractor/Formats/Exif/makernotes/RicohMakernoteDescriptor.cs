// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MetadataExtractor.Formats.Exif.Makernotes;

/// <summary>
/// Provides human-readable string representations of tag values stored in a <see cref="RicohMakernoteDirectory"/>.
/// </summary>
/// <remarks>
/// Some information about this makernote taken from here:
/// http://www.ozhiker.com/electronics/pjmt/jpeg_info/ricoh_mn.html
/// </remarks>
/// <author>Drew Noakes https://drewnoakes.com</author>
public class RicohMakernoteDescriptor(RicohMakernoteDirectory directory)
    : TagDescriptor<RicohMakernoteDirectory>(directory)
{
    private static readonly Dictionary<int, string> _recordingFormat = new()
    {
        { 2, "JPEG" },
        { 3, "DNG" },
    };

    private static readonly Dictionary<int, string> _driveMode = new()
    {
        { 0, "Single-frame" },
        { 1, "Continuous" },
        { 8, "AF-priority Continuous" },
    };

    private static readonly Dictionary<int, string> _focusMode = new()
    {
        { 1, "Manual" },
        { 2, "Multi AF" },
        { 3, "Spot AF" },
        { 4, "Snap" },
        { 5, "Infinity" },
        { 7, "Face Detect" },
        { 8, "Subject Tracking" },
        { 9, "Pinpoint AF" },
        { 10, "Movie" },
    };

    private static readonly Dictionary<int, string> _autoBracketing = new()
    {
        { 0, "Off" },
        { 9, "AE" },
        { 11, "WB" },
        { 16, "DR" },
        { 17, "Contrast" },
        { 18, "WB2" },
        { 19, "Effect" },
    };

    private static readonly Dictionary<int, string> _macroMode = new()
    {
        { 0, "Off" },
        { 1, "On" },
    };

    private static readonly Dictionary<int, string> _flashMode = new()
    {
        { 0, "Off" },
        { 1, "Auto, Fired" },
        { 2, "On" },
        { 3, "Auto, Fired, Red-eye reduction" },
        { 4, "Slow Sync" },
        { 5, "Manual" },
        { 6, "On, Red-eye reduction" },
        { 7, "Synchro, Red-eye reduction" },
        { 8, "Auto, Did not fire" },
    };

    private static readonly Dictionary<int, string> _fullPressSnap = new()
    {
        { 0, "Off" },
        { 1, "On" },
    };

    private static readonly Dictionary<int, string> _dynamicRangeExpansion = new()
    {
        { 0, "Off" },
        { 3, "Weak" },
        { 4, "Medium" },
        { 5, "Strong" },
    };

    private static readonly Dictionary<int, string> _noiseReduction = new()
    {
        { 0, "Off" },
        { 1, "Weak" },
        { 2, "Medium" },
        { 3, "Strong" },
    };

    private static readonly Dictionary<int, string> _imageEffects = new()
    {
        { 0, "Standard" },
        { 1, "Vivid" },
        { 3, "Black & White" },
        { 5, "B&W Toning Effect" },
        { 6, "Setting 1" },
        { 7, "Setting 2" },
        { 9, "High-contrast B&W" },
        { 10, "Cross Process" },
        { 11, "Positive Film" },
        { 12, "Bleach Bypass" },
        { 13, "Retro" },
        { 15, "Miniature" },
        { 17, "High Key" },
    };

    private static readonly Dictionary<int, string> _vignetting = new()
    {
        { 0, "Off" },
        { 1, "Low" },
        { 2, "Medium" },
        { 3, "High" },
    };

    private static readonly Dictionary<int, string> _toningEffect = new()
    {
        { 0, "Off" },
        { 1, "Sepia" },
        { 2, "Red" },
        { 3, "Green" },
        { 4, "Blue" },
        { 5, "Purple" },
        { 6, "B&W" },
        { 7, "Color" },
    };

    private static readonly Dictionary<int, string> _hueAdjust = new()
    {
        { 0, "Off" },
        { 1, "Basic" },
        { 2, "Magenta" },
        { 3, "Yellow" },
        { 4, "Normal" },
        { 5, "Warm" },
        { 6, "Cool" },
    };

    private static readonly Dictionary<int, string> _wideAdapter = new()
    {
        { 0, "Not Attached" },
        { 2, "Attached" },
    };

    private static readonly Dictionary<int, string> _cropMode = new()
    {
        { 0, "Off" },
        { 1, "On (35mm)" },
        { 2, "On (47mm)" },
    };

    private static readonly Dictionary<int, string> _nDFilter = new()
    {
        { 0, "Off" },
        { 1, "On" },
    };

    private static readonly Dictionary<int, string> _aFStatus = new()
    {
        { 0, "Out of Focus" },
        { 1, "In Focus" },
    };

    private static readonly Dictionary<int, string> _aFAreaMode = new()
    {
        { 0, "Auto" },
        { 2, "Manual" },
    };

    private static readonly Dictionary<int, string> _manualFlashOutput = new()
    {
        { 0, "Full" },
        { -24, "1/1.4" },
        { -48, "1/2" },
        { -72, "1/2.8" },
        { -96, "1/4" },
        { -120, "1/5.6" },
        { -144, "1/8" },
        { -168, "1/11" },
        { -192, "1/16" },
        { -216, "1/22" },
        { -240, "1/32" },
        { -288, "1/64" },
    };

    public override string? GetDescription(int tagType)
    {
        return tagType switch
        {
            RicohMakernoteDirectory.TagSerialNumber => GetSerialNumberDescription(),
            RicohMakernoteDirectory.TagRecordingFormat => Lookup(tagType, _recordingFormat),
            RicohMakernoteDirectory.TagDriveMode => Lookup(tagType, _driveMode),
            RicohMakernoteDirectory.TagFocusMode => Lookup(tagType, _focusMode),
            RicohMakernoteDirectory.TagAutoBracketing => Lookup(tagType, _autoBracketing),
            RicohMakernoteDirectory.TagMacroMode => Lookup(tagType, _macroMode),
            RicohMakernoteDirectory.TagFlashMode => Lookup(tagType, _flashMode),
            RicohMakernoteDirectory.TagFullPressSnap => Lookup(tagType, _fullPressSnap),
            RicohMakernoteDirectory.TagDynamicRangeExpansion => Lookup(tagType, _dynamicRangeExpansion),
            RicohMakernoteDirectory.TagNoiseReduction => Lookup(tagType, _noiseReduction),
            RicohMakernoteDirectory.TagImageEffects => Lookup(tagType, _imageEffects),
            RicohMakernoteDirectory.TagVignetting => Lookup(tagType, _vignetting),
            RicohMakernoteDirectory.TagToningEffect => Lookup(tagType, _toningEffect),
            RicohMakernoteDirectory.TagHueAdjust => Lookup(tagType, _hueAdjust),
            RicohMakernoteDirectory.TagWideAdapter => Lookup(tagType, _wideAdapter),
            RicohMakernoteDirectory.TagCropMode => Lookup(tagType, _cropMode),
            RicohMakernoteDirectory.TagNDFilter => Lookup(tagType, _nDFilter),
            RicohMakernoteDirectory.TagAFStatus => Lookup(tagType, _aFStatus),
            RicohMakernoteDirectory.TagAFAreaMode => Lookup(tagType, _aFAreaMode),
            RicohMakernoteDirectory.TagFlashExposureComp => GetFlashExposureCompDescription(),
            RicohMakernoteDirectory.TagManualFlashOutput => Lookup(tagType, _manualFlashOutput),
            RicohMakernoteDirectory.TagContrast => GetContrastDescription(),
            RicohMakernoteDirectory.TagFocalLength => GetFocalLengthDescription(),
            _ => base.GetDescription(tagType),
        };
    }

    /// <summary>
    /// The tag holds 16 bytes: text for most models (shown as "(00000000)14106831") and otherwise binary data,
    /// which is shown as hexadecimal.
    /// </summary>
    public string? GetSerialNumberDescription()
    {
        var bytes = Directory.GetObject(RicohMakernoteDirectory.TagSerialNumber) switch
        {
            byte[] array => array,
            StringValue text => text.Bytes,
            _ => null,
        };

        if (bytes is not { Length: 16 })
            return null;

        if (bytes.All(b => (b >= '0' && b <= '9') || (b >= 'A' && b <= 'Z') || (b >= 'a' && b <= 'z') || b is (byte)'-' or (byte)'_' or (byte)' '))
        {
            var text = System.Text.Encoding.ASCII.GetString(bytes);
            return $"({text.Substring(0, 8)}){text.Substring(8)}";
        }

        return string.Concat(bytes.Select(b => b.ToString("x2", System.Globalization.CultureInfo.InvariantCulture)));
    }

    private string? Lookup(int tagType, Dictionary<int, string> map)
    {
        return Directory.TryGetInt32(tagType, out var value)
            ? map.TryGetValue(value, out var text) ? text : $"Unknown ({value})"
            : null;
    }

    private string? GetFlashExposureCompDescription()
    {
        return Directory.TryGetDouble(RicohMakernoteDirectory.TagFlashExposureComp, out var value)
            ? value == 0 ? "0" : value.ToString("+0.0;-0.0", System.Globalization.CultureInfo.InvariantCulture)
            : null;
    }

    private string? GetContrastDescription()
    {
        // 2147483647 is the maximum setting of the high-contrast B&W effect
        return Directory.TryGetInt64(RicohMakernoteDirectory.TagContrast, out var value)
            ? value == int.MaxValue ? "MAX" : unchecked((int)value).ToString(System.Globalization.CultureInfo.InvariantCulture)
            : null;
    }

    private string? GetFocalLengthDescription()
    {
        return Directory.TryGetDouble(RicohMakernoteDirectory.TagFocalLength, out var value)
            ? value.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " mm"
            : null;
    }
}
