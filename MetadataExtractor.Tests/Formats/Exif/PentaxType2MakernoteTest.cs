// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using MetadataExtractor.Formats.Exif.Makernotes;

namespace MetadataExtractor.Formats.Exif;

public sealed class PentaxType2MakernoteTest
{
    [Theory]
    [InlineData(PentaxType2MakernoteDirectory.TagDate, new byte[] { 7, 228, 7, 11 }, "2020-07-11")]
    [InlineData(PentaxType2MakernoteDirectory.TagDate, new byte[] { 7, 232, 2, 29 }, "2024-02-29")]
    [InlineData(PentaxType2MakernoteDirectory.TagTime, new byte[] { 4, 58, 13 }, "04:58:13")]
    [InlineData(PentaxType2MakernoteDirectory.TagTime, new byte[] { 0, 0, 0 }, "00:00:00")]
    [InlineData(PentaxType2MakernoteDirectory.TagDate, new byte[] { 7, 229, 2, 29 }, "7 229 2 29")]
    [InlineData(PentaxType2MakernoteDirectory.TagTime, new byte[] { 24, 0, 0 }, "24 0 0")]
    [InlineData(PentaxType2MakernoteDirectory.TagDate, new byte[] { 7, 228, 7 }, "7 228 7")]
    [InlineData(PentaxType2MakernoteDirectory.TagTime, new byte[] { 4, 58 }, "4 58")]
    public void DescribesDateAndTime(int tag, byte[] value, string expected)
    {
        var directory = new PentaxType2MakernoteDirectory();
        directory.Set(tag, value);

        Assert.Equal(expected, directory.GetDescription(tag));
        Assert.Equal(value, directory.GetByteArray(tag));
    }
}
