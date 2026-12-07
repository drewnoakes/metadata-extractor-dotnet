// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using static MetadataExtractor.Formats.Exif.Makernotes.PentaxType2MakernoteDirectory;

namespace MetadataExtractor.Formats.Exif.Makernotes;

// Value tables from https://exiftool.org/TagNames/Pentax.html
public sealed partial class PentaxType2MakernoteDescriptor
{
    private string? GetTableDescriptionForTag(int tagType)
    {
        return tagType switch
        {
            TagPentaxModelId => GetPentaxModelIdDescription(),
            TagPentaxImageSize => GetPentaxImageSizeDescription(),
            TagIso => GetIsoDescription(),
            TagHometownCity => GetHometownCityDescription(),
            TagDestinationCity => GetDestinationCityDescription(),
            TagImageEditing => GetImageEditingDescription(),
            TagImageTone => GetImageToneDescription(),
            TagRawDevelopmentProcess => GetRawDevelopmentProcessDescription(),
            TagHue => GetHueDescription(),
            TagHighLowKeyAdj => GetHighLowKeyAdjDescription(),
            TagContrastHighlight => GetContrastHighlightDescription(),
            TagContrastShadow => GetContrastShadowDescription(),
            TagContrastHighlightShadowAdj => GetContrastHighlightShadowAdjDescription(),
            TagMonochromeFilterEffect => GetMonochromeFilterEffectDescription(),
            TagMonochromeToning => GetMonochromeToningDescription(),
            TagShadowCorrection => GetShadowCorrectionDescription(),
            TagCrossProcess => GetCrossProcessDescription(),
            TagBleachBypassToning => GetBleachBypassToningDescription(),
            TagAspectRatio => GetAspectRatioDescription(),
            TagShutterType => GetShutterTypeDescription(),
            TagNeutralDensityFilter => GetNeutralDensityFilterDescription(),
            TagIntervalShooting => GetIntervalShootingDescription(),
            TagClarityControl => GetClarityControlDescription(),
            TagCropMode => GetCropModeDescription(),
            TagSnapFocusDistance => GetSnapFocusDistanceDescription(),
            TagHDF => GetHDFDescription(),
            _ => null,
        };
    }

    public string? GetPentaxModelIdDescription() => GetTableDescription(TagPentaxModelId, _PentaxModelIdTable);

    public string? GetPentaxImageSizeDescription() => GetTableDescription(TagPentaxImageSize, _PentaxImageSizeTable);

    public string? GetIsoDescription() => GetTableDescription(TagIso, _IsoTable);

    public string? GetHometownCityDescription() => GetTableDescription(TagHometownCity, _HometownCityTable);

    public string? GetDestinationCityDescription() => GetTableDescription(TagDestinationCity, _DestinationCityTable);

    public string? GetImageEditingDescription() => GetTableDescription(TagImageEditing, _ImageEditingTable);

    public string? GetImageToneDescription() => GetTableDescription(TagImageTone, _ImageToneTable);

    public string? GetRawDevelopmentProcessDescription() => GetTableDescription(TagRawDevelopmentProcess, _RawDevelopmentProcessTable);

    public string? GetHueDescription() => GetTableDescription(TagHue, _HueTable);

    public string? GetHighLowKeyAdjDescription() => GetTableDescription(TagHighLowKeyAdj, _HighLowKeyAdjTable);

    public string? GetContrastHighlightDescription() => GetTableDescription(TagContrastHighlight, _ContrastHighlightTable);

    public string? GetContrastShadowDescription() => GetTableDescription(TagContrastShadow, _ContrastShadowTable);

    public string? GetContrastHighlightShadowAdjDescription() => GetTableDescription(TagContrastHighlightShadowAdj, _ContrastHighlightShadowAdjTable);

    public string? GetMonochromeFilterEffectDescription() => GetTableDescription(TagMonochromeFilterEffect, _MonochromeFilterEffectTable);

    public string? GetMonochromeToningDescription() => GetTableDescription(TagMonochromeToning, _MonochromeToningTable);

    public string? GetShadowCorrectionDescription() => GetTableDescription(TagShadowCorrection, _ShadowCorrectionTable);

    public string? GetCrossProcessDescription() => GetTableDescription(TagCrossProcess, _CrossProcessTable);

    public string? GetBleachBypassToningDescription() => GetTableDescription(TagBleachBypassToning, _BleachBypassToningTable);

    public string? GetAspectRatioDescription() => GetTableDescription(TagAspectRatio, _AspectRatioTable);

    public string? GetShutterTypeDescription() => GetTableDescription(TagShutterType, _ShutterTypeTable);

    public string? GetNeutralDensityFilterDescription() => GetTableDescription(TagNeutralDensityFilter, _NeutralDensityFilterTable);

    public string? GetIntervalShootingDescription() => GetTableDescription(TagIntervalShooting, _IntervalShootingTable);

    public string? GetClarityControlDescription() => GetTableDescription(TagClarityControl, _ClarityControlTable);

    public string? GetCropModeDescription() => GetTableDescription(TagCropMode, _CropModeTable);

    public string? GetSnapFocusDistanceDescription() => GetTableDescription(TagSnapFocusDistance, _SnapFocusDistanceTable);

    public string? GetHDFDescription() => GetTableDescription(TagHDF, _HDFTable);

    private static readonly Dictionary<string, string> _PentaxModelIdTable = new()
    {
        { "13", "Optio 330/430" },
        { "76070", "Optio 230" },
        { "76120", "Optio 330GS" },
        { "76130", "Optio 450/550" },
        { "76140", "Optio S" },
        { "76145", "Optio S V1.01" },
        { "76180", "*ist D" },
        { "76210", "Optio 33L" },
        { "76220", "Optio 33LF" },
        { "76230", "Optio 33WR/43WR/555" },
        { "76245", "Optio S4" },
        { "76290", "Optio MX" },
        { "76300", "Optio S40" },
        { "76310", "Optio S4i" },
        { "76340", "Optio 30" },
        { "76370", "Optio S30" },
        { "76390", "Optio 750Z" },
        { "76400", "Optio SV" },
        { "76405", "Optio SVi" },
        { "76410", "Optio X" },
        { "76430", "Optio S5i" },
        { "76440", "Optio S50" },
        { "76450", "*ist DS" },
        { "76470", "Optio MX4" },
        { "76480", "Optio S5n" },
        { "76490", "Optio WP" },
        { "76540", "Optio S55" },
        { "76560", "Optio S5z" },
        { "76570", "*ist DL" },
        { "76580", "Optio S60" },
        { "76590", "Optio S45" },
        { "76600", "Optio S6" },
        { "76620", "Optio WPi" },
        { "76630", "BenQ DC X600" },
        { "76640", "*ist DS2" },
        { "76642", "Samsung GX-1S" },
        { "76650", "Optio A10" },
        { "76670", "*ist DL2" },
        { "76672", "Samsung GX-1L" },
        { "76700", "K100D" },
        { "76701", "K110D" },
        { "76706", "K100D Super" },
        { "76720", "Optio T10/T20" },
        { "76770", "Optio W10" },
        { "76790", "Optio M10" },
        { "76830", "K10D" },
        { "76832", "Samsung GX10" },
        { "76840", "Optio S7" },
        { "76845", "Optio L20" },
        { "76850", "Optio M20" },
        { "76860", "Optio W20" },
        { "76870", "Optio A20" },
        { "76920", "Optio E30" },
        { "76925", "Optio E35" },
        { "76930", "Optio T30" },
        { "76940", "Optio M30" },
        { "76945", "Optio L30" },
        { "76950", "Optio W30" },
        { "76960", "Optio A30" },
        { "76980", "Optio E40" },
        { "76990", "Optio M40" },
        { "76995", "Optio L40" },
        { "76997", "Optio L36" },
        { "77000", "Optio Z10" },
        { "77010", "K20D" },
        { "77012", "Samsung GX20" },
        { "77020", "Optio S10" },
        { "77030", "Optio A40" },
        { "77040", "Optio V10" },
        { "77050", "K200D" },
        { "77060", "Optio S12" },
        { "77070", "Optio E50" },
        { "77080", "Optio M50" },
        { "77090", "Optio L50" },
        { "77100", "Optio V20" },
        { "77120", "Optio W60" },
        { "77130", "Optio M60" },
        { "77160", "Optio E60/M90" },
        { "77170", "K2000" },
        { "77171", "K-m" },
        { "77190", "Optio P70" },
        { "77200", "Optio L70" },
        { "77210", "Optio E70" },
        { "77230", "X70" },
        { "77240", "K-7" },
        { "77260", "Optio W80" },
        { "77290", "Optio P80" },
        { "77300", "Optio WS80" },
        { "77310", "K-x" },
        { "77320", "645D" },
        { "77330", "Optio E80" },
        { "77360", "Optio W90" },
        { "77370", "Optio I-10" },
        { "77380", "Optio H90" },
        { "77390", "Optio E90" },
        { "77400", "X90" },
        { "77420", "K-r" },
        { "77430", "K-5" },
        { "77450", "Optio RS1000/RS1500" },
        { "77460", "Optio RZ10" },
        { "77470", "Optio LS1000" },
        { "77500", "Optio WG-1 GPS" },
        { "77520", "Optio S1" },
        { "77540", "Q" },
        { "77560", "K-01" },
        { "77580", "Optio RZ18" },
        { "77590", "Optio VS20" },
        { "77610", "Optio WG-2 GPS" },
        { "77640", "Optio LS465" },
        { "77650", "K-30" },
        { "77660", "X-5" },
        { "77670", "Q10" },
        { "77680", "K-5 II" },
        { "77681", "K-5 II s" },
        { "77690", "Q7" },
        { "77700", "MX-1" },
        { "77710", "WG-3 GPS" },
        { "77720", "WG-3" },
        { "77730", "WG-10" },
        { "77750", "K-50" },
        { "77760", "K-3" },
        { "77770", "K-500" },
        { "77790", "WG-4 GPS" },
        { "77800", "WG-4" },
        { "77830", "WG-20" },
        { "77840", "645Z" },
        { "77850", "K-S1" },
        { "77860", "K-S2" },
        { "77870", "Q-S1" },
        { "77910", "WG-30" },
        { "77950", "WG-30W" },
        { "77960", "WG-5 GPS" },
        { "77970", "K-1" },
        { "77980", "K-3 II" },
        { "78320", "WG-M2" },
        { "78350", "GR III" },
        { "78370", "K-70" },
        { "78380", "KP" },
        { "78400", "K-1 Mark II" },
        { "78420", "K-3 Mark III" },
        { "78480", "WG-70" },
        { "78490", "GR IIIx" },
        { "78520", "KF" },
        { "78550", "K-3 Mark III Monochrome" },
        { "78560", "GR IV" },
        { "78640", "GR IV Monochrome" },
    };

    private static readonly Dictionary<string, string> _PentaxImageSizeTable = new()
    {
        { "0", "640x480" },
        { "1", "Full" },
        { "2", "1024x768" },
        { "3", "1280x960" },
        { "4", "1600x1200" },
        { "5", "2048x1536" },
        { "8", "2560x1920 or 2304x1728" },
        { "9", "3072x2304" },
        { "10", "3264x2448" },
        { "19", "320x240" },
        { "20", "2288x1712" },
        { "21", "2592x1944" },
        { "22", "2304x1728 or 2592x1944" },
        { "23", "3056x2296" },
        { "25", "2816x2212 or 2816x2112" },
        { "27", "3648x2736" },
        { "29", "4000x3000" },
        { "30", "4288x3216" },
        { "31", "4608x3456" },
        { "0 0", "2304x1728" },
        { "129", "1920x1080" },
        { "135", "4608x2592" },
        { "257", "3216x3216" },
        { "4 0", "1600x1200" },
        { "5 0", "2048x1536" },
        { "8 0", "2560x1920" },
        { "32 2", "960x640" },
        { "33 2", "1152x768" },
        { "34 2", "1536x1024" },
        { "35 1", "2400x1600" },
        { "36 0", "3008x2008 or 3040x2024" },
        { "37 0", "3008x2000" },
    };

    private static readonly Dictionary<string, string> _IsoTable = new()
    {
        { "3", "50" },
        { "4", "64" },
        { "5", "80" },
        { "6", "100" },
        { "7", "125" },
        { "8", "160" },
        { "9", "200" },
        { "10", "250" },
        { "11", "320" },
        { "12", "400" },
        { "13", "500" },
        { "14", "640" },
        { "15", "800" },
        { "16", "1000" },
        { "17", "1250" },
        { "18", "1600" },
        { "19", "2000" },
        { "20", "2500" },
        { "21", "3200" },
        { "22", "4000" },
        { "23", "5000" },
        { "24", "6400" },
        { "25", "8000" },
        { "26", "10000" },
        { "27", "12800" },
        { "28", "16000" },
        { "29", "20000" },
        { "30", "25600" },
        { "31", "32000" },
        { "32", "40000" },
        { "33", "51200" },
        { "34", "64000" },
        { "35", "80000" },
        { "36", "102400" },
        { "37", "128000" },
        { "38", "160000" },
        { "39", "204800" },
        { "40", "256000" },
        { "41", "320000" },
        { "42", "409600" },
        { "43", "512000" },
        { "44", "640000" },
        { "45", "819200" },
        { "50", "50" },
        { "100", "100" },
        { "200", "200" },
        { "258", "50" },
        { "259", "70" },
        { "260", "100" },
        { "261", "140" },
        { "262", "200" },
        { "263", "280" },
        { "264", "400" },
        { "265", "560" },
        { "266", "800" },
        { "267", "1100" },
        { "268", "1600" },
        { "269", "2200" },
        { "270", "3200" },
        { "271", "4500" },
        { "272", "6400" },
        { "273", "9000" },
        { "274", "12800" },
        { "275", "18000" },
        { "276", "25600" },
        { "277", "36000" },
        { "278", "51200" },
        { "279", "72000" },
        { "280", "102400" },
        { "281", "144000" },
        { "282", "204800" },
        { "283", "288000" },
        { "284", "409600" },
        { "285", "576000" },
        { "286", "819200" },
        { "400", "400" },
        { "800", "800" },
        { "1600", "1600" },
        { "3200", "3200" },
        { "65534", "Auto 2" },
        { "65535", "Auto" },
    };

    internal static readonly Dictionary<string, string> _HometownCityTable = new()
    {
        { "0", "Pago Pago" },
        { "1", "Honolulu" },
        { "2", "Anchorage" },
        { "3", "Vancouver" },
        { "4", "San Francisco" },
        { "5", "Los Angeles" },
        { "6", "Calgary" },
        { "7", "Denver" },
        { "8", "Mexico City" },
        { "9", "Chicago" },
        { "10", "Miami" },
        { "11", "Toronto" },
        { "12", "New York" },
        { "13", "Santiago" },
        { "14", "Caracus" },
        { "15", "Halifax" },
        { "16", "Buenos Aires" },
        { "17", "Sao Paulo" },
        { "18", "Rio de Janeiro" },
        { "19", "Madrid" },
        { "20", "London" },
        { "21", "Paris" },
        { "22", "Milan" },
        { "23", "Rome" },
        { "24", "Berlin" },
        { "25", "Johannesburg" },
        { "26", "Istanbul" },
        { "27", "Cairo" },
        { "28", "Jerusalem" },
        { "29", "Moscow" },
        { "30", "Jeddah" },
        { "31", "Tehran" },
        { "32", "Dubai" },
        { "33", "Karachi" },
        { "34", "Kabul" },
        { "35", "Male" },
        { "36", "Delhi" },
        { "37", "Colombo" },
        { "38", "Kathmandu" },
        { "39", "Dacca" },
        { "40", "Yangon" },
        { "41", "Bangkok" },
        { "42", "Kuala Lumpur" },
        { "43", "Vientiane" },
        { "44", "Singapore" },
        { "45", "Phnom Penh" },
        { "46", "Ho Chi Minh" },
        { "47", "Jakarta" },
        { "48", "Hong Kong" },
        { "49", "Perth" },
        { "50", "Beijing" },
        { "51", "Shanghai" },
        { "52", "Manila" },
        { "53", "Taipei" },
        { "54", "Seoul" },
        { "55", "Adelaide" },
        { "56", "Tokyo" },
        { "57", "Guam" },
        { "58", "Sydney" },
        { "59", "Noumea" },
        { "60", "Wellington" },
        { "61", "Auckland" },
        { "62", "Lima" },
        { "63", "Dakar" },
        { "64", "Algiers" },
        { "65", "Helsinki" },
        { "66", "Athens" },
        { "67", "Nairobi" },
        { "68", "Amsterdam" },
        { "69", "Stockholm" },
        { "70", "Lisbon" },
        { "71", "Copenhagen" },
        { "72", "Warsaw" },
        { "73", "Prague" },
        { "74", "Budapest" },
    };

    private static readonly Dictionary<string, string> _DestinationCityTable = new()
    {
        { "0", "Pago Pago" },
        { "1", "Honolulu" },
        { "2", "Anchorage" },
        { "3", "Vancouver" },
        { "4", "San Francisco" },
        { "5", "Los Angeles" },
        { "6", "Calgary" },
        { "7", "Denver" },
        { "8", "Mexico City" },
        { "9", "Chicago" },
        { "10", "Miami" },
        { "11", "Toronto" },
        { "12", "New York" },
        { "13", "Santiago" },
        { "14", "Caracus" },
        { "15", "Halifax" },
        { "16", "Buenos Aires" },
        { "17", "Sao Paulo" },
        { "18", "Rio de Janeiro" },
        { "19", "Madrid" },
        { "20", "London" },
        { "21", "Paris" },
        { "22", "Milan" },
        { "23", "Rome" },
        { "24", "Berlin" },
        { "25", "Johannesburg" },
        { "26", "Istanbul" },
        { "27", "Cairo" },
        { "28", "Jerusalem" },
        { "29", "Moscow" },
        { "30", "Jeddah" },
        { "31", "Tehran" },
        { "32", "Dubai" },
        { "33", "Karachi" },
        { "34", "Kabul" },
        { "35", "Male" },
        { "36", "Delhi" },
        { "37", "Colombo" },
        { "38", "Kathmandu" },
        { "39", "Dacca" },
        { "40", "Yangon" },
        { "41", "Bangkok" },
        { "42", "Kuala Lumpur" },
        { "43", "Vientiane" },
        { "44", "Singapore" },
        { "45", "Phnom Penh" },
        { "46", "Ho Chi Minh" },
        { "47", "Jakarta" },
        { "48", "Hong Kong" },
        { "49", "Perth" },
        { "50", "Beijing" },
        { "51", "Shanghai" },
        { "52", "Manila" },
        { "53", "Taipei" },
        { "54", "Seoul" },
        { "55", "Adelaide" },
        { "56", "Tokyo" },
        { "57", "Guam" },
        { "58", "Sydney" },
        { "59", "Noumea" },
        { "60", "Wellington" },
        { "61", "Auckland" },
        { "62", "Lima" },
        { "63", "Dakar" },
        { "64", "Algiers" },
        { "65", "Helsinki" },
        { "66", "Athens" },
        { "67", "Nairobi" },
        { "68", "Amsterdam" },
        { "69", "Stockholm" },
        { "70", "Lisbon" },
        { "71", "Copenhagen" },
        { "72", "Warsaw" },
        { "73", "Prague" },
        { "74", "Budapest" },
    };

    private static readonly Dictionary<string, string> _ImageEditingTable = new()
    {
        { "0 0", "None" },
        { "0 0 0 0", "None" },
        { "0 0 0 4", "Digital Filter" },
        { "1 0 0 0", "Resized" },
        { "2 0 0 0", "Cropped" },
        { "4 0 0 0", "Digital Filter 4" },
        { "6 0 0 0", "Digital Filter 6" },
        { "8 0 0 0", "Red-eye Correction" },
        { "16 0 0 0", "Frame Synthesis?" },
    };

    private static readonly Dictionary<string, string> _ImageToneTable = new()
    {
        { "0", "Natural" },
        { "1", "Bright" },
        { "2", "Portrait" },
        { "3", "Landscape" },
        { "4", "Vibrant" },
        { "5", "Monochrome" },
        { "6", "Muted" },
        { "7", "Reversal Film" },
        { "8", "Bleach Bypass" },
        { "9", "Radiant" },
        { "10", "Cross Processing" },
        { "11", "Flat" },
        { "256", "Standard" },
        { "257", "Vivid" },
        { "258", "Monotone" },
        { "259", "Soft Monotone" },
        { "260", "Hard Monotone" },
        { "261", "Hi-contrast B&W" },
        { "262", "Positive Film" },
        { "263", "Bleach Bypass 2" },
        { "264", "Retro" },
        { "265", "HDR Tone" },
        { "266", "Cross Processing 2" },
        { "267", "Negative Film" },
        { "32768", "Standard" },
        { "32769", "Hard" },
        { "32770", "Soft" },
        { "33024", "Custom 3" },
        { "33025", "Solid" },
        { "33026", "Soft" },
        { "33027", "High Contrast" },
        { "33028", "Grainy" },
        { "33029", "HDR tone" },
    };

    private static readonly Dictionary<string, string> _RawDevelopmentProcessTable = new()
    {
        { "1", "1 (K10D,K200D,K2000,K-m)" },
        { "3", "3 (K20D)" },
        { "4", "4 (K-7)" },
        { "5", "5 (K-x)" },
        { "6", "6 (645D)" },
        { "7", "7 (K-r)" },
        { "8", "8 (K-5,K-5II,K-5IIs)" },
        { "9", "9 (Q)" },
        { "10", "10 (K-01,K-30,K-50,K-500)" },
        { "11", "11 (Q10)" },
        { "12", "12 (MX-1,Q-S1,Q7)" },
        { "13", "13 (K-3,K-3II)" },
        { "14", "14 (645Z)" },
        { "15", "15 (K-S1,K-S2)" },
        { "16", "16 (K-1)" },
        { "17", "17 (K-70)" },
        { "18", "18 (KP)" },
        { "19", "19 (GR III)" },
        { "20", "20 (K-3III)" },
        { "21", "21 (K-3IIIMonochrome)" },
    };

    private static readonly Dictionary<string, string> _HueTable = new()
    {
        { "0", "-2" },
        { "1", "Normal" },
        { "2", "2" },
        { "3", "-1" },
        { "4", "1" },
        { "5", "-3" },
        { "6", "3" },
        { "7", "-4" },
        { "8", "4" },
        { "65535", "None" },
    };

    private static readonly Dictionary<string, string> _HighLowKeyAdjTable = new()
    {
        { "0 0", "0" },
        { "1 0", "1" },
        { "2 0", "2" },
        { "3 0", "3" },
        { "4 0", "4" },
        { "-1 0", "-1" },
        { "-2 0", "-2" },
        { "-3 0", "-3" },
        { "-4 0", "-4" },
    };

    private static readonly Dictionary<string, string> _ContrastHighlightTable = new()
    {
        { "0 0", "0" },
        { "1 0", "1" },
        { "2 0", "2" },
        { "3 0", "3" },
        { "4 0", "4" },
        { "-1 0", "-1" },
        { "-2 0", "-2" },
        { "-3 0", "-3" },
        { "-4 0", "-4" },
    };

    private static readonly Dictionary<string, string> _ContrastShadowTable = new()
    {
        { "0 0", "0" },
        { "1 0", "1" },
        { "2 0", "2" },
        { "3 0", "3" },
        { "4 0", "4" },
        { "-1 0", "-1" },
        { "-2 0", "-2" },
        { "-3 0", "-3" },
        { "-4 0", "-4" },
    };

    private static readonly Dictionary<string, string> _ContrastHighlightShadowAdjTable = new()
    {
        { "0", "Off" },
        { "1", "On" },
    };

    private static readonly Dictionary<string, string> _MonochromeFilterEffectTable = new()
    {
        { "1", "Green" },
        { "2", "Yellow" },
        { "3", "Orange" },
        { "4", "Red" },
        { "5", "Magenta" },
        { "6", "Blue" },
        { "7", "Cyan" },
        { "8", "Infrared" },
        { "65535", "None" },
    };

    private static readonly Dictionary<string, string> _MonochromeToningTable = new()
    {
        { "0", "-4" },
        { "1", "-3" },
        { "2", "-2" },
        { "3", "-1" },
        { "4", "0" },
        { "5", "1" },
        { "6", "2" },
        { "7", "3" },
        { "8", "4" },
        { "65535", "None" },
    };

    private static readonly Dictionary<string, string> _ShadowCorrectionTable = new()
    {
        { "0", "Off" },
        { "1", "On" },
        { "2", "Auto 2" },
        { "0 0", "Off" },
        { "1 1", "Weak" },
        { "1 2", "Normal" },
        { "1 3", "Strong" },
        { "2 4", "Auto" },
    };

    private static readonly Dictionary<string, string> _CrossProcessTable = new()
    {
        { "0", "Off" },
        { "1", "Random" },
        { "2", "Preset 1" },
        { "3", "Preset 2" },
        { "4", "Preset 3" },
        { "33", "Favorite 1" },
        { "34", "Favorite 2" },
        { "35", "Favorite 3" },
    };

    private static readonly Dictionary<string, string> _BleachBypassToningTable = new()
    {
        { "0", "Off" },
        { "1", "Green" },
        { "2", "Yellow" },
        { "3", "Orange" },
        { "4", "Red" },
        { "5", "Magenta" },
        { "6", "Purple" },
        { "7", "Blue" },
        { "8", "Cyan" },
        { "65535", "n/a" },
    };

    private static readonly Dictionary<string, string> _AspectRatioTable = new()
    {
        { "0", "4:3" },
        { "1", "3:2" },
        { "2", "16:9" },
        { "3", "1:1" },
    };

    private static readonly Dictionary<string, string> _ShutterTypeTable = new()
    {
        { "0", "Normal" },
        { "1", "Electronic" },
    };

    private static readonly Dictionary<string, string> _NeutralDensityFilterTable = new()
    {
        { "0", "Off" },
        { "1", "On" },
        { "0 0", "Off (Off)" },
        { "0 2", "Off (Auto)" },
        { "1 1", "On (On)" },
        { "1 2", "On (Auto)" },
    };

    private static readonly Dictionary<string, string> _IntervalShootingTable = new()
    {
        { "0 0", "Off" },
    };

    private static readonly Dictionary<string, string> _ClarityControlTable = new()
    {
        { "0 0", "Off" },
    };

    private static readonly Dictionary<string, string> _CropModeTable = new()
    {
        { "0 0 0", "Full" },
        { "0 5 0", "Medium" },
        { "0 6 0", "Small" },
    };

    private static readonly Dictionary<string, string> _SnapFocusDistanceTable = new()
    {
        { "1 0 0", "1 m" },
        { "2 0 0", "1.5 m" },
        { "3 0 0", "2 m" },
        { "3 0 1", "2 m - DOF3" },
        { "3 0 2", "2 m - DOF2" },
        { "3 0 3", "2 m - DOF1" },
        { "4 0 0", "2.5 m" },
        { "5 0 0", "5 m" },
        { "6 0 0", "3.5 m" },
        { "7 0 0", "0.3 m" },
        { "255 0 0", "inf" },
    };

    private static readonly Dictionary<string, string> _HDFTable = new()
    {
        { "0", "Off" },
        { "1", "On" },
        { "2", "Red Filter" },
    };
}
