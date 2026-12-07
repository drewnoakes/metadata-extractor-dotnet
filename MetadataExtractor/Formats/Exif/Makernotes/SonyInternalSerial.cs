// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using System.Text.RegularExpressions;

namespace MetadataExtractor.Formats.Exif.Makernotes;

/// <summary>
/// Reads the internal serial number from the enciphered Sony maker note tag 0x9050. The block is deciphered like
/// ExifTool does and the serial number is read at a position that depends on the camera model.
/// </summary>
internal static class SonyInternalSerial
{
    private const int MaxBlockSize = 4096;

    // The deciphered byte of an enciphered one. The enciphering is b^3 mod 249 for the bytes 2 to 247.
    private static readonly byte[] _decipherTable = CreateDecipherTable();

    private static byte[] CreateDecipherTable()
    {
        var table = new byte[256];
        for (var i = 0; i < table.Length; i++)
            table[i] = (byte)i;

        // The smallest byte wins when several have the same enciphered value, as with the translation table of ExifTool
        for (var b = 247; b >= 2; b--)
            table[b * b * b % 249] = (byte)b;

        return table;
    }

    /// <summary>Deciphers the bytes of an enciphered Sony block.</summary>
    internal static byte[] Decipher(byte[] block)
    {
        var result = new byte[block.Length];
        for (var i = 0; i < block.Length; i++)
            result[i] = _decipherTable[block[i]];
        return result;
    }

    /// <summary>The serial number in lower case hexadecimal, or null if the model or block has none.</summary>
    public static string? Read(string? model, byte[]? block)
    {
        if (model is null || block is null || block.Length > MaxBlockSize || GetSerialPosition(model, block) is not var (offset, length))
            return null;

        if (block.Length <= offset + length)
            return null;

        var serial = new char[length * 2];
        for (var i = 0; i < length; i++)
        {
            var value = _decipherTable[block[offset + i]];
            serial[i * 2] = "0123456789abcdef"[value >> 4];
            serial[i * 2 + 1] = "0123456789abcdef"[value & 0xf];
        }

        return new string(serial);
    }

    /// <summary>The offset and length of the serial number in the deciphered Tag9050 block of the model, as in ExifTool, or null.</summary>
    private static (int Offset, int Length)? GetSerialPosition(string model, byte[] block)
    {
        model = model.TrimEnd('\0', ' ');

        if (Regex.IsMatch(model, @"^(ILCE-(6700|7CM2|7CR)|ILME-FX2|ZV-(E1|E10M2))\b"))
            return model.StartsWith("ZV-E10M2", StringComparison.Ordinal) ? null : (0x38, 6);

        if (Regex.IsMatch(model, @"^(ILCE-(1\b|7M4|7RM5|7SM3)|ILME-FX3)"))
            return Regex.IsMatch(model, "^ILCE-1") ? (0x8A, 6) : (0x88, 6);

        if (Regex.IsMatch(model, @"^(ILCE-(6100A?|6300|6400A?|6500|6600|7C|7M3|7RM2|7RM3A?|7RM4A?|7SM2|9|9M2)|ILCA-99M2|ZV-E10)\b"))
            return (0x88, 6);

        // Newer models use the Tag9050d layout if the block starts with five zero bytes
        if (Regex.IsMatch(model, "^ILCE-(1M2|7M5|7RM6)") && block.Length >= 5 && block.Take(5).All(b => b == 0))
            return (0x38, 6);

        // The first Tag9050 layout, used by the older models. Newer and compact models have no valid block.
        if (Regex.IsMatch(model, @"^(DSC-|Stellar|ZV-|ILME-|ILCA-99M2|ILCE-(1|6100|6300|6400|6500|6600|6700|7C|7M3|7M4|7M5|7RM2|7RM3|7RM4|7RM5|7RM6|7SM2|7SM3|9))")
            || Regex.IsMatch(model, @"^(Lunar|NEX-(5N|7|VG20E))"))
        {
            return null;
        }

        return Regex.IsMatch(model, "^(SLT-|HV|ILCA-)") ? (0xF0, 5) : (0x7C, 4);
    }
}
