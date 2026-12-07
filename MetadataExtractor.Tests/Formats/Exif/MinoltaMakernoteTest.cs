// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using System.Text;
using MetadataExtractor.Formats.Exif.Makernotes;
using MetadataExtractor.IO;

namespace MetadataExtractor.Formats.Exif;

public sealed class MinoltaMakernoteTest
{
    [Fact]
    public void ReadsKonicaMinoltaNote()
    {
        var stream = new MemoryStream();
        void Bytes(params byte[] values) => stream.Write(values, 0, values.Length);
        void U16(int value) => Bytes((byte)value, (byte)(value >> 8));
        void U32(int value) { U16(value & 0xffff); U16(value >> 16); }
        void Entry(int tag, int type, int count, int value) { U16(tag); U16(type); U32(count); U32(value); }

        Bytes((byte)'I', (byte)'I', 42, 0); U32(8);
        U16(2); Entry(0x010F, 2, 15, 38); Entry(0x8769, 4, 1, 54); U32(0);
        Bytes(Encoding.ASCII.GetBytes("KONICA MINOLTA\0")); Bytes(0);
        U16(1); Entry(0x927C, 7, 18, 72); U32(0);
        U16(1); Entry(0x0102, 4, 1, 2); U32(0);

        var directories = new ExifReader().Extract(new ByteArrayReader(stream.ToArray()), exifStartOffset: 0).ToList();

        var minolta = Assert.Single(directories.OfType<MinoltaMakernoteDirectory>());
        Assert.Empty(minolta.Errors);
        Assert.Equal("Fine", minolta.GetDescription(MinoltaMakernoteDirectory.TagQuality));
    }

    [Fact]
    public void DescribesCasioAndSigmaTags()
    {
        var casio = new CasioType2MakernoteDirectory();
        casio.Set(CasioType2MakernoteDirectory.TagAutoIso, 7);
        casio.Set(CasioType2MakernoteDirectory.TagVideoQuality, 4);
        Assert.Equal("On (high sensitivity)", casio.GetDescription(CasioType2MakernoteDirectory.TagAutoIso));
        Assert.Equal("Full HD (1080p)", casio.GetDescription(CasioType2MakernoteDirectory.TagVideoQuality));

        var sigma = new SigmaMakernoteDirectory();
        sigma.Set(SigmaMakernoteDirectory.TagColorMode, 8);
        Assert.Equal("FOV Classic Blue", sigma.GetDescription(SigmaMakernoteDirectory.TagColorMode));
    }
}
