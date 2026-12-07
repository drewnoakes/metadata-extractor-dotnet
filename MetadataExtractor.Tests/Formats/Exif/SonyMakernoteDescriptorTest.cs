// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using MetadataExtractor.Formats.Exif.Makernotes;

namespace MetadataExtractor.Tests.Formats.Exif;

public sealed class SonyMakernoteDescriptorTest
{
    [Fact]
    public void DescribesNewTags()
    {
        var directory = new SonyType1MakernoteDirectory();
        directory.Set(SonyType1MakernoteDirectory.TagFlashAction, 2);
        directory.Set(SonyType1MakernoteDirectory.TagMeteringMode2, 0x301);
        directory.Set(SonyType1MakernoteDirectory.TagQuality2, new ushort[] { 5, 2 });
        directory.Set(SonyType1MakernoteDirectory.TagVariableLowPassFilter, new ushort[] { 1, 2 });
        directory.Set(SonyType1MakernoteDirectory.TagShadows, 3);
        directory.Set(SonyType1MakernoteDirectory.TagFade, -2);
        directory.Set(SonyType1MakernoteDirectory.TagFocusFrameSize, new ushort[] { 40, 30, 257 });
        directory.Set(SonyType1MakernoteDirectory.TagExposureStandardAdjustment, new Rational(-1, 2));

        Assert.Equal("External Flash Fired", directory.GetDescription(SonyType1MakernoteDirectory.TagFlashAction));
        Assert.Equal("Spot (Standard)", directory.GetDescription(SonyType1MakernoteDirectory.TagMeteringMode2));
        Assert.Equal("Compressed (HQ) RAW + Fine", directory.GetDescription(SonyType1MakernoteDirectory.TagQuality2));
        Assert.Equal("High", directory.GetDescription(SonyType1MakernoteDirectory.TagVariableLowPassFilter));
        Assert.Equal("+3", directory.GetDescription(SonyType1MakernoteDirectory.TagShadows));
        Assert.Equal("-2", directory.GetDescription(SonyType1MakernoteDirectory.TagFade));
        Assert.Equal(" 40x 30", directory.GetDescription(SonyType1MakernoteDirectory.TagFocusFrameSize));
        Assert.Equal("-0.5", directory.GetDescription(SonyType1MakernoteDirectory.TagExposureStandardAdjustment));
    }
}
