// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using System.Buffers.Binary;
using System.Reflection;

namespace MetadataExtractor.Formats.Photoshop;

/// <summary>Unit tests for <see cref="PhotoshopReader"/>.</summary>
public sealed class PhotoshopReaderTest
{
    [Fact]
    public void ExtractDoesNotMutateSharedTagNames()
    {
        var tagNameMap = (Dictionary<int, string>)typeof(PhotoshopDirectory)
            .GetField("TagNameMap", BindingFlags.NonPublic | BindingFlags.Static)!
            .GetValue(null)!;
        var tagNameCount = tagNameMap.Count;
        var bytes = Resource(PhotoshopDirectory.TagClippingPathBlockStart + 1)
            .Concat(Resource(0x0FA0))
            .Concat(Resource(0x1387))
            .ToArray();

        var directory = Assert.IsType<PhotoshopDirectory>(
            new PhotoshopReader().Extract(new SequentialByteArrayReader(bytes), bytes.Length)[0]);

        Assert.Empty(directory.Errors);
        Assert.Equal(tagNameCount, tagNameMap.Count);
        Assert.Equal("Path Info 2", directory.GetTagName(PhotoshopDirectory.TagClippingPathBlockStart + 1));
        Assert.Equal("Plug-in 1 Data", directory.GetTagName(0x0FA0));
        Assert.Equal("Plug-in 1000 Data", directory.GetTagName(0x1387));
        Assert.True(new PhotoshopDirectory().HasTagName(0x0FA0));
    }

    private static byte[] Resource(int id)
    {
        // "8BIM", ID, one-character Pascal name (already even), four data bytes.
        var bytes = new byte[4 + 2 + 2 + 4 + 4];
        "8BIM"u8.CopyTo(bytes);
        BinaryPrimitives.WriteUInt16BigEndian(bytes.AsSpan(4), (ushort)id);
        bytes[6] = 1;
        bytes[7] = (byte)'A';
        BinaryPrimitives.WriteInt32BigEndian(bytes.AsSpan(8), 4);
        return bytes;
    }
}
