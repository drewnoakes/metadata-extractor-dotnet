// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using MetadataExtractor.Formats.Eps;
using MetadataExtractor.Formats.Exif;
using MetadataExtractor.Formats.Exif.Makernotes;
using MetadataExtractor.Formats.Flir;
using MetadataExtractor.Formats.Icc;
using MetadataExtractor.Formats.Photoshop;
using MetadataExtractor.Formats.Tiff;
using MetadataExtractor.Formats.Xmp;

namespace MetadataExtractor;

public sealed class DirectoryParentTest
{
    private static readonly byte[] _xmp = Encoding.UTF8.GetBytes(
        "<x:xmpmeta xmlns:x=\"adobe:ns:meta/\"><rdf:RDF xmlns:rdf=\"http://www.w3.org/1999/02/22-rdf-syntax-ns#\"/></x:xmpmeta>");

    [Fact]
    public void PsdHeaderAndResourcesRemainPeersWithoutFlatteningNestedExif()
    {
        var resources = CreateResource(PhotoshopDirectory.TagExifData1, CreateNestedExif(ExifDirectoryBase.TagApplicationNotes, _xmp));
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true))
        {
            writer.Write("8BPS"u8.ToArray());
            WriteBigEndian(writer, 1, 2);
            writer.Write(new byte[6]);
            WriteBigEndian(writer, 3, 2);
            WriteBigEndian(writer, 4, 4);
            WriteBigEndian(writer, 8, 4);
            WriteBigEndian(writer, 8, 2);
            WriteBigEndian(writer, 3, 2);
            WriteBigEndian(writer, 0, 4);
            WriteBigEndian(writer, resources.Length, 4);
            writer.Write(resources);
        }
        stream.Position = 0;

        var directories = new PsdReader().Extract(new SequentialStreamReader(stream));

        var header = Assert.IsType<PsdHeaderDirectory>(directories[0]);
        var photoshop = Assert.IsType<PhotoshopDirectory>(directories[1]);
        var ifd0 = Assert.IsType<ExifIfd0Directory>(directories[2]);
        var subIfd = Assert.IsType<ExifSubIfdDirectory>(directories[3]);
        var xmp = Assert.IsType<XmpDirectory>(directories[4]);
        Assert.Equal(5, directories.Count);
        Assert.Null(header.Parent);
        Assert.Null(photoshop.Parent);
        Assert.Same(photoshop, ifd0.Parent);
        Assert.Same(ifd0, subIfd.Parent);
        Assert.Same(subIfd, xmp.Parent);
        Assert.Equal(8, header.GetInt32(PsdHeaderDirectory.TagImageWidth));
        Assert.All(directories, d => Assert.False(d.HasError));
    }

    [Theory]
    [CombinatorialData]
    public void PhotoshopTiffPayloadsBelongToTheirIfd(
        [CombinatorialValues(0x02bc, 0x8649, 0x8773)] int tag,
        bool nested)
    {
        var payload = tag switch
        {
            0x02bc => _xmp,
            0x8649 => CreateResource(PhotoshopDirectory.TagXmpData, _xmp),
            _ => new byte[4]
        };
        var directories = new List<Directory>();
        var bytes = nested ? CreateNestedExif(tag, payload) : CreateTiff(tag, payload);
        TiffReader.ProcessTiff(new ByteArrayReader(bytes), new PhotoshopTiffHandler(directories));

        var ifd0 = Assert.IsType<ExifIfd0Directory>(directories[0]);
        Assert.Null(ifd0.Parent);
        var owner = nested ? Assert.IsType<ExifSubIfdDirectory>(directories[1]) : (Directory)ifd0;
        if (nested)
            Assert.Same(ifd0, owner.Parent);
        int payloadIndex = nested ? 2 : 1;
        Assert.Same(owner, directories[payloadIndex].Parent);
        if (tag == 0x8649)
        {
            Assert.Equal(payloadIndex + 2, directories.Count);
            Assert.IsType<PhotoshopDirectory>(directories[payloadIndex]);
            Assert.Same(directories[payloadIndex], Assert.IsType<XmpDirectory>(directories[payloadIndex + 1]).Parent);
        }
        else
        {
            Assert.Equal(payloadIndex + 1, directories.Count);
            if (tag == 0x02bc)
                Assert.IsType<XmpDirectory>(directories[payloadIndex]);
            else
                Assert.True(Assert.IsType<IccDirectory>(directories[payloadIndex]).HasError);
        }
    }

    [Theory]
    [InlineData("KDK INFO", typeof(KodakMakernoteDirectory))]
    [InlineData("RECONYXHF4K", typeof(ReconyxHyperFire4KMakernoteDirectory))]
    [InlineData("\x01\xF1", typeof(ReconyxHyperFireMakernoteDirectory))]
    [InlineData("RECONYXUF", typeof(ReconyxUltraFireMakernoteDirectory))]
    [InlineData("RECONYXH2", typeof(ReconyxHyperFire2MakernoteDirectory))]
    public void DirectMakernotesBelongToTheirExifIfd(string header, Type directoryType)
    {
        var payload = new byte[1024];
        Encoding.GetEncoding(28591).GetBytes(header).CopyTo(payload, 0);
        var directories = new ExifReader().Extract(
            new ByteArrayReader(CreateNestedExif(ExifDirectoryBase.TagMakernote, payload)), exifStartOffset: 0);

        var ifd0 = Assert.IsType<ExifIfd0Directory>(directories[0]);
        var subIfd = Assert.IsType<ExifSubIfdDirectory>(directories[1]);
        var makernote = Assert.Single(directories, d => d.GetType() == directoryType);
        Assert.Null(ifd0.Parent);
        Assert.Same(ifd0, subIfd.Parent);
        Assert.Same(subIfd, makernote.Parent);
    }

    [Fact]
    public void PanasonicEmbeddedJpegKeepsItsInternalParents()
    {
        var exif = CreateNestedExif(ExifDirectoryBase.TagApplicationNotes, _xmp);
        using var jpeg = new MemoryStream();
        using (var writer = new BinaryWriter(jpeg, Encoding.UTF8, leaveOpen: true))
        {
            writer.Write(new byte[] { 0xff, 0xd8, 0xff, 0xe1 });
            WriteBigEndian(writer, exif.Length + 8, 2);
            writer.Write(ExifReader.JpegSegmentPreamble.ToArray());
            writer.Write(exif);
            writer.Write(new byte[] { 0xff, 0xd9 });
        }
        var bytes = CreateTiff(PanasonicRawIfd0Directory.TagJpgFromRaw, jpeg.ToArray());
        bytes[2] = 0x55;
        var directories = new ExifReader().Extract(new ByteArrayReader(bytes), exifStartOffset: 0);

        var raw = Assert.IsType<PanasonicRawIfd0Directory>(directories[0]);
        var ifd0 = Assert.Single(directories.OfType<ExifIfd0Directory>());
        var subIfd = Assert.Single(directories.OfType<ExifSubIfdDirectory>());
        var xmp = Assert.Single(directories.OfType<XmpDirectory>());
        Assert.Null(raw.Parent);
        Assert.Same(raw, ifd0.Parent);
        Assert.Same(ifd0, subIfd.Parent);
        Assert.Same(subIfd, xmp.Parent);
    }

    [Fact]
    public void EpsPayloadRootsBelongToEpsWithoutFlatteningPhotoshop()
    {
        var resources = CreateResource(PhotoshopDirectory.TagXmpData, _xmp);
        var text = "%!PS-Adobe-3.0 EPSF-3.0\n%BeginPhotoshop\n% " + ToHex(resources) +
                   "\n%EndPhotoshop\n%%BeginICCProfile\n% 00000000\n%%EndICCProfile\n%begin_xml_packet\n" +
                   Encoding.UTF8.GetString(_xmp) + "<?xpacket end=\"w\"?>\nshowpage\n";
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(text));

        var directories = new EpsReader().Extract(stream);

        var eps = Assert.IsType<EpsDirectory>(directories[0]);
        var photoshop = Assert.IsType<PhotoshopDirectory>(directories[1]);
        Assert.Same(eps, photoshop.Parent);
        Assert.Same(photoshop, Assert.IsType<XmpDirectory>(directories[2]).Parent);
        Assert.Same(eps, Assert.IsType<IccDirectory>(directories[3]).Parent);
        Assert.Same(eps, Assert.IsType<XmpDirectory>(directories[4]).Parent);
        Assert.Equal(5, directories.Count);
        Assert.Null(eps.Parent);
    }

    [Fact]
    public void EpsTiffPreviewKeepsNestedExifParents()
    {
        var tiff = CreateNestedExif(ExifDirectoryBase.TagApplicationNotes, _xmp);
        var postscript = "%!PS\nshowpage\n"u8.ToArray();
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true))
        {
            writer.Write(new byte[] { 0xc5, 0xd0, 0xd3, 0xc6 });
            writer.Write(32 + tiff.Length);
            writer.Write(postscript.Length);
            writer.Write(0);
            writer.Write(0);
            writer.Write(32);
            writer.Write(tiff.Length);
            writer.Write(0);
            writer.Write(tiff);
            writer.Write(postscript);
        }
        stream.Position = 0;

        var directories = new EpsReader().Extract(stream);

        var eps = Assert.IsType<EpsDirectory>(directories[0]);
        var ifd0 = Assert.IsType<ExifIfd0Directory>(directories[1]);
        var subIfd = Assert.IsType<ExifSubIfdDirectory>(directories[2]);
        var xmp = Assert.IsType<XmpDirectory>(directories[3]);
        Assert.Equal(4, directories.Count);
        Assert.Null(eps.Parent);
        Assert.Same(eps, ifd0.Parent);
        Assert.Same(ifd0, subIfd.Parent);
        Assert.Same(subIfd, xmp.Parent);
    }

    [Fact]
    public void FlirHeaderAndIndexedRecordsRemainPeers()
    {
        var first = ReadFlir();
        var second = ReadFlir();
        Assert.IsType<FlirHeaderDirectory>(first[0]);
        Assert.IsType<FlirRawDataDirectory>(first[1]);
        Assert.IsType<FlirCameraInfoDirectory>(first[2]);
        Assert.Equal(3, first.Length);
        Assert.Equal(3, second.Length);
        Assert.All(first, d => Assert.Null(d.Parent));
        Assert.All(second, d => Assert.Null(d.Parent));
        Assert.NotSame(first[0], second[0]);

        static Directory[] ReadFlir()
        {
            using var stream = new MemoryStream(new byte[64 + 64 + 1200]);
            using (var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true))
            {
                writer.Write("FFF\0"u8.ToArray());
                stream.Position = 24;
                writer.Write(64);
                writer.Write(2);
                stream.Position = 64;
                WriteRecord(1, 128, 64);
                stream.Position = 96;
                WriteRecord(0x20, 192, 1130);
                stream.Position = 128;
                writer.Write((ushort)2);
                stream.Position = 192;
                writer.Write((ushort)2);

                void WriteRecord(ushort type, int offset, int length)
                {
                    writer.Write(type);
                    writer.Write((ushort)2);
                    writer.Write(0);
                    writer.Write(0);
                    writer.Write(offset);
                    writer.Write(length);
                }
            }
            return new FlirReader().Extract(new ByteArrayReader(stream.ToArray(), isMotorolaByteOrder: false)).ToArray();
        }
    }

    private static byte[] CreateNestedExif(int tag, byte[] payload)
    {
        var child = CreateTiff(tag, payload);
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write("II"u8.ToArray());
        writer.Write((ushort)42);
        writer.Write(8);
        writer.Write((ushort)1);
        writer.Write((ushort)ExifIfd0Directory.TagExifSubIfdOffset);
        writer.Write((ushort)4);
        writer.Write(1);
        writer.Write(26);
        writer.Write(0);
        writer.Write(child, 8, child.Length - 8);
        var bytes = stream.ToArray();
        if (payload.Length > 4)
        {
            // Moving the child IFD from offset 8 to 26 also moves its out-of-line payload.
            bytes[36] += 18;
        }
        return bytes;
    }

    private static byte[] CreateTiff(int tag, byte[] payload)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write("II"u8.ToArray());
        writer.Write((ushort)42);
        writer.Write(8);
        writer.Write((ushort)1);
        writer.Write((ushort)tag);
        writer.Write((ushort)7);
        writer.Write(payload.Length);
        if (payload.Length <= 4)
        {
            writer.Write(payload);
            writer.Write(new byte[4 - payload.Length]);
            writer.Write(0);
        }
        else
        {
            writer.Write(26);
            writer.Write(0);
            writer.Write(payload);
        }
        return stream.ToArray();
    }

    private static byte[] CreateResource(int tag, byte[] payload)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write("8BIM"u8.ToArray());
        WriteBigEndian(writer, tag, 2);
        writer.Write((ushort)0);
        WriteBigEndian(writer, payload.Length, 4);
        writer.Write(payload);
        if (payload.Length % 2 != 0)
            writer.Write((byte)0);
        return stream.ToArray();
    }

    private static void WriteBigEndian(BinaryWriter writer, int value, int size)
    {
        for (int i = size - 1; i >= 0; i--)
            writer.Write((byte)(value >> (i * 8)));
    }

    private static string ToHex(byte[] bytes) => string.Concat(bytes.Select(b => b.ToString("X2")));
}
