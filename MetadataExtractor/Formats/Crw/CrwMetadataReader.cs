// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using System.Buffers.Binary;
using System.Globalization;
using System.Text.RegularExpressions;
using MetadataExtractor.Formats.Exif.Makernotes;
using MetadataExtractor.IO;

namespace MetadataExtractor.Formats.Crw;

/// <summary>Reads Canon CRW raw files (CIFF, "HEAPCCDR").</summary>
/// <remarks>
/// The file is a tree of heaps, each ending with a table of records. This reads make, model, serial number, user comment,
/// original date, image size, the position of the embedded thumbnail and full size JPEG, and other camera details such as the owner name,
/// firmware version and file number. The Canon makernote arrays of the camera settings, shot info, focal length and AF info are
/// returned as a <see cref="CanonMakernoteDirectory"/>.
/// </remarks>
public static class CrwMetadataReader
{
    // CIFF record IDs (the keys of the record tables in the file). These are not CrwDirectory tags, which are numbered sequentially.
    private const ushort RecordMakeModel = 0x080A;
    private const ushort RecordTimeStamp = 0x180E;
    private const ushort RecordImageInfo = 0x1810;
    private const ushort RecordSerialNumber = 0x180B;
    private const ushort RecordImageDescription = 0x2804; // the heap with the file description
    private const ushort RecordDescriptionOrComment = 0x0805; // the file description in the image description heap, otherwise the user comment
    private const ushort RecordUserComment = 0x4805; // not a CIFF tag (they have 14 bits), used for the user comment
    private const ushort RecordFirmwareVersion = 0x080B;
    private const ushort RecordRomOperationMode = 0x080D;
    private const ushort RecordOwnerName = 0x0810;
    private const ushort RecordImageType = 0x0815;
    private const ushort RecordOriginalFileName = 0x0816;
    private const ushort RecordThumbnailFileName = 0x0817;
    private const ushort RecordBaseIso = 0x101C;
    private const ushort RecordFocalLength = 0x1029; // Canon makernote arrays of 16 bit values, with the same layout as in Exif makernotes
    private const ushort RecordShotInfo = 0x102A;
    private const ushort RecordCameraSettings = 0x102D;
    private const ushort RecordAfInfo = 0x1038;
    private const ushort RecordColorTemperature = 0x10AE;
    private const ushort RecordColorSpace = 0x10B4;
    private const ushort RecordRawJpgInfo = 0x10B5;
    private const ushort RecordFileNumber = 0x1817;
    private const ushort RecordModelId = 0x1834;
    private const ushort RecordJpgFromRaw = 0x2007;
    private const ushort RecordThumbnail = 0x2008;
    private const int MaxDepth = 5;
    private const int MaxRecords = 500;
    private const int MaxTotalRecords = 5000; // over all heaps of the file

    private readonly record struct Record(long Position, long Size, bool Inline = false);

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
        CanonMakernoteDirectory? makernote = null;

        try
        {
            var reader = new IndexedSeekingReader(stream, (int)stream.Position, isMotorolaByteOrder: false);
            var records = ReadRecords(reader);
            var model = "";

            if (ReadRecord(reader, records, RecordMakeModel, 1024) is { } makeModel)
            {
                var parts = Encoding.ASCII.GetString(makeModel).Split('\0');
                SetText(directory, CrwDirectory.TagMake, parts[0]);
                if (parts.Length > 1)
                {
                    model = parts[1];
                    SetText(directory, CrwDirectory.TagModel, model);
                }

                if (ReadRecord(reader, records, RecordSerialNumber, 8) is { Length: >= 4 } serial
                    && FormatSerialNumber(parts, BinaryPrimitives.ReadUInt32LittleEndian(serial)) is { } serialNumber)
                {
                    directory.Set(CrwDirectory.TagSerialNumber, serialNumber);
                }
            }

            if (ReadRecord(reader, records, RecordUserComment, 256) is { } comment)
                SetText(directory, CrwDirectory.TagUserComment, Encoding.ASCII.GetString(comment).Split('\0')[0]);

            // The time is the local time of the camera. Only the time zone information says whether it is known to be UTC, so no kind is claimed.
            if (ReadRecord(reader, records, RecordTimeStamp, 12) is { Length: >= 4 } timeStamp)
            {
                var seconds = BinaryPrimitives.ReadUInt32LittleEndian(timeStamp);
                if (seconds > 0)
                    directory.Set(CrwDirectory.TagDateTimeOriginal, new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Unspecified).AddSeconds(seconds));
            }

            if (ReadRecord(reader, records, RecordImageInfo, 28) is { Length: >= 8 } info)
            {
                var width = BinaryPrimitives.ReadUInt32LittleEndian(info);
                var height = BinaryPrimitives.ReadUInt32LittleEndian(info.AsSpan(4));
                if (width <= int.MaxValue && height <= int.MaxValue)
                {
                    directory.Set(CrwDirectory.TagImageWidth, (int)width);
                    directory.Set(CrwDirectory.TagImageHeight, (int)height);
                }
            }

            SetRecordText(reader, records, directory, CrwDirectory.TagOwnerName, RecordOwnerName, 32);
            SetRecordText(reader, records, directory, CrwDirectory.TagFirmwareVersion, RecordFirmwareVersion, 32);
            SetRecordText(reader, records, directory, CrwDirectory.TagRomOperationMode, RecordRomOperationMode, 8);
            SetRecordText(reader, records, directory, CrwDirectory.TagImageType, RecordImageType, 32);
            SetRecordText(reader, records, directory, CrwDirectory.TagOriginalFileName, RecordOriginalFileName, 32);
            SetRecordText(reader, records, directory, CrwDirectory.TagThumbnailFileName, RecordThumbnailFileName, 32);
            SetRecordText(reader, records, directory, CrwDirectory.TagFileDescription, RecordDescriptionOrComment, 32);

            if (ReadRecord(reader, records, RecordFileNumber, 4) is { Length: 4 } fileNumber)
            {
                // The last four digits are the image number, the digits before it the directory number.
                var digits = BinaryPrimitives.ReadUInt32LittleEndian(fileNumber).ToString(CultureInfo.InvariantCulture);
                directory.Set(CrwDirectory.TagFileNumber, digits.Length > 4 ? digits.Insert(digits.Length - 4, "-") : digits);
            }

            if (ReadRecord(reader, records, RecordModelId, 4) is { Length: 4 } modelId)
                directory.Set(CrwDirectory.TagModelId, BinaryPrimitives.ReadUInt32LittleEndian(modelId));

            if (ReadUInt16Array(reader, records, RecordBaseIso, 2) is { Length: 1 } baseIso)
                directory.Set(CrwDirectory.TagBaseIso, baseIso[0]);

            if (ReadUInt16Array(reader, records, RecordColorTemperature, 2) is { Length: 1 } colorTemperature)
                directory.Set(CrwDirectory.TagColorTemperature, colorTemperature[0]);

            if (ReadUInt16Array(reader, records, RecordColorSpace, 2) is { Length: 1 } colorSpace)
                directory.Set(CrwDirectory.TagColorSpace, colorSpace[0]);

            // The first value is the size of the record.
            if (ReadUInt16Array(reader, records, RecordRawJpgInfo, 16) is { Length: >= 5 } rawJpg)
            {
                directory.Set(CrwDirectory.TagRawJpgQuality, rawJpg[1]);
                directory.Set(CrwDirectory.TagRawJpgSize, rawJpg[2]);
                directory.Set(CrwDirectory.TagRawJpgWidth, rawJpg[3]);
                directory.Set(CrwDirectory.TagRawJpgHeight, rawJpg[4]);
            }

            makernote = ReadCanonMakernote(reader, records, out var focalUnits);
            ReadFocalLength(reader, records, directory, model, focalUnits);

            if (records.TryGetValue(RecordThumbnail, out var thumbnail) && thumbnail.Size > 0)
            {
                directory.Set(CrwDirectory.TagThumbnailOffset, thumbnail.Position);
                directory.Set(CrwDirectory.TagThumbnailLength, thumbnail.Size);
            }

            if (records.TryGetValue(RecordJpgFromRaw, out var jpg) && jpg.Size > 0)
            {
                directory.Set(CrwDirectory.TagJpgFromRawOffset, jpg.Position);
                directory.Set(CrwDirectory.TagJpgFromRawLength, jpg.Size);
            }
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or ArgumentOutOfRangeException)
        {
            directory.AddError("Unable to read the CIFF records: " + ex.Message);
        }

        return makernote is null ? [directory] : [directory, makernote];
    }

    private static void SetRecordText(IndexedReader reader, Dictionary<ushort, Record> records, Directory directory, int directoryTag, ushort tag, int maxSize)
    {
        if (ReadRecord(reader, records, tag, maxSize) is { } bytes)
            SetText(directory, directoryTag, Encoding.ASCII.GetString(bytes).Split('\0')[0]);
    }

    private static ushort[]? ReadUInt16Array(IndexedReader reader, Dictionary<ushort, Record> records, ushort tag, int maxSize)
    {
        if (ReadRecord(reader, records, tag, maxSize) is not { } bytes)
            return null;

        var values = new ushort[bytes.Length / 2];
        for (var i = 0; i < values.Length; i++)
            values[i] = BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(i * 2));
        return values;
    }

    // The record has four words: the focal type, the focal length in focal units, and the size of the focal plane in 1/1000 inch.
    private static void ReadFocalLength(IndexedReader reader, Dictionary<ushort, Record> records, CrwDirectory directory, string model, int focalUnits)
    {
        if (ReadUInt16Array(reader, records, RecordFocalLength, 16) is not { Length: >= 2 } words)
            return;

        if (words[0] != 0)
            directory.Set(CrwDirectory.TagFocalType, (int)words[0]);

        if (words[1] != 0)
            directory.Set(CrwDirectory.TagFocalLength, words[1] / (double)(focalUnits == 0 ? 1 : focalUnits));

        // The focal plane sizes are only valid for some models.
        if (words.Length >= 4 && IsFocalPlaneSizeValid(model))
        {
            if (words[2] >= 40)
                directory.Set(CrwDirectory.TagFocalPlaneXSize, words[2] * 25.4 / 1000);
            if (words[3] >= 40)
                directory.Set(CrwDirectory.TagFocalPlaneYSize, words[3] * 25.4 / 1000);
        }
    }

    private static bool IsFocalPlaneSizeValid(string model)
    {
        return !model.Contains("EOS")
            || Regex.IsMatch(model, @"\b(1DS?|5D|D30|D60|10D|20D|30D|K236)$")
            || Regex.IsMatch(model, @"\b((300D|350D|400D) DIGITAL|REBEL( XTi?)?|Kiss Digital( [NX])?)$");
    }

    // These records are the arrays that Canon cameras also write into the Exif makernote, so the makernote directory decodes them.
    private static CanonMakernoteDirectory? ReadCanonMakernote(IndexedReader reader, Dictionary<ushort, Record> records, out int focalUnits)
    {
        const int cameraSettingsArray = 0x0001;
        const int shotInfoArray = 0x0004;
        const int afInfoArray = 0x0012;

        focalUnits = 1;
        var makernote = new CanonMakernoteDirectory();
        foreach (var (recordTag, makernoteTag) in new[] { (RecordCameraSettings, cameraSettingsArray), (RecordShotInfo, shotInfoArray), (RecordAfInfo, afInfoArray) })
        {
            if (ReadUInt16Array(reader, records, recordTag, 4096) is not { Length: >= 2 } array)
                continue;

            makernote.Set(makernoteTag, array);

            // The focal length is in focal units, which the camera settings give per mm.
            if (recordTag == RecordCameraSettings && array.Length > 25)
                focalUnits = array[25];
        }

        return makernote.TagCount == 0 ? null : makernote;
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

    private static byte[]? ReadRecord(IndexedReader reader, Dictionary<ushort, Record> records, ushort tag, int maxSize)
    {
        if (!records.TryGetValue(tag, out var record))
            return null;

        // Inline records are padded to 8 bytes, so only the logical width of the value is used.
        var size = record.Inline ? Math.Min(record.Size, maxSize) : record.Size;
        return size > maxSize ? null : reader.GetBytes((int)record.Position, (int)size);
    }

    // Finds the records of all heaps. The first record found for a tag is used.
    private static Dictionary<ushort, Record> ReadRecords(IndexedReader reader)
    {
        var walk = new HeapWalk();
        if (reader.GetByte(0) != 'I' || reader.GetByte(1) != 'I' || reader.GetString(6, 8, Encoding.ASCII) != "HEAPCCDR")
            throw new InvalidDataException("Not a CRW file.");

        // Offsets are ints in the reader, so anything past 2 GB is ignored.
        var length = (int)Math.Min(reader.Length, int.MaxValue);
        long heapStart = reader.GetUInt32(2);
        if (!ReadHeap(reader, length, heapStart, length - heapStart, walk, 0, 0))
            throw new InvalidDataException("The root heap is truncated or its record table is out of range.");
        return walk.Records;
    }

    // Returns false when the heap or the position of its record table is invalid. Invalid child heaps are skipped.
    private static bool ReadHeap(IndexedReader reader, int fileLength, long start, long length, HeapWalk walk, int depth, ushort parentTag)
    {
        if (depth > MaxDepth || length < 6 || start < 0 || start + length > fileLength || !walk.Visited.Add((start, length)))
            return false;

        var tablePosition = start + reader.GetUInt32((int)(start + length - 4));
        if (tablePosition < start || tablePosition + 2 > start + length - 4)
            return false;

        var count = Math.Min((int)reader.GetUInt16((int)tablePosition), MaxRecords);
        for (var i = 0; i < count && walk.RecordsLeft > 0; i++)
        {
            walk.RecordsLeft--;
            var entry = tablePosition + 2 + i * 10L;
            if (entry + 10 > start + length - 4)
                return true; // keep the records read before the table was cut short

            var rawTag = reader.GetUInt16((int)entry);
            var tag = (ushort)(rawTag & 0x3FFF);
            var key = tag == RecordDescriptionOrComment && parentTag != RecordImageDescription ? RecordUserComment : tag;
            var storage = rawTag & 0xC000;
            if (storage is 0x8000 or 0xC000)
                continue; // reserved storage types

            if (storage == 0x4000)
            {
                // The data is stored inside the table entry, after the tag.
                TryAdd(walk.Records, key, new Record(entry + 2, 8, true));
                continue;
            }

            long size = reader.GetUInt32((int)entry + 2);
            long position = start + reader.GetUInt32((int)entry + 6);
            if (position + size > start + length - 4 || position < start)
                continue;

            if ((tag & 0x3800) is 0x2800 or 0x3000)
            {
                ReadHeap(reader, fileLength, position, size, walk, depth + 1, tag);
            }
            else
            {
                TryAdd(walk.Records, key, new Record(position, size));
            }
        }

        return true;
    }

    private static void TryAdd(Dictionary<ushort, Record> records, ushort tag, Record record)
    {
        if (!records.ContainsKey(tag))
            records[tag] = record;
    }
}
