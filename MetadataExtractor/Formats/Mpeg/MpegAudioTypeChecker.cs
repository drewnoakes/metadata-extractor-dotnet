// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using System.Buffers.Binary;

namespace MetadataExtractor.Formats.Mpeg;

internal sealed class MpegAudioTypeChecker : ITypeChecker
{
    /*
        MPEG Audio http://www.mp3-tech.org/programmer/frame_header.html

        Bits
        11  Frame sync (all bits must be set)
        2   MPEG Audio version ID
            00 - MPEG Version 2.5 (later extension of MPEG 2)
            01 - Reserved
            10 - MPEG Version 2 (ISO/IEC 13818-3)
            11 - MPEG Version 1 (ISO/IEC 11172-3)
        2   Layer description
            00 - Reserved
            01 - Layer III
            10 - Layer II
            11 - Layer I

        Additional bits contain more information, but are not required for file type identification.

        MP3 with ID3V2-Tags https://id3.org/id3v2.4.0-structure
        MP3-File with ID3V2-Tagging at start
     */

    public int ByteCount => 3;

    public Util.FileType CheckType(ReadOnlySpan<byte> bytes, Stream stream)
    {
        // MP3-File with "ID3" at start
        if (bytes.StartsWith("ID3"u8))
            return Util.FileType.Mp3;

        // MPEG audio requires the first 11 bits to be set
        if (bytes[0] != 0xFF || (bytes[1] & 0xE0) != 0xE0)
            return Util.FileType.Unknown;

        // The MPEG Audio version ID value of 01 is reserved
        int version = (bytes[1] >> 3) & 3;
        if (version == 1)
            return Util.FileType.Unknown;

        // The layer description value of 00 is reserved
        int layerDescription = (bytes[1] >> 1) & 3;
        if (layerDescription == 0)
            return Util.FileType.Unknown;

        // The bitrate index value of 1111 is disallowed
        int bitrateIndex = bytes[2] >> 4;
        if (bitrateIndex == 0x0F)
            return Util.FileType.Unknown;

        // Sampling frequency index 11 is reserved in every MPEG audio version.
        if ((bytes[2] & 0x0C) == 0x0C)
            return Util.FileType.Unknown;

        if (LooksLikeLittleEndianText(bytes))
            return Util.FileType.Unknown;

        return Util.FileType.Mp3;
    }

    private static bool LooksLikeLittleEndianText(ReadOnlySpan<byte> prefix)
    {
        // FF FE can also start a protected MPEG-1 Layer I frame. Its bitrate index
        // can be zero (free format), so neither BOM alone rules out audio.
        const int utf32Length = 4 + 3 * 4;
        const int utf16Length = 2 + 8 * 2;
        if (prefix.Length < utf32Length || prefix[0] != 0xFF || prefix[1] != 0xFE)
            return false;

        // Check the longer BOM first. Three complete UTF-32 scalars fit in the
        // prefix already buffered for TGA, including supplementary characters.
        if (prefix[2] == 0 && prefix[3] == 0)
        {
            for (int i = 4; i < utf32Length; i += 4)
            {
                if (!IsTextCharacter(BinaryPrimitives.ReadUInt32LittleEndian(prefix.Slice(i))))
                    return false;
            }

            return true;
        }

        if (prefix.Length < utf16Length)
            return false;

        // Count only aligned high-byte zeroes. Requiring half of the eight units
        // to have one allows mixed scripts without treating every valid code point as text.
        int zeroHighBytes = 0;
        for (int i = 2; i < utf16Length; i += 2)
        {
            var value = BinaryPrimitives.ReadUInt16LittleEndian(prefix.Slice(i));
            if (!IsTextCharacter(value))
                return false;
            if (value <= 0xFF)
                zeroHighBytes++;
        }

        return zeroHighBytes >= 4;

        // Accept tabs and line breaks, but exclude NUL padding, other controls,
        // surrogate code points and values beyond the Unicode range.
        static bool IsTextCharacter(uint value) => value is
            9 or 10 or 13 or >= 0x20 and <= 0x7E or >= 0xA0 and < 0xD800 or >= 0xE000 and <= 0x10FFFF;
    }
}
