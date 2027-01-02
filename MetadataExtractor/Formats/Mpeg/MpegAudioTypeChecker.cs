// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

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

        if (LooksLikeUtf16LeText(bytes))
            return Util.FileType.Unknown;

        return Util.FileType.Mp3;
    }

    private static bool LooksLikeUtf16LeText(ReadOnlySpan<byte> prefix)
    {
        // FF FE can start both UTF-16LE text and a protected MPEG-1 Layer I frame.
        // The detector already buffers 18 bytes for TGA. Requiring all eight code units
        // after the BOM to look like text reduces false matches without reading more data.
        const int length = 2 + 8 * 2;
        if (prefix.Length < length || prefix[0] != 0xFF || prefix[1] != 0xFE)
            return false;

        // A zero high byte limits the check to Latin-1. Allow tabs and line breaks
        // alongside printable characters so a leading newline counts, but NUL padding does not.
        for (int i = 2; i < length; i += 2)
        {
            if (prefix[i + 1] != 0 || prefix[i] is not (9 or 10 or 13 or >= 0x20 and <= 0x7E or >= 0xA0))
                return false;
        }

        return true;
    }
}
