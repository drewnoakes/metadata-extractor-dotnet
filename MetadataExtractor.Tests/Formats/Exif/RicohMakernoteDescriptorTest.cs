// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using MetadataExtractor.Formats.Exif.Makernotes;

namespace MetadataExtractor.Tests.Formats.Exif;

public sealed class RicohMakernoteDescriptorTest
{
    [Fact]
    public void DescribesLookupTags()
    {
        var directory = new RicohMakernoteDirectory();
        directory.Set(RicohMakernoteDirectory.TagRecordingFormat, 3);
        directory.Set(RicohMakernoteDirectory.TagFocusMode, 9);
        directory.Set(RicohMakernoteDirectory.TagFlashMode, 4);
        directory.Set(RicohMakernoteDirectory.TagCropMode, 2);
        directory.Set(RicohMakernoteDirectory.TagHueAdjust, 99);

        Assert.Equal("DNG", directory.GetDescription(RicohMakernoteDirectory.TagRecordingFormat));
        Assert.Equal("Pinpoint AF", directory.GetDescription(RicohMakernoteDirectory.TagFocusMode));
        Assert.Equal("Slow Sync", directory.GetDescription(RicohMakernoteDirectory.TagFlashMode));
        Assert.Equal("On (47mm)", directory.GetDescription(RicohMakernoteDirectory.TagCropMode));
        Assert.Equal("Unknown (99)", directory.GetDescription(RicohMakernoteDirectory.TagHueAdjust));
    }

    [Fact]
    public void DescribesContrastAndFlashCompensation()
    {
        var directory = new RicohMakernoteDirectory();
        directory.Set(RicohMakernoteDirectory.TagContrast, int.MaxValue);
        directory.Set(RicohMakernoteDirectory.TagFlashExposureComp, new Rational(-1, 3));
        directory.Set(RicohMakernoteDirectory.TagManualFlashOutput, new Rational(-72, 1));
        directory.Set(RicohMakernoteDirectory.TagFocalLength, new Rational(185, 10));

        Assert.Equal("MAX", directory.GetDescription(RicohMakernoteDirectory.TagContrast));
        Assert.Equal("-0.3", directory.GetDescription(RicohMakernoteDirectory.TagFlashExposureComp));
        Assert.Equal("1/2.8", directory.GetDescription(RicohMakernoteDirectory.TagManualFlashOutput));
        Assert.Equal("18.5 mm", directory.GetDescription(RicohMakernoteDirectory.TagFocalLength));
    }
}
