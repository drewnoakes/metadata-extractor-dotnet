// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using System.Text;
using MetadataExtractor.Formats.Exif.Makernotes;
using MetadataExtractor.IO;

namespace MetadataExtractor.Formats.Exif;

/// <summary>Checks that Pentax style maker notes are read as <see cref="PentaxType2MakernoteDirectory"/>.</summary>
public sealed class PentaxMakernoteRoutingTest
{
    private const int ModelId = 76830; // K10D
    private const string Artist = "Tester";

    [Theory]
    [CombinatorialData]
    public void ReadsPentaxNotes(bool bigEndian, bool aoc, [CombinatorialValues("PENTAX Corporation", "RICOH IMAGING COMPANY, LTD.", "SAMSUNG")] string make)
    {
        var directories = new ExifReader().Extract(new ByteArrayReader(Build(bigEndian, aoc, make, model: "Camera")), exifStartOffset: 0).ToList();

        var pentax = Assert.Single(directories.OfType<PentaxType2MakernoteDirectory>());
        Assert.Empty(pentax.Errors);
        Assert.Equal(ModelId, pentax.GetInt32(PentaxType2MakernoteDirectory.TagPentaxModelId));
        Assert.Equal(2, pentax.GetInt32(PentaxType2MakernoteDirectory.TagQuality));
        Assert.Equal(Artist, pentax.GetString(PentaxType2MakernoteDirectory.TagArtist));
        Assert.Equal("K10D", pentax.GetDescription(PentaxType2MakernoteDirectory.TagPentaxModelId));
        Assert.Empty(directories.OfType<CasioType2MakernoteDirectory>());

        var cameraInfo = Assert.Single(directories.OfType<PentaxCameraInfoDirectory>());
        Assert.Same(pentax, cameraInfo.Parent);
        Assert.Empty(cameraInfo.Errors);
        Assert.Equal(1234567, cameraInfo.GetInt32(PentaxCameraInfoDirectory.TagInternalSerialNumber));
        Assert.Equal("2007:01:15", cameraInfo.GetDescription(PentaxCameraInfoDirectory.TagManufactureDate));
        Assert.Equal("8.1 (camera has been serviced)", cameraInfo.GetDescription(PentaxCameraInfoDirectory.TagProductionCode));
        Assert.Equal(ModelId, cameraInfo.GetInt32(PentaxCameraInfoDirectory.TagPentaxModelId));
    }

    [Theory]
    [CombinatorialData]
    public void ReadsPentaxNoteOfDngPrivateData(bool bigEndian, [CombinatorialValues("PENTAX ", "SAMSUNG")] string signature)
    {
        var bytes = BuildDng(bigEndian, signature);
        var directories = new ExifReader().Extract(new ByteArrayReader(bytes), exifStartOffset: 0).ToList();

        var pentax = Assert.Single(directories.OfType<PentaxType2MakernoteDirectory>());
        Assert.Empty(pentax.Errors);
        Assert.Equal(ModelId, pentax.GetInt32(PentaxType2MakernoteDirectory.TagPentaxModelId));
        Assert.Equal(Artist, pentax.GetString(PentaxType2MakernoteDirectory.TagArtist));
        Assert.Single(directories.OfType<PentaxCameraInfoDirectory>());

        // The tag itself is still reported
        var ifd0 = Assert.Single(directories.OfType<ExifIfd0Directory>());
        Assert.True(ifd0.ContainsTag(0xC634));
    }

    [Fact]
    public void KeepsCasioStyleNoteOfOptio330Rs()
    {
        var directories = new ExifReader().Extract(new ByteArrayReader(Build(bigEndian: false, aoc: true, "PENTAX Corporation", model: "PENTAX Optio 330RS")), exifStartOffset: 0).ToList();

        Assert.Empty(directories.OfType<PentaxType2MakernoteDirectory>());
        Assert.Single(directories.OfType<CasioType2MakernoteDirectory>());
    }

    private static byte[] Build(bool bigEndian, bool aoc, string make, string model)
    {
        var stream = new MemoryStream();
        void Bytes(params byte[] values) => stream.Write(values, 0, values.Length);
        void U16(int value) => Bytes(bigEndian ? [(byte)(value >> 8), (byte)value] : [(byte)value, (byte)(value >> 8)]);
        void U32(int value) { if (bigEndian) { U16(value >> 16); U16(value & 0xffff); } else { U16(value & 0xffff); U16(value >> 16); } }
        void Entry(int tag, int type, int count, int value, bool shortValue = false)
        {
            U16(tag); U16(type); U32(count);
            if (shortValue) { U16(value); U16(0); } else { U32(value); }
        }
        byte[] Text(string value) => [.. Encoding.ASCII.GetBytes(value), 0];

        var makeBytes = Text(make);
        var modelBytes = Text(model);
        var artistBytes = Text(Artist);

        // TIFF header
        Bytes(bigEndian ? [(byte)'M', (byte)'M'] : [(byte)'I', (byte)'I']);
        U16(42);
        U32(8);

        // IFD0: Make, Model, Exif IFD pointer
        const int ifd0Size = 2 + 3 * 12 + 4;
        int makeOffset = 8 + ifd0Size;
        int modelOffset = makeOffset + makeBytes.Length;
        int exifOffset = modelOffset + modelBytes.Length;
        U16(3);
        Entry(0x010F, 2, makeBytes.Length, makeOffset);
        Entry(0x0110, 2, modelBytes.Length, modelOffset);
        Entry(0x8769, 4, 1, exifOffset);
        U32(0);
        Bytes(makeBytes);
        Bytes(modelBytes);

        // Exif IFD: MakerNote
        const int exifSize = 2 + 12 + 4;
        int noteOffset = exifOffset + exifSize;
        byte[] header = aoc
            ? [.. "AOC\0"u8, (byte)(bigEndian ? 'M' : 'I'), (byte)(bigEndian ? 'M' : 'I')]
            : [.. "PENTAX \0"u8, (byte)(bigEndian ? 'M' : 'I'), (byte)(bigEndian ? 'M' : 'I')];
        int ifdSize = 2 + 4 * 12 + 4;
        // AOC notes use offsets relative to the TIFF header, "PENTAX " notes relative to the note
        int artistOffset = (aoc ? noteOffset : 0) + header.Length + ifdSize;
        int cameraInfoOffset = artistOffset + artistBytes.Length;
        const int cameraInfoLength = 20;
        int noteLength = header.Length + ifdSize + artistBytes.Length + cameraInfoLength;
        U16(1);
        Entry(0x927C, 7, noteLength, noteOffset);
        U32(0);

        // Maker note
        Bytes(header);
        U16(4);
        Entry(0x0005, 4, 1, ModelId);
        Entry(0x0008, 3, 1, 2, shortValue: true);
        Entry(0x022E, 2, artistBytes.Length, artistOffset);
        Entry(0x0215, 7, cameraInfoLength, cameraInfoOffset);
        U32(0);
        Bytes(artistBytes);

        // Camera info: model ID, manufacture date, production code (two values) and serial number
        U32(ModelId);
        U32(20070115);
        U32(8);
        U32(1);
        U32(1234567);

        return stream.ToArray();
    }

    [Theory]
    [CombinatorialData]
    public void ReadsPentaxNoteOfAviFiles(bool bigEndian, [CombinatorialValues("hymn", "mknt")] string chunk)
    {
        // The note is the block of the DNG private data, which also has offsets relative to its start
        var note = BuildDng(bigEndian, "PENTAX ").Skip(8 + 2 + 12 + 4).ToArray();
        var directories = Avi.AviMetadataReader.ReadMetadata(new MemoryStream(BuildAvi(chunk, note)));

        var pentax = Assert.Single(directories.OfType<PentaxType2MakernoteDirectory>());
        Assert.Empty(pentax.Errors);
        Assert.Equal(ModelId, pentax.GetInt32(PentaxType2MakernoteDirectory.TagPentaxModelId));
        Assert.Equal(Artist, pentax.GetString(PentaxType2MakernoteDirectory.TagArtist));
        Assert.Equal(1234567, Assert.Single(directories.OfType<PentaxCameraInfoDirectory>()).GetInt32(PentaxCameraInfoDirectory.TagInternalSerialNumber));
        Assert.Same(Assert.Single(directories.OfType<Avi.AviDirectory>()), pentax.Parent);
    }

    private static byte[] BuildAvi(string chunk, byte[] note)
    {
        var padded = note.Length % 2 == 0 ? note : [.. note, (byte)0];
        var stream = new MemoryStream();
        void Bytes(byte[] values) => stream.Write(values, 0, values.Length);
        void U32(int value) => Bytes(BitConverter.GetBytes(value));

        // RIFF "AVI " { LIST "hydt" { chunk } }
        var listSize = 4 + 8 + padded.Length;
        Bytes(Encoding.ASCII.GetBytes("RIFF"));
        U32(4 + 8 + listSize);
        Bytes(Encoding.ASCII.GetBytes("AVI "));
        Bytes(Encoding.ASCII.GetBytes("LIST"));
        U32(listSize);
        Bytes(Encoding.ASCII.GetBytes("hydt"));
        Bytes(Encoding.ASCII.GetBytes(chunk));
        U32(note.Length);
        Bytes(padded);
        return stream.ToArray();
    }

    private static byte[] BuildDng(bool bigEndian, string signature)
    {
        var stream = new MemoryStream();
        void Bytes(params byte[] values) => stream.Write(values, 0, values.Length);
        void U16(int value) => Bytes(bigEndian ? [(byte)(value >> 8), (byte)value] : [(byte)value, (byte)(value >> 8)]);
        void U32(int value) { if (bigEndian) { U16(value >> 16); U16(value & 0xffff); } else { U16(value & 0xffff); U16(value >> 16); } }
        void Entry(int tag, int type, int count, int value, bool shortValue = false)
        {
            U16(tag); U16(type); U32(count);
            if (shortValue) { U16(value); U16(0); } else { U32(value); }
        }

        var artistBytes = Encoding.ASCII.GetBytes(Artist + " ");

        // The block starts after the TIFF header and IFD0 (one entry)
        const int noteOffset = 8 + 2 + 12 + 4;
        byte[] header = [.. Encoding.ASCII.GetBytes(signature), 0, (byte)(bigEndian ? 'M' : 'I'), (byte)(bigEndian ? 'M' : 'I')];
        int ifdSize = 2 + 4 * 12 + 4;
        int artistOffset = header.Length + ifdSize; // relative to the block
        int cameraInfoOffset = artistOffset + artistBytes.Length;
        int noteLength = cameraInfoOffset + 20;

        Bytes(bigEndian ? [(byte)'M', (byte)'M'] : [(byte)'I', (byte)'I']);
        U16(42);
        U32(8);
        U16(1);
        Entry(0xC634, 7, noteLength, noteOffset);
        U32(0);

        Bytes(header);
        U16(4);
        Entry(0x0005, 4, 1, ModelId);
        Entry(0x0008, 3, 1, 2, shortValue: true);
        Entry(0x022E, 2, artistBytes.Length, artistOffset);
        Entry(0x0215, 7, 20, cameraInfoOffset);
        U32(0);
        Bytes(artistBytes);
        U32(ModelId);
        U32(20070115);
        U32(8);
        U32(1);
        U32(1234567);

        return stream.ToArray();
    }
}
