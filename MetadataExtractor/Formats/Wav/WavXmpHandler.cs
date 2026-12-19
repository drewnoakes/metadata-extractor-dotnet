// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using MetadataExtractor.Formats.Riff;
using MetadataExtractor.Formats.Xmp;

namespace MetadataExtractor.Formats.Wav;

internal sealed class WavXmpHandler(List<Directory> directories) : IRiffChunkHandler
{
    public void ProcessChunk(string fourCc, byte[] payload)
    {
        if (fourCc == "_PMX")
        {
            directories.Add(new XmpReader().Extract(payload));
        }
    }
}