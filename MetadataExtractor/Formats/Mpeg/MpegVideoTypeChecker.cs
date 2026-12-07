// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using MetadataExtractor.Util;

namespace MetadataExtractor.Formats.Mpeg;

/// <summary>Recognises MPEG-1 and MPEG-2 program streams and elementary video streams by their first start code.</summary>
internal sealed class MpegVideoTypeChecker : ITypeChecker
{
    public int ByteCount => 4;

    public Util.FileType CheckType(byte[] bytes, Stream stream)
        => bytes[0] == 0 && bytes[1] == 0 && bytes[2] == 1 && bytes[3] is >= 0xB0 and <= 0xBF
            ? Util.FileType.Mpeg
            : Util.FileType.Unknown;
}
