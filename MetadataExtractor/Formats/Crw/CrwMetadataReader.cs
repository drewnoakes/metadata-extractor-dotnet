// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using System.Buffers.Binary;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using MetadataExtractor.Util;

namespace MetadataExtractor.Formats.Crw;

/// <summary>Reads Canon CRW raw files (CIFF, "HEAPCCDR").</summary>
/// <remarks>
/// The file is a tree of heaps, each ending with a table of records. This reads make, model, serial number, user comment,
/// original date, image size and the position of the embedded thumbnail and full size JPEG.
/// </remarks>
public static class CrwMetadataReader
{
    private const ushort TagMakeModel = 0x080A;
    private const ushort TagTimeStamp = 0x180E;
    private const ushort TagImageInfo = 0x1810;
    private const ushort TagSerialNumber = 0x180B;
    private const ushort TagImageDescription = 0x2804; // the heap with the file description
    private const ushort TagDescriptionOrComment = 0x0805; // the file description in the image description heap, otherwise the user comment
    private const ushort KeyUserComment = 0x4805; // not a CIFF tag (they have 14 bits), used for the user comment
    private const ushort TagJpgFromRaw = 0x2007;
    private const ushort TagThumbnail = 0x2008;
    private const int MaxDepth = 5;
    private const int MaxRecords = 500;
    private const int MaxTotalRecords = 5000; // over all heaps of the file

    private readonly record struct Record(long Position, long Size);

    // Child heaps may be referenced repeatedly, so the traversal is bounded by the heaps already visited and a budget of records for the whole file.
    private sealed class HeapWalk
    {
        public Dictionary<ushort, Record> Records { get; } = [];
        public HashSet<(long Start, long Length)> Visited { get; } = [];
        public int RecordsLeft { get; set; } = MaxTotalRecords;
    }

    /// <exception cref="IOException"/>
    public static IReadOnlyList<Directory> ReadMetadata(Stream stream)
    {
        var directory = new CrwDirectory();

        try
        {
            var records = ReadRecords(stream);

            if (ReadRecord(stream, records, TagMakeModel, 1024) is { } makeModel)
            {
                var parts = Encoding.ASCII.GetString(makeModel).Split('\0');
                SetText(directory, CrwDirectory.TagMake, parts[0]);
                if (parts.Length > 1)
                    SetText(directory, CrwDirectory.TagModel, parts[1]);

                if (ReadRecord(stream, records, TagSerialNumber, 8) is { Length: >= 4 } serial
                    && FormatSerialNumber(parts, BinaryPrimitives.ReadUInt32LittleEndian(serial)) is { } serialNumber)
                {
                    directory.Set(CrwDirectory.TagSerialNumber, serialNumber);
                }
            }

            if (ReadRecord(stream, records, KeyUserComment, 256) is { } comment)
                SetText(directory, CrwDirectory.TagUserComment, Encoding.ASCII.GetString(comment).Split('\0')[0]);

            if (ReadRecord(stream, records, TagTimeStamp, 12) is { Length: >= 4 } timeStamp)
            {
                var seconds = BinaryPrimitives.ReadUInt32LittleEndian(timeStamp);
                if (seconds > 0)
                    directory.Set(CrwDirectory.TagDateTimeOriginal, new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(seconds));
            }

            if (ReadRecord(stream, records, TagImageInfo, 28) is { Length: >= 8 } info)
            {
                directory.Set(CrwDirectory.TagImageWidth, (int)BinaryPrimitives.ReadUInt32LittleEndian(info));
                directory.Set(CrwDirectory.TagImageHeight, (int)BinaryPrimitives.ReadUInt32LittleEndian(info.AsSpan(4)));
            }

            if (records.TryGetValue(TagThumbnail, out var thumbnail) && thumbnail.Size > 0)
            {
                directory.Set(CrwDirectory.TagThumbnailOffset, thumbnail.Position);
                directory.Set(CrwDirectory.TagThumbnailLength, thumbnail.Size);
            }

            if (records.TryGetValue(TagJpgFromRaw, out var jpg) && jpg.Size > 0)
            {
                directory.Set(CrwDirectory.TagJpgFromRawOffset, jpg.Position);
                directory.Set(CrwDirectory.TagJpgFromRawLength, jpg.Size);
            }
        }
        catch (Exception ex) when (StreamHelper.IsCorruption(ex))
        {
            directory.AddError("Unable to read the CIFF records: " + ex.Message);
        }

        return [directory];
    }

    private static void SetText(Directory directory, int tag, string? text)
    {
        if (!string.IsNullOrEmpty(text))
            directory.Set(tag, text!);
    }

    // Only EOS models have a serial number in this record (for PowerShot it is something else).
    // The D30 writes it as hexadecimal high word and decimal low word, the other models as 10 digits.
    private static string? FormatSerialNumber(string[] makeAndModel, uint value)
    {
        var model = makeAndModel.Length > 1 ? makeAndModel[1] : "";
        if (!model.Contains("EOS"))
            return null;

        return Regex.IsMatch(model, @"EOS D30\b")
            ? string.Format(CultureInfo.InvariantCulture, "{0:x}-{1:D5}", value >> 16, value & 0xFFFF)
            : value.ToString("D10", CultureInfo.InvariantCulture);
    }

    private static byte[]? ReadRecord(Stream stream, Dictionary<ushort, Record> records, ushort tag, int maxSize)
    {
        if (!records.TryGetValue(tag, out var record) || record.Size > maxSize)
            return null;
        return stream.ReadBytesAt(record.Position, record.Size);
    }

    // Finds the records of all heaps. The first record found for a tag is used.
    private static Dictionary<ushort, Record> ReadRecords(Stream stream)
    {
        var walk = new HeapWalk();
        var header = new byte[14];
        stream.Position = 0;
        stream.ReadFully(header, 0, header.Length);
        if (header[0] != 'I' || header[1] != 'I' || Encoding.ASCII.GetString(header, 6, 8) != "HEAPCCDR")
            throw new InvalidDataException("Not a CRW file.");

        long heapStart = BinaryPrimitives.ReadUInt32LittleEndian(header.AsSpan(2));
        ReadHeap(stream, heapStart, stream.Length - heapStart, walk, 0, 0);
        return walk.Records;
    }

    private static void ReadHeap(Stream stream, long start, long length, HeapWalk walk, int depth, ushort parentTag)
    {
        if (depth > MaxDepth || length < 6 || start < 0 || start + length > stream.Length || !walk.Visited.Add((start, length)))
            return;

        var buffer = new byte[10];
        stream.Position = start + length - 4;
        stream.ReadFully(buffer, 0, 4);
        var tablePosition = start + BinaryPrimitives.ReadUInt32LittleEndian(buffer);
        if (tablePosition < start || tablePosition + 2 > start + length - 4)
            return;

        stream.Position = tablePosition;
        stream.ReadFully(buffer, 0, 2);
        var count = Math.Min((int)BinaryPrimitives.ReadUInt16LittleEndian(buffer), MaxRecords);
        for (var i = 0; i < count && walk.RecordsLeft > 0; i++)
        {
            walk.RecordsLeft--;
            stream.Position = tablePosition + 2 + i * 10L;
            if (stream.Position + 10 > start + length)
                return;

            stream.ReadFully(buffer, 0, 10);
            var rawTag = BinaryPrimitives.ReadUInt16LittleEndian(buffer);
            var tag = (ushort)(rawTag & 0x3FFF);
            if ((rawTag & 0xC000) != 0)
            {
                // The data is stored inside the table entry, after the tag.
                TryAdd(walk.Records, tag, new Record(tablePosition + 2 + i * 10L + 2, 8));
                continue;
            }

            long size = BinaryPrimitives.ReadUInt32LittleEndian(buffer.AsSpan(2));
            long position = start + BinaryPrimitives.ReadUInt32LittleEndian(buffer.AsSpan(6));
            if (position + size > start + length - 4 || position < start)
                continue;

            if ((tag & 0x3800) is 0x2800 or 0x3000)
            {
                ReadHeap(stream, position, size, walk, depth + 1, tag);
            }
            else
            {
                var isUserComment = tag == TagDescriptionOrComment && parentTag != TagImageDescription;
                TryAdd(walk.Records, isUserComment ? KeyUserComment : tag, new Record(position, size));
            }
        }
    }

    private static void TryAdd(Dictionary<ushort, Record> records, ushort tag, Record record)
    {
        if (!records.ContainsKey(tag))
            records[tag] = record;
    }
}
