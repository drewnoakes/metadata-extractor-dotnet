// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using MetadataExtractor.Formats.Exif.Makernotes;

namespace MetadataExtractor.Tests.Formats.Exif;

public sealed class PanasonicMakernoteDescriptorTest
{
    [Fact]
    public void DescribesNewTags()
    {
        var directory = new PanasonicMakernoteDirectory();
        directory.Set(PanasonicMakernoteDirectory.TagBatteryLevel, 7);
        directory.Set(PanasonicMakernoteDirectory.TagVideoBurstMode, 0x28);
        directory.Set(PanasonicMakernoteDirectory.TagAfSubjectDetection, 13);
        directory.Set(PanasonicMakernoteDirectory.TagPostFocusMerging, new uint[] { 0, 0 });
        directory.Set(PanasonicMakernoteDirectory.TagSensorType, 5);

        Assert.Equal("Near Full", directory.GetDescription(PanasonicMakernoteDirectory.TagBatteryLevel));
        Assert.Equal("4K Burst (Start/Stop)", directory.GetDescription(PanasonicMakernoteDirectory.TagVideoBurstMode));
        Assert.Equal("Airplane (nose priority)", directory.GetDescription(PanasonicMakernoteDirectory.TagAfSubjectDetection));
        Assert.Equal("Post Focus Auto Merging or None", directory.GetDescription(PanasonicMakernoteDirectory.TagPostFocusMerging));
        Assert.Equal("Unknown (5)", directory.GetDescription(PanasonicMakernoteDirectory.TagSensorType));
    }
}
