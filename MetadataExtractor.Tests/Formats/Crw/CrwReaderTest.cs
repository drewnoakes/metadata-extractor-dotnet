// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using System.Buffers.Binary;
using System.Threading.Tasks;
using MetadataExtractor.Formats.Crw;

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
        // The time zone is not known, so the kind must not claim UTC.
        var dateTime = Assert.IsType<DateTime>(directory.GetObject(CrwDirectory.TagDateTimeOriginal));
        Assert.Equal(new DateTime(2005, 7, 18, 14, 30, 45), dateTime);
        Assert.Equal(DateTimeKind.Unspecified, dateTime.Kind);
    }

    [Fact]
    public void ReadsCrwThatStartsAfterAPrefix()
    {
        var heap = CrwHeap([], Concat(UInt16Le(0x4805), Ascii("inline\0\0")));
        var crw = Concat(Ascii("II"), UInt32Le(26), Ascii("HEAPCCDR"), new byte[12], heap);

        using var stream = new MemoryStream(Concat(new byte[100], crw));
        stream.Position = 100;
        var directory = Assert.Single(CrwMetadataReader.ReadMetadata(stream).OfType<CrwDirectory>());

        Assert.Equal("inline", directory.GetString(CrwDirectory.TagUserComment));
    }

    [Fact]
    public void IgnoresRecordsWithReservedStorageTypes()
    {
        // 0x9817 and 0xD817 use the reserved storage types, so only the valid 0x1817 record gives the file number.
        var data = UInt32Le(1161602);
        var heap = CrwHeap(data,
            Concat(UInt16Le(0x9817), UInt32Le(1), UInt32Le(2)),
            Concat(UInt16Le(0xD817), UInt32Le(3), UInt32Le(4)),
            CrwEntry(0x1817, 4, 0));
        var crw = Concat(Ascii("II"), UInt32Le(26), Ascii("HEAPCCDR"), new byte[12], heap);

        var directory = Assert.Single(Read(crw, FileType.Crw).OfType<CrwDirectory>());

        Assert.Equal("116-1602", directory.GetString(CrwDirectory.TagFileNumber));
    }

    [Fact]
    public void ReadsFocalLengthRecord()
    {
        var makeModel = Ascii("Canon\0Canon EOS 20D\0");
        var data = new List<byte>();
        var entries = new List<byte[]>();
        void AddRecord(int tag, byte[] bytes)
        {
            entries.Add(CrwEntry(tag, bytes.Length, data.Count));
            data.AddRange(bytes);
        }

        AddRecord(0x080A, makeModel);
        // The camera settings hold the focal units per mm at index 25 (index 0 is the size of the array).
        var settings = new ushort[27];
        settings[0] = 54;
        settings[25] = 8;
        AddRecord(0x102D, settings.SelectMany(v => UInt16Le(v)).ToArray());
        // Zoom lens, 400 units of 1/8 mm, and a focal plane of 0.88 x 0.59 inch.
        AddRecord(0x1029, Concat(UInt16Le(2), UInt16Le(400), UInt16Le(880), UInt16Le(590)));
        var crw = Concat(Ascii("II"), UInt32Le(26), Ascii("HEAPCCDR"), new byte[12], CrwHeap(data.ToArray(), entries.ToArray()));

        var directory = Assert.Single(Read(crw, FileType.Crw).OfType<CrwDirectory>());

        Assert.Equal("Zoom", directory.GetDescription(CrwDirectory.TagFocalType));
        Assert.Equal("50 mm", directory.GetDescription(CrwDirectory.TagFocalLength));
        Assert.Equal("22.35 mm", directory.GetDescription(CrwDirectory.TagFocalPlaneXSize));
        Assert.Equal("14.99 mm", directory.GetDescription(CrwDirectory.TagFocalPlaneYSize));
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
    public void ReadsCrwInlineScalars()
    {
        // Inline records are padded to 8 bytes, but the scalars are only 2 or 4 bytes wide.
        byte[] Inline(int tag, byte[] value) => Concat(UInt16Le(tag), value, new byte[8 - value.Length]);
        var heap = CrwHeap([],
            Inline(0x501C, UInt16Le(100)),
            Inline(0x50AE, UInt16Le(5200)),
            Inline(0x50B4, UInt16Le(1)),
            Inline(0x5817, UInt32Le(1161602)),
            Inline(0x5834, UInt32Le(0x80000170)));
        var crw = Concat(Ascii("II"), UInt32Le(26), Ascii("HEAPCCDR"), new byte[12], heap);

        var directory = Assert.Single(Read(crw, FileType.Crw).OfType<CrwDirectory>());

        Assert.Equal(100, directory.GetInt32(CrwDirectory.TagBaseIso));
        Assert.Equal(5200, directory.GetInt32(CrwDirectory.TagColorTemperature));
        Assert.Equal(1, directory.GetInt32(CrwDirectory.TagColorSpace));
        Assert.Equal("116-1602", directory.GetString(CrwDirectory.TagFileNumber));
        Assert.Equal(0x80000170u, directory.GetObject(CrwDirectory.TagModelId));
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

    [Theory]
    [InlineData(4, 0u)] // too short to hold a record table and its offset
    [InlineData(10, 100u)] // the table offset points past the heap
    public void TruncatedRootHeapIsReported(int heapLength, uint tableOffset)
    {
        var heap = Concat(new byte[heapLength - 4], UInt32Le(tableOffset));
        var crw = Concat(Ascii("II"), UInt32Le(26), Ascii("HEAPCCDR"), new byte[12], heap);

        var directory = Assert.Single(Read(crw, FileType.Crw).OfType<CrwDirectory>());

        Assert.Contains(directory.Errors, e => e.Contains("root heap"));
    }

    [Fact]
    public void ReadsCameraDetailsAndCanonArrays()
    {
        var strings = new (int Tag, string Text)[]
        {
            (0x0810, "Test Owner"), (0x080B, "Firmware Version 1.1.1"), (0x080D, "USA"), (0x0815, "CRW:EOS DIGITAL REBEL CMOS RAW"),
            (0x0816, "CRW_1602.CRW"), (0x0817, "CRW_1602.THM"),
        };
        var data = new List<byte>();
        var entries = new List<byte[]>();
        void AddRecord(int tag, byte[] bytes)
        {
            entries.Add(CrwEntry(tag, bytes.Length, data.Count));
            data.AddRange(bytes);
        }

        foreach (var (tag, text) in strings)
            AddRecord(tag, Ascii(text + "\0"));
        AddRecord(0x1817, UInt32Le(1161602));
        AddRecord(0x1834, UInt32Le(0x80000170));
        AddRecord(0x101C, UInt16Le(100));
        AddRecord(0x10AE, UInt16Le(5200));
        AddRecord(0x10B4, UInt16Le(1));
        AddRecord(0x10B5, Concat(UInt16Le(10), UInt16Le(3), UInt16Le(1), UInt16Le(2048), UInt16Le(1360)));
        // The camera settings array starts with its size in bytes, then the macro mode.
        AddRecord(0x102D, Concat(UInt16Le(6), UInt16Le(2), UInt16Le(2)));

        var crw = Concat(Ascii("II"), UInt32Le(26), Ascii("HEAPCCDR"), new byte[12], CrwHeap(data.ToArray(), entries.ToArray()));

        var directories = Read(crw, FileType.Crw);
        var directory = Assert.Single(directories.OfType<CrwDirectory>());

        Assert.Equal("Test Owner", directory.GetString(CrwDirectory.TagOwnerName));
        Assert.Equal("Firmware Version 1.1.1", directory.GetString(CrwDirectory.TagFirmwareVersion));
        Assert.Equal("USA", directory.GetString(CrwDirectory.TagRomOperationMode));
        Assert.Equal("CRW:EOS DIGITAL REBEL CMOS RAW", directory.GetString(CrwDirectory.TagImageType));
        Assert.Equal("CRW_1602.CRW", directory.GetString(CrwDirectory.TagOriginalFileName));
        Assert.Equal("CRW_1602.THM", directory.GetString(CrwDirectory.TagThumbnailFileName));
        Assert.Equal("116-1602", directory.GetString(CrwDirectory.TagFileNumber));
        Assert.Equal("EOS Digital Rebel / 300D / Kiss Digital", directory.GetDescription(CrwDirectory.TagModelId));
        Assert.Equal(100, directory.GetInt32(CrwDirectory.TagBaseIso));
        Assert.Equal(5200, directory.GetInt32(CrwDirectory.TagColorTemperature));
        Assert.Equal("sRGB", directory.GetDescription(CrwDirectory.TagColorSpace));
        Assert.Equal("Fine", directory.GetDescription(CrwDirectory.TagRawJpgQuality));
        Assert.Equal("Medium", directory.GetDescription(CrwDirectory.TagRawJpgSize));
        Assert.Equal(2048, directory.GetInt32(CrwDirectory.TagRawJpgWidth));
        Assert.Equal(1360, directory.GetInt32(CrwDirectory.TagRawJpgHeight));

        var makernote = Assert.Single(directories.OfType<MetadataExtractor.Formats.Exif.Makernotes.CanonMakernoteDirectory>());
        Assert.Equal(2, makernote.GetInt32(0xC100 + 1));
    }
}
