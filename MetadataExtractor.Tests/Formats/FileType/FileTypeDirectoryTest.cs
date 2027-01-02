// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MetadataExtractor.Formats.FileType;

public sealed class FileTypeDirectoryTest
{
    [Fact]
    public void ExposesDetectedFileType()
    {
        var directory = new FileTypeDirectory(Util.FileType.Mp4);

        Assert.Equal("MP4", directory.DetectedFileTypeName);
        Assert.Equal("MPEG-4 Part 14", directory.DetectedFileTypeLongName);
        Assert.Equal("video/mp4", directory.DetectedFileMimeType);
        Assert.Equal("mp4", directory.ExpectedFileNameExtension);
    }

    [Fact]
    public void ReturnsNullForMissingTags()
    {
        var directory = new FileTypeDirectory(Util.FileType.Unknown);

        Assert.Null(directory.DetectedFileMimeType);
        Assert.Null(directory.ExpectedFileNameExtension);
    }

    [Fact]
    public void ReflectsChangesToTags()
    {
        var directory = new FileTypeDirectory(Util.FileType.Mp4);

        directory.Set(FileTypeDirectory.TagExpectedFileNameExtension, "m4a");
        directory.RemoveTag(FileTypeDirectory.TagDetectedFileTypeName);

        Assert.Equal("m4a", directory.ExpectedFileNameExtension);
        Assert.Null(directory.DetectedFileTypeName);
    }
}
