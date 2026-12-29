// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using MetadataExtractor.Formats.Exif;
using MetadataExtractor.Formats.Exif.Makernotes;
using MetadataExtractor.Formats.Tiff;

namespace MetadataExtractor.Formats.QuickTime;

public sealed class QuickTimeDirectoryHierarchyTest
{
    [Theory]
    [CombinatorialData]
    public void CanonHierarchyIsIndependentOfAtomOrder(
        [CombinatorialRange(0, 24)] int permutation, bool extended)
    {
        var atoms = new List<byte[]>
        {
            Box("CMT1", Tiff(ExifDirectoryBase.TagImageWidth, 640)),
            Box("CMT2", Tiff(ExifDirectoryBase.TagIsoEquivalent, 100)),
            Box("CMT3", Tiff(CanonMakernoteDirectory.TagCanonSerialNumber, 1234)),
            Box("CMT4", Tiff(GpsDirectory.TagAltitudeRef, 0))
        };
        var ordered = new List<byte[]>();
        for (var remaining = atoms.Count; remaining > 0; remaining--)
        {
            var index = permutation % remaining;
            permutation /= remaining;
            ordered.Add(atoms[index]);
            atoms.RemoveAt(index);
        }
        using var stream = new MemoryStream(Box("moov", CanonContainer(ordered.ToArray(), extended)));

        var directories = QuickTimeMetadataReader.ReadMetadata(stream);

        var ifd0 = Assert.Single(directories.OfType<ExifIfd0Directory>());
        var exif = Assert.Single(directories.OfType<ExifSubIfdDirectory>());
        var makernote = Assert.Single(directories.OfType<CanonMakernoteDirectory>());
        var gps = Assert.Single(directories.OfType<GpsDirectory>());
        Assert.Null(ifd0.Parent);
        Assert.Same(ifd0, exif.Parent);
        Assert.Same(exif, makernote.Parent);
        Assert.Same(ifd0, gps.Parent);
        Assert.Equal(640, ifd0.GetInt32(ExifDirectoryBase.TagImageWidth));
        Assert.Equal(100, exif.GetInt32(ExifDirectoryBase.TagIsoEquivalent));
        Assert.Equal(1234, makernote.GetInt32(CanonMakernoteDirectory.TagCanonSerialNumber));
        Assert.Equal(0, gps.GetInt32(GpsDirectory.TagAltitudeRef));
        Assert.All(directories, directory => Assert.False(directory.HasError));
        Assert.Equal(stream.Length, stream.Position);
    }

    [Theory]
    [CombinatorialData]
    public void CanonParentsAreNotBorrowedFromOtherContainers(bool hasIfd0, bool hasExif)
    {
        var first = CanonContainer(
        [
            Box("CMT1", Tiff(ExifDirectoryBase.TagImageWidth, 320)),
            Box("CMT2", Tiff(ExifDirectoryBase.TagIsoEquivalent, 50))
        ]);
        var secondAtoms = new List<byte[]>();
        if (hasIfd0)
            secondAtoms.Add(Box("CMT1", Tiff(ExifDirectoryBase.TagImageWidth, 640)));
        if (hasExif)
            secondAtoms.Add(Box("CMT2", Tiff(ExifDirectoryBase.TagIsoEquivalent, 100)));
        secondAtoms.Add(Box("CMT3", Tiff(CanonMakernoteDirectory.TagCanonSerialNumber, 1234)));
        secondAtoms.Add(Box("CMT4", Tiff(GpsDirectory.TagAltitudeRef, 0)));
        using var stream = new MemoryStream(Box("moov", Join(first, CanonContainer(secondAtoms.ToArray()))));

        var directories = QuickTimeMetadataReader.ReadMetadata(stream);

        var ifd0s = directories.OfType<ExifIfd0Directory>().ToArray();
        var exifs = directories.OfType<ExifSubIfdDirectory>().ToArray();
        Assert.Equal(hasIfd0 ? 2 : 1, ifd0s.Length);
        Assert.Equal(hasExif ? 2 : 1, exifs.Length);
        Assert.Same(ifd0s[0], exifs[0].Parent);
        if (hasExif)
            Assert.Same(hasIfd0 ? ifd0s[1] : null, exifs[1].Parent);
        Assert.Same(hasExif ? exifs[1] : null, Assert.Single(directories.OfType<CanonMakernoteDirectory>()).Parent);
        Assert.Same(hasIfd0 ? ifd0s[1] : null, Assert.Single(directories.OfType<GpsDirectory>()).Parent);
        Assert.All(directories, directory => Assert.False(directory.HasError));
    }

    [Theory]
    [CombinatorialData]
    public void DuplicateCanonParentsAreNotGuessed(bool duplicateIfd0)
    {
        var atoms = new List<byte[]>
        {
            Box("CMT1", Tiff(ExifDirectoryBase.TagImageWidth, 640)),
            Box("CMT2", Tiff(ExifDirectoryBase.TagIsoEquivalent, 100)),
            Box("CMT3", Tiff(CanonMakernoteDirectory.TagCanonSerialNumber, 1234)),
            Box("CMT4", Tiff(GpsDirectory.TagAltitudeRef, 0)),
            duplicateIfd0
                ? Box("CMT1", Tiff(ExifDirectoryBase.TagImageWidth, 320))
                : Box("CMT2", Tiff(ExifDirectoryBase.TagIsoEquivalent, 50))
        };
        using var stream = new MemoryStream(Box("moov", CanonContainer(atoms.ToArray())));

        var directories = QuickTimeMetadataReader.ReadMetadata(stream);

        var ifd0s = directories.OfType<ExifIfd0Directory>().ToArray();
        var exifs = directories.OfType<ExifSubIfdDirectory>().ToArray();
        Assert.Equal(duplicateIfd0 ? 2 : 1, ifd0s.Length);
        Assert.Equal(duplicateIfd0 ? 1 : 2, exifs.Length);
        Assert.All(exifs, exif => Assert.Same(duplicateIfd0 ? null : ifd0s[0], exif.Parent));
        Assert.Same(duplicateIfd0 ? exifs[0] : null, Assert.Single(directories.OfType<CanonMakernoteDirectory>()).Parent);
        Assert.Same(duplicateIfd0 ? null : ifd0s[0], Assert.Single(directories.OfType<GpsDirectory>()).Parent);
        Assert.All(directories, directory => Assert.False(directory.HasError));
    }

    [Theory]
    [CombinatorialData]
    public void ExistingQuickTimeTiffHandlerConstructorKeepsRootAndNestedHierarchy(bool bigTiff)
    {
        var directories = new List<Directory>();
        var handler = new QuickTimeTiffHandler<ExifIfd0Directory>(directories);

        Assert.Equal(bigTiff ? TiffStandard.BigTiff : TiffStandard.Tiff,
            handler.ProcessTiffMarker(bigTiff ? (ushort)43 : (ushort)42));
        Assert.True(handler.TryEnterSubIfd(ExifIfd0Directory.TagExifSubIfdOffset));

        var ifd0 = Assert.Single(directories.OfType<ExifIfd0Directory>());
        Assert.Null(ifd0.Parent);
        Assert.Same(ifd0, Assert.Single(directories.OfType<ExifSubIfdDirectory>()).Parent);
    }

    [Fact]
    public void CanonMakernoteUsesExplicitCmt2RootRatherThanNestedExifDirectory()
    {
        using var tiffStream = new MemoryStream();
        using var writer = new BinaryWriter(tiffStream);
        writer.Write((byte)'I');
        writer.Write((byte)'I');
        writer.Write((ushort)42);
        writer.Write(8U);
        writer.Write((ushort)1);
        writer.Write((ushort)ExifIfd0Directory.TagExifSubIfdOffset);
        writer.Write((ushort)4);
        writer.Write(1U);
        writer.Write(26U);
        writer.Write(0U);
        writer.Write((ushort)1);
        writer.Write((ushort)ExifDirectoryBase.TagIsoEquivalent);
        writer.Write((ushort)4);
        writer.Write(1U);
        writer.Write(50U);
        writer.Write(0U);
        using var stream = new MemoryStream(Box("moov", CanonContainer(
        [
            Box("CMT1", tiffStream.ToArray()),
            Box("CMT3", Tiff(CanonMakernoteDirectory.TagCanonSerialNumber, 1234)),
            Box("CMT2", Tiff(ExifDirectoryBase.TagIsoEquivalent, 100))
        ])));

        var directories = QuickTimeMetadataReader.ReadMetadata(stream);

        var ifd0 = Assert.Single(directories.OfType<ExifIfd0Directory>());
        var exifs = directories.OfType<ExifSubIfdDirectory>().ToArray();
        Assert.Equal(2, exifs.Length);
        Assert.Equal(50, exifs[0].GetInt32(ExifDirectoryBase.TagIsoEquivalent));
        Assert.Equal(100, exifs[1].GetInt32(ExifDirectoryBase.TagIsoEquivalent));
        Assert.All(exifs, exif => Assert.Same(ifd0, exif.Parent));
        Assert.Same(exifs[1], Assert.Single(directories.OfType<CanonMakernoteDirectory>()).Parent);
        Assert.All(directories, directory => Assert.False(directory.HasError));
    }

    [Theory]
    [InlineData("CMT2", typeof(ExifSubIfdDirectory))]
    [InlineData("CMT3", typeof(CanonMakernoteDirectory))]
    [InlineData("CMT4", typeof(GpsDirectory))]
    public void TruncatedCanonPayloadRetainsItsParent(string atomType, Type directoryType)
    {
        var atoms = new List<byte[]>
        {
            Box("CMT1", Tiff(ExifDirectoryBase.TagImageWidth, 640))
        };
        if (atomType != "CMT2")
            atoms.Add(Box("CMT2", Tiff(ExifDirectoryBase.TagIsoEquivalent, 100)));
        atoms.Add(Box(atomType, [(byte)'I', (byte)'I', 42, 0]));
        using var stream = new MemoryStream(Box("moov", CanonContainer(atoms.ToArray())));

        var directories = QuickTimeMetadataReader.ReadMetadata(stream);

        var truncated = Assert.Single(directories, directory => directory.GetType() == directoryType);
        Directory parent = atomType == "CMT3"
            ? Assert.Single(directories.OfType<ExifSubIfdDirectory>())
            : Assert.Single(directories.OfType<ExifIfd0Directory>());
        Assert.Same(parent, truncated.Parent);
        Assert.Empty(truncated.Tags);
    }

    [Theory]
    [CombinatorialData]
    public void TruncatedDuplicateCanonParentRemainsAmbiguous(bool duplicateIfd0)
    {
        using var stream = new MemoryStream(Box("moov", CanonContainer(
        [
            Box("CMT1", Tiff(ExifDirectoryBase.TagImageWidth, 640)),
            Box("CMT2", Tiff(ExifDirectoryBase.TagIsoEquivalent, 100)),
            Box("CMT3", Tiff(CanonMakernoteDirectory.TagCanonSerialNumber, 1234)),
            Box("CMT4", Tiff(GpsDirectory.TagAltitudeRef, 0)),
            Box(duplicateIfd0 ? "CMT1" : "CMT2", [(byte)'I', (byte)'I', 42, 0])
        ])));

        var directories = QuickTimeMetadataReader.ReadMetadata(stream);

        var ifd0s = directories.OfType<ExifIfd0Directory>().ToArray();
        var exifs = directories.OfType<ExifSubIfdDirectory>().ToArray();
        Assert.Equal(duplicateIfd0 ? 2 : 1, ifd0s.Length);
        Assert.Equal(duplicateIfd0 ? 1 : 2, exifs.Length);
        Assert.All(exifs, exif => Assert.Same(duplicateIfd0 ? null : ifd0s[0], exif.Parent));
        Assert.Same(duplicateIfd0 ? exifs[0] : null, Assert.Single(directories.OfType<CanonMakernoteDirectory>()).Parent);
        Assert.Same(duplicateIfd0 ? null : ifd0s[0], Assert.Single(directories.OfType<GpsDirectory>()).Parent);
    }

    private static byte[] CanonContainer(byte[][] atoms, bool extended = false)
    {
        byte[] uuid = [0x85, 0xc0, 0xb6, 0x87, 0x82, 0x0f, 0x11, 0xe0, 0x81, 0x11, 0xf4, 0xce, 0x46, 0x2b, 0x6a, 0x48];
        return Box("uuid", Join(uuid, Join(atoms)), extended);
    }

    private static byte[] Tiff(int tag, int value)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write((byte)'I');
        writer.Write((byte)'I');
        writer.Write((ushort)42);
        writer.Write(8U);
        writer.Write((ushort)1);
        writer.Write((ushort)tag);
        writer.Write((ushort)4);
        writer.Write(1U);
        writer.Write(value);
        writer.Write(0U);
        return stream.ToArray();
    }

    private static byte[] Box(string type, byte[] payload, bool extended = false)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        WriteUInt32(extended ? 1U : (uint)(8 + payload.Length));
        writer.Write(Encoding.ASCII.GetBytes(type));
        if (extended)
        {
            WriteUInt32(0);
            WriteUInt32((uint)(16 + payload.Length));
        }
        writer.Write(payload);
        return stream.ToArray();

        void WriteUInt32(uint value)
        {
            writer.Write((byte)(value >> 24));
            writer.Write((byte)(value >> 16));
            writer.Write((byte)(value >> 8));
            writer.Write((byte)value);
        }
    }

    private static byte[] Join(params byte[][] parts) => parts.SelectMany(part => part).ToArray();
}
