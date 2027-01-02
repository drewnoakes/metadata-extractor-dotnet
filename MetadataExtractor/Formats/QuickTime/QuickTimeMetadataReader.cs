// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using System.Globalization;
using MetadataExtractor.Formats.Cr3;
using MetadataExtractor.Formats.Exif;
using MetadataExtractor.Formats.Exif.Makernotes;
using MetadataExtractor.Formats.FileType;
using MetadataExtractor.Formats.Tiff;
using MetadataExtractor.Formats.Xmp;

#pragma warning disable CS8602 // Dereference of a possibly null reference
#pragma warning disable CS8604 // Dereference of a possibly null reference

namespace MetadataExtractor.Formats.QuickTime;

public static class QuickTimeMetadataReader
{
    private const int MaxCr3MetadataBytes = 16 * 1024 * 1024;

    private static readonly DateTime _epoch = new(1904, 1, 1);
    private static readonly int[] _supportedAtomValueTypes = [1, 13, 14, 23, 27];
    private static readonly string[] _itemListDatePatterns =
    [
        "yyyy-MM-dd",
        "yyyy:MM:dd",
        "yyyy-MM-dd'T'HH:mm:ss.FFFFFFF",
        "yyyy-MM-dd HH:mm:ss.FFFFFFF",
        "yyyy:MM:dd HH:mm:ss.FFFFFFF"
    ];

    /// <summary>Reads metadata from a QuickTime, MP4 or CR3 stream.</summary>
    /// <param name="stream">The stream to read from its current position.</param>
    /// <returns>The directories found in the stream.</returns>
    public static IReadOnlyList<Directory> ReadMetadata(Stream stream) => ReadMetadata(stream, null);

    /// <summary>Reads metadata from a QuickTime, MP4 or CR3 stream.</summary>
    /// <param name="stream">The stream to read from its current position.</param>
    /// <param name="fileTypeDirectory">
    /// The caller's file type directory, if available. For an MP4 with the M4A major brand,
    /// the reader sets its expected extension to <c>m4a</c> and, for audio-only tracks,
    /// its MIME type to <c>audio/mp4</c>. The directory is updated in place and is not
    /// added to the returned list.
    /// </param>
    /// <returns>The directories found in the stream.</returns>
    public static IReadOnlyList<Directory> ReadMetadata(Stream stream, FileTypeDirectory? fileTypeDirectory = null)
    {
        var directories = new List<Directory>();
        QuickTimeMetadataHeaderDirectory? metaHeaderDirectory = null;
        Cr3Directory? cr3Directory = null;
        string? majorBrand = null;
        string? trackHandler = null;
        var hasAudioTrack = false;
        var hasOtherTrack = false;

        QuickTimeReader.ProcessAtoms(stream, Handler);

        if (fileTypeDirectory is not null && majorBrand == "M4A ")
        {
            fileTypeDirectory.Set(FileTypeDirectory.TagExpectedFileNameExtension, "m4a");

            // An M4A file can include video. Only report audio/mp4 when every track is known to be audio.
            if (hasAudioTrack && !hasOtherTrack)
                fileTypeDirectory.Set(FileTypeDirectory.TagDetectedFileMimeType, "audio/mp4");
        }

        return directories;

        QuickTimeMetadataHeaderDirectory GetMetaHeaderDirectory()
        {
            if (metaHeaderDirectory is null)
            {
                metaHeaderDirectory = new QuickTimeMetadataHeaderDirectory();
                directories.Add(metaHeaderDirectory);
            }

            return metaHeaderDirectory;
        }

        void AddError(string message)
        {
            GetMetaHeaderDirectory().AddError(message);
        }

        Cr3Directory GetCr3Directory()
        {
            if (cr3Directory is null)
            {
                cr3Directory = new Cr3Directory();
                directories.Add(cr3Directory);
            }

            return cr3Directory;
        }

        void AddCr3Error(string message)
        {
            GetCr3Directory().AddError(message);
        }

        void TrakHandler(AtomCallbackArgs a)
        {
            switch (a.TypeString)
            {
                case "mdia" when fileTypeDirectory is not null && majorBrand == "M4A ":
                    a.ProcessChildren(MediaHandler, AddError);
                    break;
                case "tkhd":
                {
                    var directory = new QuickTimeTrackHeaderDirectory();
                    var version = a.Reader.GetByte();
                    directory.Set(QuickTimeTrackHeaderDirectory.TagVersion, version);
                    directory.Set(QuickTimeTrackHeaderDirectory.TagFlags, a.Reader.GetBytes(3));
                    SetDate(directory, QuickTimeTrackHeaderDirectory.TagCreated, ReadTimeValue(a.Reader, version));
                    SetDate(directory, QuickTimeTrackHeaderDirectory.TagModified, ReadTimeValue(a.Reader, version));
                    directory.Set(QuickTimeTrackHeaderDirectory.TagTrackId, a.Reader.GetUInt32());
                    a.Reader.Skip(4L);
                    if (version == 1)
                        directory.Set(QuickTimeTrackHeaderDirectory.TagDuration, a.Reader.GetUInt64());
                    else
                        directory.Set(QuickTimeTrackHeaderDirectory.TagDuration, a.Reader.GetUInt32());
                    a.Reader.Skip(8L);
                    directory.Set(QuickTimeTrackHeaderDirectory.TagLayer, a.Reader.GetUInt16());
                    directory.Set(QuickTimeTrackHeaderDirectory.TagAlternateGroup, a.Reader.GetUInt16());
                    directory.Set(QuickTimeTrackHeaderDirectory.TagVolume, a.Reader.Get16BitFixedPoint());
                    a.Reader.Skip(2L);
                    directory.Set(QuickTimeTrackHeaderDirectory.TagMatrix, a.Reader.GetMatrix());
                    directory.Set(QuickTimeTrackHeaderDirectory.TagWidth, a.Reader.Get32BitFixedPoint());
                    directory.Set(QuickTimeTrackHeaderDirectory.TagHeight, a.Reader.Get32BitFixedPoint());
                    SetRotation(directory);
                    directories.Add(directory);
                    break;
                }
            }
        }

        void MediaHandler(AtomCallbackArgs a)
        {
            if (a.TypeString != "hdlr")
                return;

            // A missing, duplicate or incomplete handler leaves the track type uncertain.
            if (trackHandler is not null || a.BytesLeft < 12)
            {
                trackHandler = string.Empty;
                return;
            }

            a.Reader.Skip(8); // version/flags and pre-defined
            trackHandler = a.Reader.Get4ccString();
        }

        // Version 1 of the movie and track headers stores dates and durations in 64 bits instead of 32.
        static ulong ReadTimeValue(SequentialReader reader, byte version)
        {
            return version == 1 ? reader.GetUInt64() : reader.GetUInt32();
        }

        static void SetDate(Directory directory, int tagType, ulong secondsSinceEpoch)
        {
            if (secondsSinceEpoch <= (ulong)((DateTime.MaxValue - _epoch).Ticks / TimeSpan.TicksPerSecond))
                directory.Set(tagType, _epoch.AddTicks(TimeSpan.TicksPerSecond * (long)secondsSinceEpoch));
            else
                directory.AddError($"Date for tag \"{directory.GetTagName(tagType)}\" is out of range");
        }

        static void SetRotation(QuickTimeTrackHeaderDirectory directory)
        {
            var width = directory.GetInt32(QuickTimeTrackHeaderDirectory.TagWidth);
            var height = directory.GetInt32(QuickTimeTrackHeaderDirectory.TagHeight);
            if (width == 0 || height == 0 || directory.GetObject(QuickTimeTrackHeaderDirectory.TagRotation) is not null)
                return;

            if (directory.GetObject(QuickTimeTrackHeaderDirectory.TagMatrix) is float[] { Length: > 5 } matrix)
            {
                var x = matrix[1] + matrix[4];
                var y = matrix[0] + matrix[3];
                var theta = Math.Atan2(y, x);
                var degree = RadiansToDegrees(theta) - 45;

                directory.Set(QuickTimeTrackHeaderDirectory.TagRotation, degree);

                static double RadiansToDegrees(double radians) => (180 / Math.PI) * radians;
            }
        }

        void ReadCanonMetadata(AtomCallbackArgs container)
        {
            var ifd0Directories = new List<ExifIfd0Directory>();
            var exifDirectories = new List<ExifSubIfdDirectory>();
            var makernoteDirectories = new List<CanonMakernoteDirectory>();
            var gpsDirectories = new List<GpsDirectory>();

            container.ProcessChildren(UuidHandler, AddCr3Error);

            // CMT atoms may arrive out of order. Resolve only unambiguous parents
            // from this UUID, never from another metadata container.
            if (ifd0Directories.Count == 1)
            {
                foreach (var directory in exifDirectories)
                    directory.Parent = ifd0Directories[0];
                foreach (var directory in gpsDirectories)
                    directory.Parent = ifd0Directories[0];
            }

            if (exifDirectories.Count == 1)
            {
                foreach (var directory in makernoteDirectories)
                    directory.Parent = exifDirectories[0];
            }

            void UuidHandler(AtomCallbackArgs a)
            {
                switch (a.TypeString)
                {
                    case "CMT1":
                        ReadCr3Tiff(a, ifd0Directories);
                        break;
                    case "CMT2":
                        ReadCr3Tiff(a, exifDirectories);
                        break;
                    case "CMT3":
                        ReadCr3Tiff(a, makernoteDirectories);
                        break;
                    case "CMT4":
                        ReadCr3Tiff(a, gpsDirectories);
                        break;
                    case "CNCV":
                    {
                        if (a.BytesLeft > MaxCr3MetadataBytes)
                        {
                            AddCr3Error("CR3 compressor version exceeds the 16 MiB limit.");
                            break;
                        }

                        StringBuilder version = new();
                        byte[] buffer = new byte[256];
                        int remaining = (int)a.BytesLeft;
                        while (remaining > 0)
                        {
                            int count = Math.Min(remaining, buffer.Length);
                            a.Reader.GetBytes(buffer, 0, count);
                            remaining -= count;

                            int terminator = Array.IndexOf(buffer, (byte)0, 0, count);
                            int length = terminator < 0 ? count : terminator;
                            version.Append(Encoding.ASCII.GetString(buffer, 0, length));
                            if (terminator >= 0)
                                break;
                        }

                        GetCr3Directory().Set(Cr3Directory.TagCompressorVersion, version.ToString());
                        break;
                    }
                    case "THMB":
                    {
                        if (a.BytesLeft < 8)
                        {
                            AddCr3Error("Invalid CR3 thumbnail header size.");
                            break;
                        }

                        a.Reader.Skip(4); // Version and flags.
                        var width = a.Reader.GetUInt16();
                        var height = a.Reader.GetUInt16();
                        GetCr3Directory().Set(Cr3Directory.TagThumbnailWidth, width);
                        GetCr3Directory().Set(Cr3Directory.TagThumbnailHeight, height);
                        break;
                    }
                }
            }
        }

        void ReadCr3Tiff<T>(AtomCallbackArgs a, List<T> roots) where T : Directory, new()
        {
            if (a.BytesLeft > MaxCr3MetadataBytes)
            {
                AddCr3Error($"CR3 {a.TypeString} payload exceeds the 16 MiB limit.");
                return;
            }

            var handler = new QuickTimeTiffHandler<T>(directories);
            try
            {
                // TIFF offsets must be relative to, and bounded by, this CMT payload.
                var reader = new ByteArrayReader(a.Reader.GetBytes((int)a.BytesLeft));
                TiffReader.ProcessTiff(reader, handler);
            }
            catch (TiffProcessingException e)
            {
                AddCr3Error($"Error processing CR3 {a.TypeString}: {e.Message}");
            }
            catch (IOException e)
            {
                AddCr3Error($"Error reading CR3 {a.TypeString}: {e.Message}");
            }
            catch (OverflowException e)
            {
                AddCr3Error($"Error processing CR3 {a.TypeString}: {e.Message}");
            }
            finally
            {
                if (handler.RootDirectory is { } root)
                    roots.Add(root);
            }
        }

        void ReadCr3Preview(AtomCallbackArgs a)
        {
            if (a.BytesLeft < 8)
            {
                AddCr3Error("Invalid CR3 preview preamble size.");
                return;
            }

            a.Reader.Skip(8);
            var foundPreview = false;
            a.ProcessChildren(preview =>
            {
                if (preview.TypeString != "PRVW")
                    return;

                foundPreview = true;
                if (preview.BytesLeft < 10)
                {
                    AddCr3Error("Invalid CR3 preview header size.");
                    return;
                }

                preview.Reader.Skip(6); // Flags and reserved field.
                var width = preview.Reader.GetUInt16();
                var height = preview.Reader.GetUInt16();
                GetCr3Directory().Set(Cr3Directory.TagPreviewWidth, width);
                GetCr3Directory().Set(Cr3Directory.TagPreviewHeight, height);
                preview.Reader.Skip(preview.BytesLeft);
            }, AddCr3Error);

            if (!foundPreview)
                AddCr3Error("CR3 preview UUID does not contain a valid PRVW box.");
        }

        void UserDataHandler(AtomCallbackArgs a)
        {
            switch (a.Type)
            {
                case 0xa978797a: // "?xyz" (with a copyright symbol)
                    var stringSize = a.Reader.GetUInt16();
                    a.Reader.Skip(2); // uint16 language code
                    var stringBytes = a.Reader.GetBytes(stringSize);

                    // TODO parse ISO 6709 string into GeoLocation? GeoLocation does not (currently) support altitude, where ISO 6709 does
                    GetMetaHeaderDirectory().Set(
                        QuickTimeMetadataHeaderDirectory.TagGpsLocation,
                        new StringValue(stringBytes, Encoding.UTF8));
                    break;
                case 0x584D505F: // "XMP_" (XMP metadata)
                    var xmpBytes = a.Reader.GetNullTerminatedBytes((int)a.BytesLeft);
                    var xmpDirectory = new XmpReader().Extract(xmpBytes);
                    directories.Add(xmpDirectory);
                    break;
                case 0x6D657461: // "meta" (iTunes-style user-data metadata)
                    ReadMetaData(a, itemListByDefault: true);
                    break;
                case 0x58747261: // "Xtra" (Windows Media metadata, surfaced in the Windows Properties dialog)
                    ReadXtraBox(a);
                    break;
            }
        }

        void UserDataIlstHandler(AtomCallbackArgs a)
        {
            // ItemList children use 4CC keys (e.g. ©nam, ©cmt) and contain 'data' atoms.
            // Keyed metadata instead uses numeric indexes into a separate 'keys' table.
            var key = a.TypeString;
            // Ricoh Theta Z1 files may use '@' in place of the copyright prefix.
            if (key[0] is '\u00a9' or '@')
                key = key.Substring(1);

            ReadMetadataItem(a, key, keyShouldBeValid: false);
        }

        void ReadMetadataItem(AtomCallbackArgs item, string key, bool keyShouldBeValid)
        {
            if (!QuickTimeMetadataHeaderDirectory.TryGetTag(key, out int tag))
            {
                if (keyShouldBeValid)
                    AddError($"Unsupported ilst key \"{key}\"");
                return;
            }

            ReadDataAtoms(item, (dataTypeIndicator, data) =>
            {
                if (!_supportedAtomValueTypes.Contains((int)dataTypeIndicator))
                {
                    if (keyShouldBeValid)
                        AddError($"Unsupported type indicator \"{dataTypeIndicator}\" for key \"{key}\"");
                    return;
                }

                if (dataTypeIndicator == 23 && data.Length != 4)
                {
                    AddError($"Invalid Float32 value for key \"{key}\"");
                    return;
                }

                object value = dataTypeIndicator switch
                {
                    // UTF-8
                    1 => new StringValue(data, Encoding.UTF8),

                    // BE Float32 (used for user rating)
                    23 => BitConverter.ToSingle(BitConverter.IsLittleEndian ? Reversed(data) : data, 0),

                    // 13 JPEG, 14 PNG, 27 BMP
                    _ => data
                };

                value = tag switch
                {
                    QuickTimeMetadataHeaderDirectory.TagCreationDate when !keyShouldBeValid && key == "day" => ParseItemListDate(value),
                    QuickTimeMetadataHeaderDirectory.TagCreationDate or
                    QuickTimeMetadataHeaderDirectory.TagLocationDate => ParseDate(((StringValue)value).ToString()),
                    _ => value,
                };

                GetMetaHeaderDirectory().Set(tag, value);

                static byte[] Reversed(byte[] bytes)
                {
                    Array.Reverse(bytes);
                    return bytes;
                }

                static object ParseDate(string text)
                {
                    if (DirectoryExtensions.TryParseDateTimeOffset(text, out var offset))
                        return offset;

                    return DateTime.Parse(text);
                }

                static object ParseItemListDate(object value)
                {
                    if (value is not StringValue stringValue)
                        return value;

                    var text = stringValue.ToString();
                    if (DirectoryExtensions.TryParseDateTimeOffset(text, out var offset))
                        return offset;

                    // Exact formats require a complete date, rather than filling in missing components.
                    return DateTime.TryParseExact(text, _itemListDatePatterns, CultureInfo.InvariantCulture,
                        DateTimeStyles.AllowWhiteSpaces, out var date) ? date : value;
                }
            });
        }

        void ReadDataAtoms(AtomCallbackArgs item, Action<uint, byte[]> handler)
        {
            item.ProcessChildren(data =>
            {
                if (data.TypeString != "data")
                    return;

                if (data.BytesLeft < 8 || data.BytesLeft - 8 > int.MaxValue)
                {
                    GetMetaHeaderDirectory().AddError("Invalid metadata data atom size");
                    return;
                }

                var typeIndicator = data.Reader.GetUInt32();
                data.Reader.Skip(4); // locale selection is not currently supported
                handler(typeIndicator, data.Reader.GetBytes((int)data.BytesLeft));
            }, AddError);
        }

        void ReadXtraBox(AtomCallbackArgs a)
        {
            // The Windows 'Xtra' box is a flat list of tag entries (not nested atoms), so unlike
            // the atom-structured boxes we must advance to each entry's end manually using its
            // declared size, otherwise unhandled or trailing entries would misalign parsing.
            long xtraEnd = a.Reader.Position + a.BytesLeft;
            while (a.Reader.Position + 12 <= xtraEnd)
            {
                long entryStart = a.Reader.Position;
                long entrySize = a.Reader.GetUInt32();
                if (entrySize < 12 || entryStart + entrySize > xtraEnd)
                    break;
                long keyNameSize = a.Reader.GetUInt32();
                if (keyNameSize > entrySize)
                    break;
                string keyName = a.Reader.GetString((int)keyNameSize, Encoding.UTF8);
                long entryCount = a.Reader.GetUInt32();
                switch (keyName)
                {
                    case "WM/SubTitle":
                        GetMetaHeaderDirectory().Set(QuickTimeMetadataHeaderDirectory.TagSubtitle, ReadXtraValues(a.Reader, entryCount));
                        break;
                    case "WM/SharedUserRating":
                        a.Reader.GetUInt32(); // value length
                        a.Reader.GetUInt16(); // value type
                        GetMetaHeaderDirectory().Set(QuickTimeMetadataHeaderDirectory.TagRating, a.Reader.GetInt64());
                        break;
                    case "WM/Category":
                        GetMetaHeaderDirectory().Set(QuickTimeMetadataHeaderDirectory.TagCategory, ReadXtraValues(a.Reader, entryCount));
                        break;
                    case "WM/Mood":
                        GetMetaHeaderDirectory().Set(QuickTimeMetadataHeaderDirectory.TagMood, ReadXtraValues(a.Reader, entryCount));
                        break;
                }

                // Advance to the end of this entry regardless of which fields we consumed.
                long consumed = a.Reader.Position - entryStart;
                if (entrySize > consumed)
                    a.Reader.Skip(entrySize - consumed);
            }

            static string ReadXtraValues(SequentialReader reader, long entryCount)
            {
                var values = new List<string>();
                for (long i = 0; i < entryCount; i++)
                {
                    long valueSize = reader.GetUInt32();
                    reader.GetUInt16(); // value type
                    if (valueSize < 6)
                        break;
                    values.Add(reader.GetString((int)(valueSize - 6), Encoding.Unicode).Replace("\0", ""));
                }
                return string.Join(" | ", values);
            }
        }

        void ReadMetaData(AtomCallbackArgs container, bool itemListByDefault = false)
        {
            var bytesLeft = container.BytesLeft;
            if (bytesLeft >= 8)
            {
                var position = container.Stream.Position;
                var versionAndFlags = container.Reader.GetUInt32();
                var firstChildSize = container.Reader.GetUInt32();
                container.Stream.Position = position;

                // MP4/ISO 'meta' is a FullBox: skip its 1-byte version and 3-byte flags.
                // QuickTime may omit them; a size-zero child instead has its 4CC in the second word.
                if (versionAndFlags == 0 &&
                    (firstChildSize is 0 or 1 || (firstChildSize >= 8 && firstChildSize <= bytesLeft - 4)))
                {
                    container.Reader.Skip(4);
                }
            }

            var metaDataKeys = new List<string>();
            var metaDataHandlerType = string.Empty;
            container.ProcessChildren(MetaDataHandler, AddError);

            void MetaDataHandler(AtomCallbackArgs a)
            {
                // see https://developer.apple.com/library/archive/documentation/QuickTime/QTFF/Metadata/Metadata.html
                switch (a.TypeString)
                {
                    case "hdlr":
                        if (a.BytesLeft < 12)
                        {
                            AddError("Invalid metadata handler atom size");
                            break;
                        }
                        a.Reader.Skip(8); // version/flags and pre-defined
                        // 'mdir' identifies ItemList metadata; 'mdta' identifies keyed metadata.
                        metaDataHandlerType = a.Reader.Get4ccString();
                        break;
                    case "keys":
                    {
                        // Key names used to decode the indexed 'ilst' entries for the 'mdta' handler.
                        a.Reader.Skip(4); // 1 byte version, 3 bytes flags
                        var entryCount = a.Reader.GetUInt32();
                        for (int i = 1; i <= entryCount; i++)
                        {
                            var keySize = a.Reader.GetUInt32();
                            var keyValueSize = (int)keySize - 8;
                            a.Reader.Skip(4); // uint32: key namespace
                            var keyValue = a.Reader.GetBytes(keyValueSize);
                            metaDataKeys.Add(Encoding.UTF8.GetString(keyValue));
                        }
                        break;
                    }
                    case "ilst":
                    {
                        // Both 'mdir' and 'mdta' use 'ilst', but with different kinds of item keys.
                        if (metaDataHandlerType == "mdir" || (itemListByDefault && metaDataHandlerType != "mdta"))
                        {
                            a.ProcessChildren(UserDataIlstHandler, AddError);
                            break;
                        }

                        a.ProcessChildren(item =>
                        {
                            // Indexes into the metadata item keys atom are 1-based (1…entry_count).
                            if (item.Type < 1 || item.Type > metaDataKeys.Count)
                            {
                                GetMetaHeaderDirectory().AddError("Invalid ilst atom type");
                                return;
                            }
                            var key = metaDataKeys[(int)item.Type - 1];

                            ReadMetadataItem(item, key, keyShouldBeValid: true);
                        }, AddError);

                        break;
                    }
                }
            }
        }

        void MoovHandler(AtomCallbackArgs a)
        {
            switch (a.TypeString)
            {
                case "mvhd":
                {
                    var directory = new QuickTimeMovieHeaderDirectory();
                    var version = a.Reader.GetByte();
                    directory.Set(QuickTimeMovieHeaderDirectory.TagVersion, version);
                    directory.Set(QuickTimeMovieHeaderDirectory.TagFlags, a.Reader.GetBytes(3));
                    SetDate(directory, QuickTimeMovieHeaderDirectory.TagCreated, ReadTimeValue(a.Reader, version));
                    SetDate(directory, QuickTimeMovieHeaderDirectory.TagModified, ReadTimeValue(a.Reader, version));
                    var timeScale = a.Reader.GetUInt32();
                    directory.Set(QuickTimeMovieHeaderDirectory.TagTimeScale, timeScale);
                    var seconds = (double)ReadTimeValue(a.Reader, version) / (timeScale == 0 ? 1 : timeScale);
                    if (seconds < TimeSpan.MaxValue.TotalSeconds)
                        directory.Set(QuickTimeMovieHeaderDirectory.TagDuration, TimeSpan.FromSeconds(seconds));
                    else
                        directory.AddError("Movie duration is unknown or out of range");
                    directory.Set(QuickTimeMovieHeaderDirectory.TagPreferredRate, a.Reader.Get32BitFixedPoint());
                    directory.Set(QuickTimeMovieHeaderDirectory.TagPreferredVolume, a.Reader.Get16BitFixedPoint());
                    a.Reader.Skip(10);
                    directory.Set(QuickTimeMovieHeaderDirectory.TagMatrix, a.Reader.GetBytes(36));
                    directory.Set(QuickTimeMovieHeaderDirectory.TagPreviewTime, a.Reader.GetUInt32());
                    directory.Set(QuickTimeMovieHeaderDirectory.TagPreviewDuration, a.Reader.GetUInt32());
                    directory.Set(QuickTimeMovieHeaderDirectory.TagPosterTime, a.Reader.GetUInt32());
                    directory.Set(QuickTimeMovieHeaderDirectory.TagSelectionTime, a.Reader.GetUInt32());
                    directory.Set(QuickTimeMovieHeaderDirectory.TagSelectionDuration, a.Reader.GetUInt32());
                    directory.Set(QuickTimeMovieHeaderDirectory.TagCurrentTime, a.Reader.GetUInt32());
                    directory.Set(QuickTimeMovieHeaderDirectory.TagNextTrackId, a.Reader.GetUInt32());
                    directories.Add(directory);
                    break;
                }
                case "uuid":
                {
                    ReadOnlySpan<byte> cr3 = [0x85, 0xc0, 0xb6, 0x87, 0x82, 0x0f, 0x11, 0xe0, 0x81, 0x11, 0xf4, 0xce, 0x46, 0x2b, 0x6a, 0x48];
                    if (a.BytesLeft < cr3.Length)
                    {
                        AddError("Invalid UUID atom size.");
                        break;
                    }

                    Span<byte> actual = stackalloc byte[cr3.Length];
                    a.Reader.GetBytes(actual);
                    if (cr3.SequenceEqual(actual))
                    {
                        ReadCanonMetadata(a);
                    }
                    break;
                }
                case "trak":
                {
                    trackHandler = null;
                    a.ProcessChildren(TrakHandler, AddError);
                    if (trackHandler == "soun")
                        hasAudioTrack = true;
                    else
                        hasOtherTrack = true;
                    break;
                }
                case "meta":
                {
                    ReadMetaData(a);
                    break;
                }
                case "udta":
                {
                    a.ProcessChildren(UserDataHandler, AddError);
                    break;
                }
                /*
                case "clip":
                {
                    a.ProcessChildren(clipHandler, AddError);
                    break;
                }
                case "prfl":
                {
                    a.Reader.Skip(4L);
                    var partId = a.Reader.GetUInt32();
                    var featureCode = a.Reader.GetUInt32();
                    var featureValue = string.Join(" ", a.Reader.GetBytes(4).Select(v => v.ToString("X2")));
                    Debug.WriteLine($"PartId={partId} FeatureCode={featureCode} FeatureValue={featureValue}");
                    break;
                }
                */
            }
        }

        void Handler(AtomCallbackArgs a)
        {
            switch (a.TypeString)
            {
                case "moov":
                {
                    a.ProcessChildren(MoovHandler, AddError);
                    break;
                }
                case "uuid":
                {
                    ReadOnlySpan<byte> xmp = [0xbe, 0x7a, 0xcf, 0xcb, 0x97, 0xa9, 0x42, 0xe8, 0x9c, 0x71, 0x99, 0x94, 0x91, 0xe3, 0xaf, 0xac];
                    ReadOnlySpan<byte> preview = [0xea, 0xf4, 0x2b, 0x5e, 0x1c, 0x98, 0x4b, 0x88, 0xb9, 0xfb, 0xb7, 0xdc, 0x40, 0x6e, 0x4d, 0x16];
                    if (a.BytesLeft >= xmp.Length)
                    {
                        Span<byte> uuid = stackalloc byte[16]; // xmp length is 16

                        a.Reader.GetBytes(uuid);
                        if (xmp.SequenceEqual(uuid))
                        {
                            var xmpBytes = a.Reader.GetNullTerminatedBytes((int)a.BytesLeft);
                            var xmpDirectory = new XmpReader().Extract(xmpBytes);
                            directories.Add(xmpDirectory);
                        }
                        else if (preview.SequenceEqual(uuid))
                        {
                            ReadCr3Preview(a);
                        }
                    }
                    break;
                }
                case "ftyp":
                {
                    var directory = new QuickTimeFileTypeDirectory();
                    var brand = a.Reader.Get4ccString();
                    majorBrand ??= brand;
                    directory.Set(QuickTimeFileTypeDirectory.TagMajorBrand, brand);
                    directory.Set(QuickTimeFileTypeDirectory.TagMinorVersion, a.Reader.GetUInt32());
                    var compatibleBrands = new List<string>();
                    while (a.BytesLeft >= 4)
                    {
                        compatibleBrands.Add(a.Reader.Get4ccString());
                    }
                    directory.Set(QuickTimeFileTypeDirectory.TagCompatibleBrands, compatibleBrands.ToArray());
                    directories.Add(directory);
                    break;
                }
            }
        }
    }
}
