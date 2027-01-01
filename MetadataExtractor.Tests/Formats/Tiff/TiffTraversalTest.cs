// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using MetadataExtractor.Formats.Exif;
using MetadataExtractor.Formats.FileType;
using MetadataExtractor.IO;

namespace MetadataExtractor.Formats.Tiff;

/// <summary>Regression coverage ported from metadata-extractor Java PR #750.</summary>
public sealed class TiffTraversalTest
{
    private const int Width = ExifDirectoryBase.TagImageWidth;
    private const int Height = ExifDirectoryBase.TagImageHeight;
    private const int SubIfd = ExifDirectoryBase.TagSubIfdOffset;

    [Theory]
    [CombinatorialData]
    public void ContextCopiesShareIfdVisits(bool shiftBaseOffset)
    {
        TiffReaderContext original = new(new ByteArrayReader(new byte[24]), isMotorolaByteOrder: true, isBigTiff: false);
        int shift = shiftBaseOffset ? 4 : 0;
        TiffReaderContext copy = shiftBaseOffset
            ? original.WithShiftedBaseOffset(shift)
            : original.WithByteOrder(isMotorolaByteOrder: false);

        Assert.True(original.TryVisitIfd(8, "image"));
        Assert.False(copy.TryVisitIfd(8 - shift, "image"));
        Assert.True(copy.TryVisitIfd(8 - shift, "thumbnail"));

        Assert.True(copy.TryVisitIfd(16 - shift, "image"));
        Assert.False(original.TryVisitIfd(16, "image"));
    }

    [Fact]
    public void DefaultContextCannotTrackIfdVisits()
    {
        TiffReaderContext context = default;

        Assert.Throws<InvalidOperationException>(() => context.TryVisitIfd(0, null));
    }

    [Theory]
    [CombinatorialData]
    public void LongFollowerChain(bool bigTiff, bool bigEndian)
    {
        const int count = 65_568;
        var data = new TiffData(bigTiff, bigEndian, count, 2);
        for (int i = 0; i < count; i++)
        {
            int offset = data.FirstIfd + i * data.IfdSize(2);
            data.PutIfd(offset, i == count - 1 ? 0 : offset + data.IfdSize(2),
                (Width, 1, i + 1), (ExifDirectoryBase.TagPageNumber, 1, i));
        }

        using var stream = new MemoryStream(data.Bytes);
        var directories = TiffMetadataReader.ReadMetadata(stream);

        Assert.Equal(count, directories.Count);
        Assert.IsType<ExifIfd0Directory>(directories[0]);
        // Unlike Java's page-number handling, .NET keeps the first follower as a thumbnail.
        Assert.IsType<ExifThumbnailDirectory>(directories[1]);
        Assert.Equal(count - 2, directories.OfType<ExifImageDirectory>().Count());
        Directory? parent = null;
        for (int i = 0; i < count; i++)
        {
            var directory = directories[i];
            Assert.Empty(directory.Errors);
            Assert.Equal(i + 1, directory.GetInt32(Width));
            Assert.Equal(i, directory.GetInt32(ExifDirectoryBase.TagPageNumber));
            Assert.Same(parent, directory.Parent);
            parent = directory;
        }
    }

    [Theory]
    [CombinatorialData]
    public void DeepSubIfdChain(bool jpeg, bool bigEndian)
    {
        const int count = 3_600;
        // Keep the entire Exif APP1 segment below JPEG's 16-bit length limit.
        var data = new TiffData(false, bigEndian, count, 1);
        for (int i = 0; i < count; i++)
        {
            int offset = data.FirstIfd + i * data.IfdSize(1);
            data.PutIfd(offset, 0,
                i == count - 1 ? (Height, 1, 123) : (SubIfd, 1, offset + data.IfdSize(1)));
        }

        using var stream = new MemoryStream(jpeg ? WrapInJpeg(data.Bytes) : data.Bytes);
        var directories = jpeg ? ImageMetadataReader.ReadMetadata(stream) : TiffMetadataReader.ReadMetadata(stream);

        Assert.All(directories, directory => Assert.Empty(directory.Errors));
        if (jpeg)
        {
            var fileType = Assert.Single(directories.OfType<FileTypeDirectory>());
            Assert.Equal("image/jpeg", fileType.GetString(FileTypeDirectory.TagDetectedFileMimeType));
        }
        Assert.Equal(count - 1, directories.OfType<ExifSubIfdDirectory>().Count());
        var ifds = directories.Where(directory => directory is ExifIfd0Directory or ExifSubIfdDirectory).ToArray();
        Assert.Equal(count, ifds.Length);
        Assert.IsType<ExifIfd0Directory>(ifds[0]);
        Directory? parent = null;
        foreach (var directory in ifds)
        {
            Assert.Same(parent, directory.Parent);
            parent = directory;
        }
        Assert.Equal(123, ifds[count - 1].GetInt32(Height));
        Assert.All(ifds.Take(count - 1), directory => Assert.False(directory.ContainsTag(Height)));
    }

    [Theory]
    [CombinatorialData]
    public void SubIfdArrayAndFollowersPreserveDepthFirstOrderAndParents(bool bigTiff, bool bigEndian)
    {
        // Three LONG pointers require an out-of-line array in both TIFF and BigTIFF.
        var data = new TiffData(bigTiff, bigEndian, 1, 3, 12 + 5 * (bigTiff ? 36 : 18));
        int array = data.FirstIfd + data.IfdSize(3);
        int firstChild = array + 12;
        int leafSize = data.IfdSize(1);
        int follower = firstChild + 3 * leafSize;
        data.PutIfd(data.FirstIfd, follower, (Width, 1, 1), (SubIfd, 3, array), (Height, 1, 9));
        for (int i = 0; i < 3; i++)
        {
            data.PutNumber(array + i * 4, firstChild + i * leafSize, 4);
            data.PutIfd(firstChild + i * leafSize, 0, (Width, 1, i + 2));
        }
        data.PutIfd(follower, follower + leafSize, (Width, 1, 5));
        data.PutIfd(follower + leafSize, 0, (Width, 1, 6));
        var directories = new List<Directory>();
        var handler = new TrackingHandler(directories);

        TiffReader.ProcessTiff(new ByteArrayReader(data.Bytes), handler);

        Assert.Equal(6, directories.Count);
        Assert.All(directories, directory => Assert.Empty(directory.Errors));
        Assert.Equal(new[] { "width:1", "width:2", "width:3", "width:4", "height:9", "width:5", "width:6" }, handler.Values);
        Assert.Equal(new[] { directories[1], directories[2], directories[3], directories[5], directories[4], directories[0] }, handler.Endings);
        var root = Assert.IsType<ExifIfd0Directory>(directories[0]);
        Assert.Null(root.Parent);
        Assert.Equal(1, root.GetInt32(Width));
        Assert.Equal(9, root.GetInt32(Height));
        for (int i = 1; i <= 3; i++)
        {
            Assert.IsType<ExifSubIfdDirectory>(directories[i]);
            Assert.Same(root, directories[i].Parent);
            Assert.Equal(i + 1, directories[i].GetInt32(Width));
            Assert.False(directories[i].ContainsTag(Height));
        }
        Assert.IsType<ExifThumbnailDirectory>(directories[4]);
        Assert.Same(root, directories[4].Parent);
        Assert.IsType<ExifImageDirectory>(directories[5]);
        Assert.Same(directories[4], directories[5].Parent);
        Assert.Equal(5, directories[4].GetInt32(Width));
        Assert.Equal(6, directories[5].GetInt32(Width));
        Assert.All(handler.Contexts, context =>
        {
            Assert.Equal(bigEndian, context.ReaderOrder);
            Assert.Equal(bigEndian, context.AdvertisedOrder);
            Assert.Equal(bigTiff, context.BigTiff);
        });
        Assert.Null(handler.Current);
    }

    [Theory]
    [CombinatorialData]
    public void CyclicSubIfdUsesOffsetAndDirectoryKindIdentity(bool bigTiff, bool bigEndian)
    {
        var data = new TiffData(bigTiff, bigEndian, 1, 2);
        data.PutIfd(data.FirstIfd, 0, (SubIfd, 1, data.FirstIfd), (Width, 1, 123));
        var directories = new List<Directory>();
        var handler = new TrackingHandler(directories);

        TiffReader.ProcessTiff(new ByteArrayReader(data.Bytes), handler);

        // The same offset is visited once as IFD0 and once as SubIFD, but not twice as SubIFD.
        Assert.Equal(3, directories.Count);
        Assert.IsType<ExifIfd0Directory>(directories[0]);
        Assert.IsType<ExifSubIfdDirectory>(directories[1]);
        Assert.IsType<ExifSubIfdDirectory>(directories[2]);
        Assert.Null(directories[0].Parent);
        Assert.Same(directories[0], directories[1].Parent);
        Assert.Same(directories[1], directories[2].Parent);
        Assert.Equal(123, directories[0].GetInt32(Width));
        Assert.Equal(123, directories[1].GetInt32(Width));
        Assert.Equal(0, directories[2].TagCount);
        Assert.All(directories, directory => Assert.Empty(directory.Errors));
        Assert.Equal(new[] { "width:123", "width:123" }, handler.Values);
        Assert.Equal(directories.AsEnumerable().Reverse(), handler.Endings);
        Assert.Null(handler.Current);
    }

    [Theory]
    [CombinatorialData]
    public void RepeatedSubIfdPointerIsNotProcessedTwice(bool bigTiff, bool bigEndian)
    {
        var data = new TiffData(bigTiff, bigEndian, 1, 2, 12 + (bigTiff ? 36 : 18));
        int array = data.FirstIfd + data.IfdSize(2);
        int child = array + 12;
        data.PutIfd(data.FirstIfd, 0, (SubIfd, 3, array), (Width, 1, 123));
        for (int i = 0; i < 3; i++)
            data.PutNumber(array + i * 4, child, 4);
        data.PutIfd(child, 0, (Width, 1, 456));
        var directories = new List<Directory>();
        var handler = new TrackingHandler(directories);

        TiffReader.ProcessTiff(new ByteArrayReader(data.Bytes), handler);

        Assert.Equal(4, directories.Count);
        Assert.Equal(new[] { "width:456", "width:123" }, handler.Values);
        Assert.Equal(456, directories[1].GetInt32(Width));
        Assert.Equal(123, directories[0].GetInt32(Width));
        Assert.All(directories.Skip(1), directory =>
        {
            Assert.IsType<ExifSubIfdDirectory>(directory);
            Assert.Same(directories[0], directory.Parent);
        });
        Assert.Equal(0, directories[2].TagCount);
        Assert.Equal(0, directories[3].TagCount);
        Assert.All(directories, directory => Assert.Empty(directory.Errors));
        Assert.Equal(new[] { directories[1], directories[2], directories[3], directories[0] }, handler.Endings);
        Assert.Null(handler.Current);
    }

    [Theory]
    [CombinatorialData]
    public void InvalidSubIfdRestoresParent(
        bool bigTiff, bool bigEndian,
        [CombinatorialValues("negative", "end", "beyond")] string invalidPosition)
    {
        var data = new TiffData(bigTiff, bigEndian, 1, 2);
        int invalidOffset = invalidPosition switch
        {
            "negative" => -1,
            "end" => data.Bytes.Length,
            _ => 1000
        };
        data.PutIfd(data.FirstIfd, 0, (SubIfd, 1, invalidOffset), (Width, 1, 123));
        var directories = new List<Directory>();
        var handler = new TrackingHandler(directories);

        TiffReader.ProcessTiff(new ByteArrayReader(data.Bytes), handler);

        Assert.Equal(2, directories.Count);
        var root = Assert.IsType<ExifIfd0Directory>(directories[0]);
        var child = Assert.IsType<ExifSubIfdDirectory>(directories[1]);
        Assert.Null(root.Parent);
        Assert.Same(root, child.Parent);
        Assert.Empty(root.Errors);
        Assert.Equal("Ignored IFD marked to start outside data segment", Assert.Single(child.Errors));
        Assert.Equal(123, root.GetInt32(Width));
        Assert.False(child.ContainsTag(Width));
        Assert.Equal(new[] { "width:123" }, handler.Values);
        Assert.Equal(new Directory[] { child, root }, handler.Endings);
        Assert.Null(handler.Current);
    }

    [Theory]
    [CombinatorialData]
    public void ByteOrderIsLocalToSubIfdAndParentResumes(bool bigEndian)
    {
        // Classic TIFF's byte-order heuristic detects a swapped count of one.
        // Do not use 256 tags: that valid count is intentionally ambiguous to the heuristic.
        var data = new TiffData(false, bigEndian, 1, 3, 8 + 2 * 18);
        int array = data.FirstIfd + data.IfdSize(3);
        int child = array + 8;
        data.PutIfd(data.FirstIfd, 0, (Width, 1, 1), (SubIfd, 2, array), (Height, 1, 123));
        data.PutNumber(array, child, 4);
        data.PutNumber(array + 4, child + 18, 4);
        data.PutIfdWithOrder(child, 0, !bigEndian, (Width, 1, 456));
        data.PutIfd(child + 18, 0, (Width, 1, 789));
        var directories = new List<Directory>();
        var handler = new TrackingHandler(directories);
        var reader = new ByteArrayReader(data.Bytes, isMotorolaByteOrder: bigEndian);

        TiffReader.ProcessTiff(reader, handler);

        Assert.Equal(3, directories.Count);
        Assert.All(directories, directory => Assert.Empty(directory.Errors));
        Assert.Equal(new[] { "width:1", "width:456", "width:789", "height:123" }, handler.Values);
        Assert.Equal(456, directories[1].GetInt32(Width));
        Assert.Equal(789, directories[2].GetInt32(Width));
        Assert.Equal(1, directories[0].GetInt32(Width));
        Assert.Equal(123, directories[0].GetInt32(Height));
        Assert.All(directories.Skip(1), directory => Assert.Same(directories[0], directory.Parent));
        Assert.Equal(new[] { directories[1], directories[2], directories[0] }, handler.Endings);
        Assert.Equal(new[] { !bigEndian, bigEndian, bigEndian }, handler.Contexts.Select(context => context.ReaderOrder));
        Assert.All(handler.Contexts, context =>
        {
            Assert.Equal(bigEndian, context.AdvertisedOrder);
            Assert.False(context.BigTiff);
        });
        Assert.Equal(bigEndian, reader.IsMotorolaByteOrder);
        Assert.Null(handler.Current);
    }

    [Theory]
    [CombinatorialData]
    public void IOExceptionUnwindsIfdsWithTheirOwnByteOrder(bool bigEndian)
    {
        var data = new TiffData(false, bigEndian, 1, 2, 18);
        data.PutIfd(data.FirstIfd, 0, (SubIfd, 1, 38), (Width, 1, 123));
        data.PutIfdWithOrder(38, 0, !bigEndian, (Width, 1, 456));
        var directories = new List<Directory>();
        var handler = new TrackingHandler(directories);
        var reader = new FailingReader(data.Bytes, bigEndian);

        var exception = Assert.Throws<IOException>(() => TiffReader.ProcessTiff(reader, handler));

        Assert.Equal("Read failed", exception.Message);
        Assert.Equal(2, directories.Count);
        Assert.IsType<ExifIfd0Directory>(directories[0]);
        Assert.IsType<ExifSubIfdDirectory>(directories[1]);
        Assert.Same(directories[0], directories[1].Parent);
        Assert.Null(directories[0].Parent);
        Assert.All(directories, directory =>
        {
            Assert.Empty(directory.Errors);
            Assert.Equal(0, directory.TagCount);
        });
        Assert.Empty(handler.Values);
        Assert.Equal(new[] { directories[1], directories[0] }, handler.Endings);
        Assert.Equal(new[] { !bigEndian, bigEndian }, handler.Contexts.Select(context => context.ReaderOrder));
        Assert.All(handler.Contexts, context =>
        {
            Assert.Equal(bigEndian, context.AdvertisedOrder);
            Assert.False(context.BigTiff);
        });
        Assert.Equal(bigEndian, reader.IsMotorolaByteOrder);
        Assert.Null(handler.Current);
    }

    [Fact]
    public void ThrowingEndingCallbacksUnwindAllIfdsAndOutermostExceptionWins()
    {
        var data = new TiffData(false, false, 3, 2);
        int middle = data.FirstIfd + data.IfdSize(2);
        int child = middle + data.IfdSize(2);
        data.PutIfd(data.FirstIfd, 0, (Width, 1, 1), (SubIfd, 1, middle));
        data.PutIfd(middle, 0, (Width, 1, 2), (SubIfd, 1, child));
        data.PutIfd(child, 0, (Width, 1, 3));
        var directories = new List<Directory>();
        var endingExceptions = new[]
        {
            new InvalidOperationException("Root ending failed"),
            new InvalidOperationException("Middle ending failed"),
            new InvalidOperationException("Child ending failed")
        };
        var handler = new TrackingHandler(directories,
            directory => throw endingExceptions[directory.GetInt32(Width) - 1]);

        var exception = Assert.Throws<InvalidOperationException>(() =>
            TiffReader.ProcessTiff(new ByteArrayReader(data.Bytes), handler));

        Assert.Same(endingExceptions[0], exception);
        Assert.Equal(3, directories.Count);
        Assert.Equal(new[] { "width:1", "width:2", "width:3" }, handler.Values);
        Assert.Equal(new[] { directories[2], directories[1], directories[0] }, handler.Endings);
        Assert.Null(directories[0].Parent);
        Assert.Same(directories[0], directories[1].Parent);
        Assert.Same(directories[1], directories[2].Parent);
        Assert.All(directories, directory => Assert.Empty(directory.Errors));
        Assert.Null(handler.Current);
    }

    private static byte[] WrapInJpeg(byte[] tiff)
    {
        int segmentLength = checked((ushort)(tiff.Length + 8));
        var jpeg = new byte[tiff.Length + 14];
        jpeg[0] = 0xFF;
        jpeg[1] = 0xD8;
        jpeg[2] = 0xFF;
        jpeg[3] = 0xE1;
        jpeg[4] = (byte)(segmentLength >> 8);
        jpeg[5] = (byte)segmentLength;
        jpeg[6] = (byte)'E';
        jpeg[7] = (byte)'x';
        jpeg[8] = (byte)'i';
        jpeg[9] = (byte)'f';
        tiff.CopyTo(jpeg, 12);
        jpeg[jpeg.Length - 2] = 0xFF;
        jpeg[jpeg.Length - 1] = 0xD9;
        return jpeg;
    }

    private sealed class TrackingHandler(List<Directory> directories, Action<Directory>? onEnding = null) : ExifTiffHandler(directories, 0)
    {
        public List<string> Values { get; } = [];
        public List<Directory> Endings { get; } = [];
        public List<(bool ReaderOrder, bool AdvertisedOrder, bool BigTiff)> Contexts { get; } = [];
        public Directory? Current => CurrentDirectory;

        public override bool CustomProcessTag(in TiffReaderContext context, int tagId, int valueOffset, int byteCount)
        {
            // SetInt32U is not virtual in .NET. Observe scalar LONG tags here, but let
            // the real Exif handler and TiffReader store and interpret them normally.
            if (tagId is Width or Height)
                Values.Add($"{(tagId == Width ? "width" : "height")}:{context.Reader.GetUInt32(valueOffset)}");
            return base.CustomProcessTag(context, tagId, valueOffset, byteCount);
        }

        public override void EndingIfd(in TiffReaderContext context)
        {
            var current = CurrentDirectory;
            Assert.NotNull(current);
            Endings.Add(current);
            Contexts.Add((context.Reader.IsMotorolaByteOrder, context.IsMotorolaByteOrder, context.IsBigTiff));
            base.EndingIfd(context);
            onEnding?.Invoke(current);
        }
    }

    private sealed class FailingReader : ByteArrayReader
    {
        private readonly byte[] _bytes;

        public FailingReader(byte[] bytes, bool bigEndian)
            : base(bytes, isMotorolaByteOrder: bigEndian)
        {
            _bytes = bytes;
        }

        // Preserve fault injection when TIFF obtains a reader with the child's byte order.
        public override IndexedReader WithByteOrder(bool isMotorolaByteOrder) =>
            isMotorolaByteOrder == IsMotorolaByteOrder ? this : new FailingReader(_bytes, isMotorolaByteOrder);

        public override void GetBytes(int index, Span<byte> destination)
        {
            // TiffReader may fetch the entire child tag table in one read.
            if (index <= 48 && (long)index + destination.Length > 48)
                throw new IOException("Read failed");
            base.GetBytes(index, destination);
        }
    }

    /// <summary>Builds only the TIFF structures needed here, without depending on production serialization.</summary>
    private sealed class TiffData
    {
        private readonly bool _bigTiff;
        private readonly bool _bigEndian;
        public byte[] Bytes { get; }
        public int FirstIfd => _bigTiff ? 16 : 8;
        public int IfdSize(int tagCount) => _bigTiff ? 16 + 20 * tagCount : 6 + 12 * tagCount;

        public TiffData(bool bigTiff, bool bigEndian, int ifdCount, int tagCount, int extraBytes = 0)
        {
            _bigTiff = bigTiff;
            _bigEndian = bigEndian;
            Bytes = new byte[FirstIfd + ifdCount * IfdSize(tagCount) + extraBytes];
            Bytes[0] = Bytes[1] = (byte)(bigEndian ? 'M' : 'I');
            PutNumber(2, bigTiff ? 43 : 42, 2);
            if (bigTiff)
            {
                PutNumber(4, 8, 2);
                PutNumber(8, FirstIfd, 8);
            }
            else
            {
                PutNumber(4, FirstIfd, 4);
            }
        }

        public void PutIfd(int offset, int follower, params (int Tag, int Count, int Value)[] fields) =>
            PutIfdWithOrder(offset, follower, _bigEndian, fields);

        public void PutIfdWithOrder(int offset, int follower, bool bigEndian, params (int Tag, int Count, int Value)[] fields)
        {
            PutNumber(offset, fields.Length, _bigTiff ? 8 : 2, bigEndian);
            int entry = offset + (_bigTiff ? 8 : 2);
            foreach (var field in fields)
            {
                PutNumber(entry, field.Tag, 2, bigEndian);
                PutNumber(entry + 2, 4, 2, bigEndian); // TIFF LONG
                PutNumber(entry + 4, field.Count, _bigTiff ? 8 : 4, bigEndian);
                // A scalar LONG uses only the first four bytes of BigTIFF's inline slot.
                PutNumber(entry + (_bigTiff ? 12 : 8), field.Value,
                    _bigTiff && field.Count > 2 ? 8 : 4, bigEndian);
                entry += _bigTiff ? 20 : 12;
            }
            PutNumber(entry, follower, _bigTiff ? 8 : 4, bigEndian);
        }

        public void PutNumber(int offset, int value, int size) => PutNumber(offset, value, size, _bigEndian);

        private void PutNumber(int offset, int value, int size, bool bigEndian)
        {
            ulong unsigned = unchecked((uint)value);
            for (int i = 0; i < size; i++)
                Bytes[offset + (bigEndian ? size - i - 1 : i)] = (byte)(unsigned >> (8 * i));
        }
    }
}
