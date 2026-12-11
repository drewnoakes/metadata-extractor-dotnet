// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using System.Buffers.Binary;
using System.Text;
using System.Threading.Tasks;
using MetadataExtractor.Formats.Crw;
using MetadataExtractor.Util;

namespace MetadataExtractor.Tests.Formats.Crw;

// The files in this suite are generated here, so they only exercise the layout as understood from the specification and ExifTool.
public sealed class CrwReaderTest
{
    private static IReadOnlyList<Directory> Read(byte[] bytes, FileType expected)
    {
        using var stream = new MemoryStream(bytes);
        Assert.Equal(expected, FileTypeDetector.DetectFileType(stream));
        return ImageMetadataReader.ReadMetadata(stream);
    }

    private static byte[] Concat(params byte[][] parts) => parts.SelectMany(p => p).ToArray();

    private static byte[] Ascii(string text) => Encoding.ASCII.GetBytes(text);

    private static byte[] UInt32Le(uint value)
    {
        var bytes = new byte[4];
        BinaryPrimitives.WriteUInt32LittleEndian(bytes, value);
        return bytes;
    }

    private static byte[] UInt16Le(int value)
    {
        var bytes = new byte[2];
        BinaryPrimitives.WriteUInt16LittleEndian(bytes, (ushort)value);
        return bytes;
    }

    [Fact]
    public void ReadsCrwRecords()
    {
        // The heap holds the data of the records, then the record table, then the offset of the table.
        var makeModel = Ascii("Canon\0Canon EOS D60\0");
        var timestamp = Concat(UInt32Le(1_121_697_045), new byte[8]);
        var serial = UInt32Le(1234567);

        var data = Concat(makeModel, timestamp, serial);
        var tableOffset = (uint)data.Length;
        byte[] Entry(int tag, uint size, uint offset) => Concat(UInt16Le(tag), UInt32Le(size), UInt32Le(offset));
        var table = Concat(
            UInt16Le(3),
            Entry(0x080A, (uint)makeModel.Length, 0),
            Entry(0x180E, (uint)timestamp.Length, (uint)makeModel.Length),
            Entry(0x180B, 4, (uint)(makeModel.Length + timestamp.Length)));

        var header = Concat(Ascii("II"), UInt32Le(26), Ascii("HEAPCCDR"), new byte[12]);
        var crw = Concat(header, data, table, UInt32Le(tableOffset));

        var directory = Assert.Single(Read(crw, FileType.Crw).OfType<CrwDirectory>());

        Assert.Equal("Canon", directory.GetString(CrwDirectory.TagMake));
        Assert.Equal("Canon EOS D60", directory.GetString(CrwDirectory.TagModel));
        Assert.Equal("0001234567", directory.GetString(CrwDirectory.TagSerialNumber));
        Assert.Equal(new DateTime(2005, 7, 18, 14, 30, 45, DateTimeKind.Utc), directory.GetObject(CrwDirectory.TagDateTimeOriginal));
    }

    private static byte[] CrwEntry(int tag, int size, int offset) => Concat(UInt16Le(tag), UInt32Le((uint)size), UInt32Le((uint)offset));

    // A heap holds the data of the records, then the record table, then the offset of the table.
    private static byte[] CrwHeap(byte[] data, params byte[][] entries) => Concat(data, UInt16Le(entries.Length), Concat(entries), UInt32Le((uint)data.Length));

    [Fact]
    public void ReadsCrwInlineUserComment()
    {
        // Records with the storage type 0x4000 hold their 8 bytes of data in the table entry, in place of the size and offset.
        var heap = CrwHeap([], Concat(UInt16Le(0x4805), Ascii("inline\0\0")));
        var crw = Concat(Ascii("II"), UInt32Le(26), Ascii("HEAPCCDR"), new byte[12], heap);

        var directory = Assert.Single(Read(crw, FileType.Crw).OfType<CrwDirectory>());

        Assert.Equal("inline", directory.GetString(CrwDirectory.TagUserComment));
    }

    [Fact]
    public async Task ReadsCrwWithRepeatedChildHeapReferences()
    {
        // Every level references the heap of the level below 500 times, which is more than 10^13 visits unless heaps are only read once.
        var heap = CrwHeap(Ascii("Canon\0Canon EOS D60\0"), CrwEntry(0x080A, 20, 0));
        for (var level = 0; level < 4; level++)
            heap = CrwHeap(heap, Enumerable.Repeat(CrwEntry(0x2800, heap.Length, 0), 500).ToArray());

        var crw = Concat(Ascii("II"), UInt32Le(26), Ascii("HEAPCCDR"), new byte[12], heap);

        var task = Task.Run(() => Read(crw, FileType.Crw));

        Assert.Same(task, await Task.WhenAny(task, Task.Delay(TimeSpan.FromSeconds(10))));
        Assert.Equal("Canon EOS D60", Assert.Single((await task).OfType<CrwDirectory>()).GetString(CrwDirectory.TagModel));
    }

    [Fact]
    public void TruncatedFilesDoNotThrow()
    {
        var (bytes, type) = (Concat(Ascii("II"), UInt32Le(26), Ascii("HEAPCCDR"), new byte[12], UInt32Le(100)), FileType.Crw);

        Assert.NotEmpty(Read(bytes, type));
    }
}
