// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using System.Text.RegularExpressions;
using MetadataExtractor.Formats.Dng;
using MetadataExtractor.Formats.Exif.Makernotes;
using MetadataExtractor.Formats.GeoTiff;
using MetadataExtractor.Formats.Icc;
using MetadataExtractor.Formats.Iptc;
using MetadataExtractor.Formats.Jpeg;
using MetadataExtractor.Formats.Photoshop;
using MetadataExtractor.Formats.Tiff;
using MetadataExtractor.Formats.Xmp;

namespace MetadataExtractor.Formats.Exif;

/// <summary>
/// Implementation of <see cref="ITiffHandler"/> used for handling TIFF tags according to the Exif standard.
/// <para />
/// Includes support for camera manufacturer makernotes.
/// </summary>
/// <author>Drew Noakes https://drewnoakes.com</author>
public class ExifTiffHandler : DirectoryTiffHandler
{
    private readonly int _exifStartOffset;

    public ExifTiffHandler(List<Directory> directories, int exifStartOffset)
        : base(directories)
    {
        _exifStartOffset = exifStartOffset;
    }

    /// <exception cref="TiffProcessingException"/>
    public override TiffStandard ProcessTiffMarker(ushort marker)
    {
#pragma warning disable format

        const ushort StandardTiffMarker     = 0x002A;
        const ushort BigTiffMarker          = 0x002B;
        const ushort OlympusRawTiffMarker   = 0x4F52; // for ORF files
        const ushort OlympusRawTiffMarker2  = 0x5352; // for ORF files
        const ushort PanasonicRawTiffMarker = 0x0055; // for RAW, RW2, and RWL files

#pragma warning restore format

        switch (marker)
        {
            case StandardTiffMarker:
            case BigTiffMarker:
            case OlympusRawTiffMarker:  // Todo: implement an IFD0
            case OlympusRawTiffMarker2: // Todo: implement an IFD0
                PushDirectory(new ExifIfd0Directory());
                break;
            case PanasonicRawTiffMarker:
                PushDirectory(new PanasonicRawIfd0Directory());
                break;
            default:
                throw new TiffProcessingException($"Unexpected TIFF marker: 0x{marker:X}");
        }

        return marker == BigTiffMarker
            ? TiffStandard.BigTiff
            : TiffStandard.Tiff;
    }

    public override bool TryEnterSubIfd(int tagId)
    {
        if (tagId == ExifDirectoryBase.TagSubIfdOffset)
        {
            PushDirectory(new ExifSubIfdDirectory());
            return true;
        }

        if (tagId == KodakKdcTagId && CurrentDirectory is ExifIfd0Directory kdcIfd0 && IsKodak(kdcIfd0.GetString(ExifDirectoryBase.TagMake)))
        {
            // KDC files keep the serial number in a separate IFD
            PushDirectory(new KodakKdcDirectory());
            return true;
        }

        if (CurrentDirectory is ExifIfd0Directory or PanasonicRawIfd0Directory)
        {
            if (tagId == ExifIfd0Directory.TagExifSubIfdOffset)
            {
                PushDirectory(new ExifSubIfdDirectory());
                return true;
            }
            if (tagId == ExifIfd0Directory.TagGpsInfoOffset)
            {
                PushDirectory(new GpsDirectory());
                return true;
            }
        }
        else if (CurrentDirectory is ExifSubIfdDirectory)
        {
            if (tagId == ExifSubIfdDirectory.TagInteropOffset)
            {
                PushDirectory(new ExifInteropDirectory());
                return true;
            }
        }
        else if (CurrentDirectory is OlympusMakernoteDirectory)
        {
            // Note: these also appear in CustomProcessTag because some are IFD pointers while others begin immediately
            // for the same directories
            switch (tagId)
            {
                case OlympusMakernoteDirectory.TagEquipment:
                    PushDirectory(new OlympusEquipmentMakernoteDirectory());
                    return true;
                case OlympusMakernoteDirectory.TagCameraSettings:
                    PushDirectory(new OlympusCameraSettingsMakernoteDirectory());
                    return true;
                case OlympusMakernoteDirectory.TagRawDevelopment:
                    PushDirectory(new OlympusRawDevelopmentMakernoteDirectory());
                    return true;
                case OlympusMakernoteDirectory.TagRawDevelopment2:
                    PushDirectory(new OlympusRawDevelopment2MakernoteDirectory());
                    return true;
                case OlympusMakernoteDirectory.TagImageProcessing:
                    PushDirectory(new OlympusImageProcessingMakernoteDirectory());
                    return true;
                case OlympusMakernoteDirectory.TagFocusInfo:
                    PushDirectory(new OlympusFocusInfoMakernoteDirectory());
                    return true;
                case OlympusMakernoteDirectory.TagRawInfo:
                    PushDirectory(new OlympusRawInfoMakernoteDirectory());
                    return true;
                case OlympusMakernoteDirectory.TagMainInfo:
                    PushDirectory(new OlympusMakernoteDirectory());
                    return true;
            }
        }

        return false;
    }

    public override bool HasFollowerIfd()
    {
        // If the next IFD is IFD1, it's a thumbnail for JPG and some TIFF-based images
        // NOTE: this is not true for some other image types, but those are not implemented yet
        if (CurrentDirectory is ExifIfd0Directory)
        {
            PushDirectory(new ExifThumbnailDirectory(_exifStartOffset));
            return true;
        }
        else
        {
            // In multipage TIFFs, the 'follower' IFD points to the next image in the set
            PushDirectory(new ExifImageDirectory());
            return true;
        }
    }

    public override bool CustomProcessTag(in TiffReaderContext context, int tagId, int valueOffset, int byteCount)
    {
        // Some 0x0000 tags have a 0 byteCount. Determine whether it's bad.
        if (tagId == 0)
        {
            if (CurrentDirectory!.ContainsTag(tagId))
            {
                // Let it go through for now. Some directories handle it, some don't.
                return false;
            }

            // Skip over 0x0000 tags that don't have any associated bytes. No idea what it contains in this case, if anything.
            if (byteCount == 0)
                return true;
        }

        // Custom processing for the Makernote tag
        if (tagId == ExifDirectoryBase.TagMakernote && CurrentDirectory is ExifSubIfdDirectory)
            return ProcessMakernote(in context, valueOffset);

        // Custom processing for embedded IPTC data
        if (tagId == ExifDirectoryBase.TagIptcNaa && CurrentDirectory is ExifIfd0Directory)
        {
            // NOTE Adobe sets type 4 for IPTC instead of 7
            if (context.Reader.GetSByte(valueOffset) == 0x1c)
            {
                var iptcBytes = context.Reader.GetBytes(valueOffset, byteCount);
                var iptcDirectory = new IptcReader().Extract(new SequentialByteArrayReader(iptcBytes), iptcBytes.Length);
                iptcDirectory.Parent = CurrentDirectory;
                Directories.Add(iptcDirectory);
                return true;
            }
            return false;
        }

        // Custom processing for ICC Profile data
        if (tagId == ExifDirectoryBase.TagInterColorProfile)
        {
            var iccBytes = context.Reader.GetBytes(valueOffset, byteCount);
            var iccDirectory = new IccReader().Extract(new ByteArrayReader(iccBytes));
            iccDirectory.Parent = CurrentDirectory;
            Directories.Add(iccDirectory);
            return true;
        }

        // Custom processing for Photoshop data
        if (tagId == ExifDirectoryBase.TagPhotoshopSettings && CurrentDirectory is ExifIfd0Directory)
        {
            var photoshopBytes = context.Reader.GetBytes(valueOffset, byteCount);
            var photoshopDirectories = new PhotoshopReader().Extract(new SequentialByteArrayReader(photoshopBytes), byteCount);
            if (photoshopDirectories.Count != 0)
            {
                // Could be any number of directories. Only assign the Parent to the PhotoshopDirectory
                photoshopDirectories.OfType<PhotoshopDirectory>().First().Parent = CurrentDirectory;
                Directories.AddRange(photoshopDirectories);
            }
            return true;
        }

        // Custom processing for embedded XMP data
        if (tagId == ExifDirectoryBase.TagApplicationNotes && CurrentDirectory is ExifIfd0Directory or ExifSubIfdDirectory)
        {
            var xmpDirectory = new XmpReader().Extract(context.Reader.GetNullTerminatedBytes(valueOffset, byteCount));
            xmpDirectory.Parent = CurrentDirectory;
            Directories.Add(xmpDirectory);
            return true;
        }

        // Custom processing for Apple RunTime tag
        if (tagId == AppleMakernoteDirectory.TagRunTime && CurrentDirectory is AppleMakernoteDirectory)
        {
            var bytes = context.Reader.GetBytes(valueOffset, byteCount);
            var directory = AppleRunTimeMakernoteDirectory.Parse(bytes);
            directory.Parent = CurrentDirectory;
            Directories.Add(directory);
            return true;
        }

        if (HandlePrintIM(CurrentDirectory!, tagId))
        {
            var printIMDirectory = new PrintIMDirectory { Parent = CurrentDirectory };
            Directories.Add(printIMDirectory);
            ProcessPrintIM(printIMDirectory, valueOffset, context.Reader, byteCount);
            return true;
        }

        // Note: these also appear in TryEnterSubIfd because some are IFD pointers while others begin immediately
        // for the same directories
        if (CurrentDirectory is OlympusMakernoteDirectory)
        {
            switch (tagId)
            {
                case OlympusMakernoteDirectory.TagEquipment:
                    PushDirectory(new OlympusEquipmentMakernoteDirectory());
                    TiffReader.ProcessIfd(this, context, valueOffset);
                    return true;
                case OlympusMakernoteDirectory.TagCameraSettings:
                    PushDirectory(new OlympusCameraSettingsMakernoteDirectory());
                    TiffReader.ProcessIfd(this, context, valueOffset);
                    return true;
                case OlympusMakernoteDirectory.TagRawDevelopment:
                    PushDirectory(new OlympusRawDevelopmentMakernoteDirectory());
                    TiffReader.ProcessIfd(this, context, valueOffset);
                    return true;
                case OlympusMakernoteDirectory.TagRawDevelopment2:
                    PushDirectory(new OlympusRawDevelopment2MakernoteDirectory());
                    TiffReader.ProcessIfd(this, context, valueOffset);
                    return true;
                case OlympusMakernoteDirectory.TagImageProcessing:
                    PushDirectory(new OlympusImageProcessingMakernoteDirectory());
                    TiffReader.ProcessIfd(this, context, valueOffset);
                    return true;
                case OlympusMakernoteDirectory.TagFocusInfo:
                    PushDirectory(new OlympusFocusInfoMakernoteDirectory());
                    TiffReader.ProcessIfd(this, context, valueOffset);
                    return true;
                case OlympusMakernoteDirectory.TagRawInfo:
                    PushDirectory(new OlympusRawInfoMakernoteDirectory());
                    TiffReader.ProcessIfd(this, context, valueOffset);
                    return true;
                case OlympusMakernoteDirectory.TagMainInfo:
                    PushDirectory(new OlympusMakernoteDirectory());
                    TiffReader.ProcessIfd(this, context, valueOffset);
                    return true;
            }
        }
        else if (CurrentDirectory is PanasonicRawIfd0Directory)
        {
            // these contain binary data with specific offsets, and can't be processed as regular IFD's.
            // The binary data is broken into 'fake' tags and there is a pattern.
            switch (tagId)
            {
                case PanasonicRawIfd0Directory.TagWbInfo:
                    var dirWbInfo = new PanasonicRawWbInfoDirectory { Parent = CurrentDirectory };
                    Directories.Add(dirWbInfo);
                    ProcessBinary(dirWbInfo, valueOffset, context.Reader, byteCount, isSigned: false, arrayLength: 2);
                    return true;
                case PanasonicRawIfd0Directory.TagWbInfo2:
                    var dirWbInfo2 = new PanasonicRawWbInfo2Directory { Parent = CurrentDirectory };
                    Directories.Add(dirWbInfo2);
                    ProcessBinary(dirWbInfo2, valueOffset, context.Reader, byteCount, isSigned: false, arrayLength: 3);
                    return true;
                case PanasonicRawIfd0Directory.TagDistortionInfo:
                    var dirDistort = new PanasonicRawDistortionDirectory { Parent = CurrentDirectory };
                    Directories.Add(dirDistort);
                    ProcessBinary(dirDistort, valueOffset, context.Reader, byteCount, isSigned: true, arrayLength: 1);
                    return true;
            }

            // Panasonic RAW sometimes contains an embedded version of the data as a JPG file.
            if (tagId == PanasonicRawIfd0Directory.TagJpgFromRaw)
            {
                // Extract information from embedded image since it is metadata-rich
                var bytes = context.Reader.GetBytes(valueOffset, byteCount);
                var stream = new MemoryStream(bytes);

                foreach (var directory in JpegMetadataReader.ReadMetadata(stream))
                {
                    directory.Parent = CurrentDirectory;
                    Directories.Add(directory);
                }

                return true;
            }

            static void ProcessBinary(Directory directory, int tagValueOffset, IndexedReader reader, int byteCount, bool isSigned, int arrayLength)
            {
                // expects signed/unsigned int16 (for now)
                var byteSize = isSigned ? sizeof(short) : sizeof(ushort);

                // 'directory' is assumed to contain tags that correspond to the byte position unless it's a set of bytes
                for (var i = 0; i < byteCount; i++)
                {
                    if (directory.HasTagName(i))
                    {
                        // only process this tag if the 'next' integral tag exists. Otherwise, it's a set of bytes
                        if (i < byteCount - 1 && directory.HasTagName(i + 1))
                        {
                            if (isSigned)
                                directory.Set(i, reader.GetInt16(tagValueOffset + i * byteSize));
                            else
                                directory.Set(i, reader.GetUInt16(tagValueOffset + i * byteSize));
                        }
                        else
                        {
                            // the next arrayLength bytes are a multi-byte value
                            if (isSigned)
                            {
                                var val = new short[arrayLength];
                                for (var j = 0; j < val.Length; j++)
                                    val[j] = reader.GetInt16(tagValueOffset + (i + j) * byteSize);
                                directory.Set(i, val);
                            }
                            else
                            {
                                var val = new ushort[arrayLength];
                                for (var j = 0; j < val.Length; j++)
                                    val[j] = reader.GetUInt16(tagValueOffset + (i + j) * byteSize);
                                directory.Set(i, val);
                            }

                            i += arrayLength - 1;
                        }
                    }

                }
            }
        }

        if (CurrentDirectory is FujifilmMakernoteDirectory && byteCount is 2 or 4)
        {
            // Each of these tags holds a number with several settings in separate bit fields
            Func<uint, Directory>? create = tagId switch
            {
                0x102B => FujifilmPrioritySettingsDirectory.FromValue,
                0x102D => FujifilmFocusSettingsDirectory.FromValue,
                0x102E => FujifilmAfcSettingsDirectory.FromValue,
                0x1103 => FujifilmDriveSettingsDirectory.FromValue,
                _ => null,
            };

            if (create is not null)
            {
                var settings = create(byteCount == 2 ? context.Reader.GetUInt16(valueOffset) : context.Reader.GetUInt32(valueOffset));
                settings.Parent = CurrentDirectory;
                Directories.Add(settings);
            }
        }

        if (CurrentDirectory is PentaxType2MakernoteDirectory)
        {
            Directory? pentaxDirectory = tagId switch
            {
                PentaxType2MakernoteDirectory.TagCameraInfo => PentaxCameraInfoDirectory.FromReader(context.Reader, valueOffset, byteCount),
                PentaxType2MakernoteDirectory.TagTimeInfo => PentaxTimeInfoDirectory.FromReader(context.Reader, valueOffset, byteCount),
                PentaxType2MakernoteDirectory.TagAWBInfo => PentaxAwbInfoDirectory.FromReader(context.Reader, valueOffset, byteCount),
                PentaxType2MakernoteDirectory.TagLensCorr => PentaxLensCorrDirectory.FromReader(context.Reader, valueOffset, byteCount),
                PentaxType2MakernoteDirectory.TagFaceInfo => PentaxFaceInfoDirectory.FromReader(context.Reader, valueOffset, byteCount),
                PentaxType2MakernoteDirectory.TagShakeReductionInfo => PentaxSRInfoDirectory.FromReader(context.Reader, valueOffset, byteCount),
                PentaxType2MakernoteDirectory.TagCameraSettings => PentaxCameraSettingsDirectory.FromReader(context.Reader, valueOffset, byteCount, GetModel()),
                PentaxType2MakernoteDirectory.TagAEInfo => PentaxAEInfoDirectory.FromReader(context.Reader, valueOffset, byteCount),
                PentaxType2MakernoteDirectory.TagLensRec => PentaxLensRecDirectory.FromReader(context.Reader, valueOffset, byteCount),
                PentaxType2MakernoteDirectory.TagFlashInfo => PentaxFlashInfoDirectory.FromReader(context.Reader, valueOffset, byteCount),
                PentaxType2MakernoteDirectory.TagBatteryInfo => PentaxBatteryInfoDirectory.FromReader(context.Reader, valueOffset, byteCount, GetModel()),
                PentaxType2MakernoteDirectory.TagAFInfo => PentaxAFInfoDirectory.FromReader(context.Reader, valueOffset, byteCount, GetModel()),
                PentaxType2MakernoteDirectory.TagKelvinWB => PentaxKelvinWBDirectory.FromReader(context.Reader, valueOffset, byteCount),
                PentaxType2MakernoteDirectory.TagColorInfo => PentaxColorInfoDirectory.FromReader(context.Reader, valueOffset, byteCount),
                PentaxType2MakernoteDirectory.TagEVStepInfo => PentaxEVStepInfoDirectory.FromReader(context.Reader, valueOffset, byteCount),
                PentaxType2MakernoteDirectory.TagShotInfo => PentaxShotInfoDirectory.FromReader(context.Reader, valueOffset, byteCount, GetModel()),
                PentaxType2MakernoteDirectory.TagLevelInfo => PentaxBinary.ModelMatches(GetModel(), "K-3 Mark III")
                    ? PentaxLevelInfoK3IIIDirectory.FromReader(context.Reader, valueOffset, byteCount)
                    : PentaxLevelInfoDirectory.FromReader(context.Reader, valueOffset, byteCount, GetModel()),
                PentaxType2MakernoteDirectory.TagFacePos => GetPentaxFacesDetected() is > 0 and var faces
                    ? PentaxFacePosDirectory.FromReader(context.Reader, valueOffset, byteCount, faces)
                    : null,
                PentaxType2MakernoteDirectory.TagFaceSize => GetPentaxFacesDetected() is > 0 and var faces
                    ? PentaxFaceSizeDirectory.FromReader(context.Reader, valueOffset, byteCount, faces)
                    : null,
                PentaxType2MakernoteDirectory.TagFilterInfo => PentaxFilterInfoDirectory.FromReader(context.Reader, valueOffset, byteCount, GetMake()?.StartsWith("RICOH", StringComparison.OrdinalIgnoreCase) == true),
                PentaxType2MakernoteDirectory.TagCAFPointInfo => PentaxCafPointInfoDirectory.FromReader(context.Reader, valueOffset, byteCount),
                PentaxType2MakernoteDirectory.TagAFPointInfo => PentaxAfPointInfoDirectory.FromReader(context.Reader, valueOffset, byteCount, GetModel()),
                PentaxType2MakernoteDirectory.TagImageControl => PentaxImageControlDirectory.FromReader(context.Reader, valueOffset, byteCount),
                PentaxType2MakernoteDirectory.TagFaceInfoK3III => PentaxFaceInfoK3IIIDirectory.FromReader(context.Reader, valueOffset, byteCount),
                PentaxType2MakernoteDirectory.TagAFInfoK3III => PentaxAFInfoK3IIIDirectory.FromReader(context.Reader, valueOffset, byteCount),
                PentaxType2MakernoteDirectory.TagWBLevels => PentaxWBLevelsDirectory.FromReader(context.Reader, valueOffset, byteCount),
                PentaxType2MakernoteDirectory.TagLensInfoQ => PentaxLensInfoQDirectory.FromReader(context.Reader, valueOffset, byteCount),
                PentaxType2MakernoteDirectory.TagPixelShiftInfo => PentaxPixelShiftInfoDirectory.FromReader(context.Reader, valueOffset, byteCount),
                PentaxType2MakernoteDirectory.TagTempInfo => PentaxTempInfoDirectory.FromReader(context.Reader, valueOffset, byteCount, GetModel()),
                _ => null,
            };

            if (pentaxDirectory is not null)
            {
                // Blocks that are not understood for this model give empty directories
                if (pentaxDirectory.Tags.Count > 0 || pentaxDirectory.HasError)
                {
                    // The raw block stays available in the maker note directory
                    pentaxDirectory.Parent = CurrentDirectory;
                    Directories.Add(pentaxDirectory);
                }

                return false;
            }

            if (tagId == PentaxType2MakernoteDirectory.TagLensInfo)
            {
                // The lens information has the lens data in it
                var (lensInfo, lensData) = PentaxLensInfoDirectory.FromReader(context.Reader, valueOffset, byteCount, GetModel());
                foreach (Directory? lensDirectory in new Directory?[] { lensInfo, lensData })
                {
                    if (lensDirectory is null || lensDirectory.Tags.Count == 0)
                        continue;

                    lensDirectory.Parent = CurrentDirectory;
                    Directories.Add(lensDirectory);
                }

                return false;
            }
        }

        // Pentax and Samsung DNG files keep a maker note in the DNGPrivateData tag
        if (tagId == DngDirectory.TagDngPrivateData && TryProcessPentaxDngPrivateData(context, valueOffset, byteCount))
            return false;

        if (tagId is NikonType2MakernoteDirectory.TagPictureControl or NikonType2MakernoteDirectory.TagPictureControl2 && CurrentDirectory is NikonType2MakernoteDirectory)
        {
            if (byteCount == 58)
            {
                var bytes = context.Reader.GetBytes(valueOffset, byteCount);
                var directory = NikonPictureControl1Directory.FromBytes(bytes);
                directory.Parent = CurrentDirectory;
                Directories.Add(directory);
                return true;
            }
            else if (byteCount == 68)
            {
                var bytes = context.Reader.GetBytes(valueOffset, byteCount);
                var directory = NikonPictureControl2Directory.FromBytes(bytes);
                directory.Parent = CurrentDirectory;
                Directories.Add(directory);
                return true;
            }
            else if (byteCount == 74)
            {
                // TODO NikonPictureControl3Directory
            }
        }

        return false;
    }

    public override void EndingIfd(in TiffReaderContext context)
    {
        if (CurrentDirectory is CanonMakernoteDirectory canon)
            AddCanonInternalSerialNumber(canon);
        else if (CurrentDirectory is SonyType1MakernoteDirectory sony)
            AddSonyInternalSerialNumber(sony);

        if (CurrentDirectory is ExifIfd0Directory or ExifSubIfdDirectory or ExifThumbnailDirectory or ExifImageDirectory)
        {
            var directory = CurrentDirectory;
            if (directory.ContainsTag(ExifDirectoryBase.TagGeoTiffGeoKeys))
            {
                // Keys can reference tags that have not been visited yet.
                ProcessGeoTiff(directory);
            }
        }

        base.EndingIfd(context);
    }

    private void ProcessGeoTiff(Directory sourceDirectory)
    {
        var geoTiffDirectory = new GeoTiffDirectory { Parent = sourceDirectory };
        Directories.Add(geoTiffDirectory);

        var sourceKeys = sourceDirectory.GetObject(ExifDirectoryBase.TagGeoTiffGeoKeys);
        // The CLR also matches short[] with "is ushort[]", but GeoTIFF requires unsigned SHORT.
        if (sourceKeys is not ushort[] geoKeys || sourceKeys.GetType() != typeof(ushort[]))
        {
            geoTiffDirectory.AddError(sourceKeys is ushort
                ? "GeoTIFF key directory header is truncated"
                : "GeoTIFF key directory must have type SHORT");
            return;
        }

        if (geoKeys.Length < 4)
        {
            geoTiffDirectory.AddError("GeoTIFF key directory header is truncated");
            return;
        }

        if (geoKeys[0] != 1 || geoKeys[1] != 1 || geoKeys[2] > 1)
        {
            geoTiffDirectory.AddError($"Unsupported GeoTIFF key directory version {geoKeys[0]}.{geoKeys[1]}.{geoKeys[2]}");
            return;
        }

        var numberOfKeys = geoKeys[3];
        var keyTableEnd = 4 + 4 * numberOfKeys;
        if (keyTableEnd > geoKeys.Length)
        {
            geoTiffDirectory.AddError($"GeoTIFF key directory declares {numberOfKeys} keys but its key table is truncated");
            return;
        }

        var seenKeys = new HashSet<ushort>();
        for (var i = 4; i < keyTableEnd; i += 4)
        {
            var keyId = geoKeys[i];
            var tiffTagLocation = geoKeys[i + 1];
            var valueCount = geoKeys[i + 2];
            var valueOffset = geoKeys[i + 3];

            if (!seenKeys.Add(keyId))
            {
                geoTiffDirectory.AddError($"Duplicate GeoTIFF key {keyId}");
                continue;
            }

            if (valueCount == 0)
            {
                geoTiffDirectory.AddError($"GeoTIFF key {keyId} has zero count");
                continue;
            }

            switch (tiffTagLocation)
            {
                case 0:
                    if (valueCount != 1)
                        geoTiffDirectory.AddError($"Inline GeoTIFF key {keyId} must have count 1");
                    else
                        geoTiffDirectory.Set(keyId, valueOffset);
                    break;

                case ExifDirectoryBase.TagGeoTiffGeoKeys:
                    // SHORT parameters follow the complete key table, never its header or entries.
                    if (valueOffset < keyTableEnd)
                        geoTiffDirectory.AddError($"GeoTIFF key {keyId} SHORT values overlap the key directory header or entries");
                    else if (CheckBounds(geoKeys.Length))
                    {
                        var values = new ushort[valueCount];
                        Array.Copy(geoKeys, valueOffset, values, 0, valueCount);
                        geoTiffDirectory.Set(keyId, values);
                    }
                    break;

                case ExifDirectoryBase.TagGeoTiffGeoDoubleParams:
                    var doubleSource = sourceDirectory.GetObject(tiffTagLocation);
                    if (doubleSource is double[] doubles)
                    {
                        if (CheckBounds(doubles.Length))
                        {
                            var values = new double[valueCount];
                            Array.Copy(doubles, valueOffset, values, 0, valueCount);
                            geoTiffDirectory.Set(keyId, values);
                        }
                    }
                    else if (doubleSource is double singleDouble)
                    {
                        if (CheckBounds(1))
                            geoTiffDirectory.Set(keyId, new[] { singleDouble });
                    }
                    else
                        InvalidSource();
                    break;

                case ExifDirectoryBase.TagGeoTiffGeoAsciiParams:
                    if (sourceDirectory.GetObject(tiffTagLocation) is StringValue ascii)
                    {
                        if (CheckBounds(ascii.Bytes.Length))
                        {
                            var valid = true;
                            for (int j = valueOffset; j < valueOffset + valueCount; j++)
                            {
                                if (ascii.Bytes[j] == 0 || ascii.Bytes[j] > 127)
                                {
                                    valid = false;
                                    break;
                                }
                            }

                            if (!valid)
                            {
                                geoTiffDirectory.AddError($"GeoTIFF key {keyId} contains invalid ASCII parameters");
                                break;
                            }

                            var count = ascii.Bytes[valueOffset + valueCount - 1] == (byte)'|' ? valueCount - 1 : valueCount;
                            geoTiffDirectory.Set(keyId, Encoding.ASCII.GetString(ascii.Bytes, valueOffset, count));
                        }
                    }
                    else
                        InvalidSource();
                    break;

                default:
                    geoTiffDirectory.AddError($"GeoTIFF key {keyId} references unsupported TIFF tag {tiffTagLocation}");
                    break;
            }

            bool CheckBounds(int length)
            {
                if (valueOffset <= length && valueCount <= length - valueOffset)
                    return true;

                geoTiffDirectory.AddError($"GeoTIFF key {keyId} with offset {valueOffset} and count {valueCount} extends beyond length of source value ({length})");
                return false;
            }

            void InvalidSource()
            {
                geoTiffDirectory.AddError(sourceDirectory.ContainsTag(tiffTagLocation)
                    ? $"GeoTIFF key {keyId} references tag {tiffTagLocation} with an invalid type"
                    : $"GeoTIFF key {keyId} references missing tag {tiffTagLocation}");
            }
        }
    }

    public override bool TryCustomProcessFormat(int tagId, TiffDataFormatCode formatCode, ulong componentCount, out ulong byteCount)
    {
        if ((ushort)formatCode == 13u)
        {
            byteCount = 4L * componentCount;
            return true;
        }

        // an unknown (0) formatCode needs to be potentially handled later as a highly custom directory tag
        if (formatCode == 0)
        {
            byteCount = 0;
            return true;
        }

        byteCount = default;
        return false;
    }

    /// <exception cref="IOException"/>
    private bool ProcessMakernote(in TiffReaderContext context, int makernoteOffset)
    {
        Debug.Assert(makernoteOffset >= 0, "makernoteOffset >= 0");

        var cameraMake = Directories.OfType<ExifIfd0Directory>().FirstOrDefault()?.GetString(ExifDirectoryBase.TagMake);

        int headerSize = (int)Math.Min(14, context.Reader.Length - makernoteOffset);
        Span<byte> headerBytes = stackalloc byte[headerSize];
        context.Reader.GetBytes(makernoteOffset, headerBytes);

        string headerString = Encoding.ASCII.GetString(headerBytes);

        if (headerBytes.StartsWith("OLYMP\0"u8) ||
            headerBytes.StartsWith("EPSON"u8) ||
            headerBytes.StartsWith("AGFA"u8))
        {
            // Olympus Makernote
            // Epson and Agfa use Olympus makernote standard: http://www.ozhiker.com/electronics/pjmt/jpeg_info/
            PushDirectory(new OlympusMakernoteDirectory());
            TiffReader.ProcessIfd(this, context, ifdOffset: makernoteOffset + 8);
        }
        else if (headerBytes.StartsWith("OLYMPUS\0II"u8))
        {
            // Olympus Makernote (alternate)
            // Note that data is relative to the beginning of the makernote
            // http://exiv2.org/makernote.html
            PushDirectory(new OlympusMakernoteDirectory());
            TiffReader.ProcessIfd(this, context.WithShiftedBaseOffset(makernoteOffset), ifdOffset: 12);
        }
        else if (headerBytes.StartsWith("OM SYSTEM\0\0\0II"u8))
        {
            // Olympus Makernote (OM SYSTEM)
            // Note that data is relative to the beginning of the makernote
            // http://exiv2.org/makernote.html
            PushDirectory(new OlympusMakernoteDirectory());
            TiffReader.ProcessIfd(this, context.WithShiftedBaseOffset(makernoteOffset), ifdOffset: 16);
        }
        else if (cameraMake is not null && cameraMake.StartsWith("KONICA MINOLTA", StringComparison.OrdinalIgnoreCase))
        {
            // The IFD starts right at the makernote, with offsets relative to the TIFF header.
            PushDirectory(new MinoltaMakernoteDirectory());
            TiffReader.ProcessIfd(this, context, ifdOffset: makernoteOffset);
        }
        else if (cameraMake is not null && cameraMake.StartsWith("MINOLTA", StringComparison.OrdinalIgnoreCase))
        {
            // Cases seen with the model starting with MINOLTA in capitals seem to have a valid Olympus makernote
            // area that commences immediately.
            PushDirectory(new OlympusMakernoteDirectory());
            TiffReader.ProcessIfd(this, context, ifdOffset: makernoteOffset);
        }
        else if (cameraMake is not null && cameraMake.AsSpan().TrimStart().StartsWith("NIKON".AsSpan(), StringComparison.OrdinalIgnoreCase))
        {
            if (headerBytes.StartsWith("Nikon"u8))
            {
                switch (context.Reader.GetByte(makernoteOffset + 6))
                {
                    case 1:
                    {
                        /* There are two scenarios here:
                         * Type 1:                  **
                         * :0000: 4E 69 6B 6F 6E 00 01 00-05 00 02 00 02 00 06 00 Nikon...........
                         * :0010: 00 00 EC 02 00 00 03 00-03 00 01 00 00 00 06 00 ................
                         * Type 3:                  **
                         * :0000: 4E 69 6B 6F 6E 00 02 00-00 00 4D 4D 00 2A 00 00 Nikon....MM.*...
                         * :0010: 00 08 00 1E 00 01 00 07-00 00 00 04 30 32 30 30 ............0200
                         */
                        PushDirectory(new NikonType1MakernoteDirectory());
                        TiffReader.ProcessIfd(this, context, ifdOffset: makernoteOffset + 8);
                        break;
                    }
                    case 2:
                    {
                        PushDirectory(new NikonType2MakernoteDirectory());
                        TiffReader.ProcessIfd(this, context.WithShiftedBaseOffset(makernoteOffset + 10), ifdOffset: 8);
                        break;
                    }
                    default:
                    {
                        Error("Unsupported Nikon makernote data ignored.");
                        break;
                    }
                }
            }
            else
            {
                // The IFD begins with the first Makernote byte (no ASCII name).  This occurs with CoolPix 775, E990 and D1 models.
                PushDirectory(new NikonType2MakernoteDirectory());
                TiffReader.ProcessIfd(this, context, ifdOffset: makernoteOffset);
            }
        }
        else if (headerBytes.StartsWith("SONY CAM"u8) ||
                 headerBytes.StartsWith("SONY DSC"u8))
        {
            PushDirectory(new SonyType1MakernoteDirectory());
            TiffReader.ProcessIfd(this, context, makernoteOffset + 12);
        }
        // Do this check LAST after most other Sony checks
        else if (cameraMake is not null && cameraMake.StartsWith("SONY", StringComparison.Ordinal) &&
            (headerBytes[0] != 0x01 || headerBytes[1] != 0x00))
        {
            // The IFD begins with the first Makernote byte (no ASCII name). Used in SR2 and ARW images
            PushDirectory(new SonyType1MakernoteDirectory());
            TiffReader.ProcessIfd(this, context, ifdOffset: makernoteOffset);
        }
        else if (headerBytes.StartsWith("SEMC MS\0\0\0\0\0"u8))
        {
            // Force Motorola byte order for this directory
            // skip 12 byte header + 2 for "MM" + 6
            PushDirectory(new SonyType6MakernoteDirectory());
            TiffReader.ProcessIfd(this, context.WithByteOrder(isMotorolaByteOrder: true), ifdOffset: makernoteOffset + 20);
        }
        else if (headerBytes.StartsWith("SIGMA\0\0\0"u8) ||
                 headerBytes.StartsWith("FOVEON\0\0"u8))
        {
            PushDirectory(new SigmaMakernoteDirectory());
            TiffReader.ProcessIfd(this, context, ifdOffset: makernoteOffset + 10);
        }
        else if (headerBytes.StartsWith("KDK"u8))
        {
            var directory = new KodakMakernoteDirectory();
            Directories.Add(directory);
            ProcessKodakMakernote(directory, makernoteOffset, context.Reader.WithByteOrder(isMotorolaByteOrder: headerBytes.StartsWith("KDK INFO"u8)));
        }
        else if (cameraMake is not null && cameraMake.Equals("CANON", StringComparison.OrdinalIgnoreCase)) // Observed "Canon"
        {
            PushDirectory(new CanonMakernoteDirectory());
            TiffReader.ProcessIfd(this, context, ifdOffset: makernoteOffset);
        }
        else if (cameraMake is not null && cameraMake.StartsWith("CASIO", StringComparison.OrdinalIgnoreCase))
        {
            if (headerBytes.StartsWith("QVC\0\0\0"u8))
            {
                PushDirectory(new CasioType2MakernoteDirectory());
                TiffReader.ProcessIfd(this, context, ifdOffset: makernoteOffset + 6);
            }
            else
            {
                PushDirectory(new CasioType1MakernoteDirectory());
                TiffReader.ProcessIfd(this, context, ifdOffset: makernoteOffset);
            }
        }
        else if (headerBytes.StartsWith("MOT\0"u8) && GetMotorolaByteOrder(context.Reader, makernoteOffset) is { } motorolaIsMotorola)
        {
            // The IFD starts after an eight byte header and its byte order is not given. Offsets are relative to the start of the note.
            PushDirectory(new MotorolaMakernoteDirectory());
            TiffReader.ProcessIfd(this, context.WithByteOrder(motorolaIsMotorola).WithShiftedBaseOffset(makernoteOffset), ifdOffset: 8);
        }
        else if (IsKodak(cameraMake) && KodakType7MakernoteDirectory.TryRead(context.Reader, makernoteOffset) is { } kodakType7)
        {
            // A text note that starts with the serial number
            kodakType7.Parent = Directories.OfType<ExifSubIfdDirectory>().LastOrDefault();
            Directories.Add(kodakType7);
        }
        else if (headerBytes.StartsWith("FUJIFILM"u8) || string.Equals("FUJIFILM", cameraMake, StringComparison.OrdinalIgnoreCase))
        {
            // Note that this also applies to certain Leica cameras, such as the Digilux-4.3.
            // The 4 bytes after "FUJIFILM" in the makernote point to the start of the makernote
            // IFD, though the offset is relative to the start of the makernote, not the TIFF header
            var makernoteContext = context.WithShiftedBaseOffset(makernoteOffset).WithByteOrder(isMotorolaByteOrder: false);
            var ifdStart = makernoteContext.Reader.GetInt32(8);
            PushDirectory(new FujifilmMakernoteDirectory());
            TiffReader.ProcessIfd(this, makernoteContext, ifdStart);
        }
        else if (headerBytes.StartsWith("KYOCERA"u8))
        {
            // http://www.ozhiker.com/electronics/pjmt/jpeg_info/kyocera_mn.html
            PushDirectory(new KyoceraMakernoteDirectory());
            TiffReader.ProcessIfd(this, context, ifdOffset: makernoteOffset + 22);
        }
        else if (headerBytes.StartsWith("LEICA"u8))
        {
            // used by the X1/X2/X VARIO/T
            // (X1 starts with "LEICA\0\x01\0", Make is "LEICA CAMERA AG")
            // (X2 starts with "LEICA\0\x05\0", Make is "LEICA CAMERA AG")
            // (X VARIO starts with "LEICA\0\x04\0", Make is "LEICA CAMERA AG")
            // (T (Typ 701) starts with "LEICA\0\0x6", Make is "LEICA CAMERA AG")
            // (X (Typ 113) starts with "LEICA\0\0x7", Make is "LEICA CAMERA AG")

            if (headerBytes.StartsWith("LEICA\0\x1\0"u8) ||
                headerBytes.StartsWith("LEICA\0\x4\0"u8) ||
                headerBytes.StartsWith("LEICA\0\x5\0"u8) ||
                headerBytes.StartsWith("LEICA\0\x6\0"u8) ||
                headerBytes.StartsWith("LEICA\0\x7\0"u8))
            {
                PushDirectory(new LeicaType5MakernoteDirectory());
                TiffReader.ProcessIfd(this, context.WithShiftedBaseOffset(makernoteOffset), ifdOffset: 8);
            }
            else if (string.Equals("Leica Camera AG", cameraMake, StringComparison.Ordinal))
            {
                PushDirectory(new LeicaMakernoteDirectory());
                TiffReader.ProcessIfd(this, context.WithByteOrder(isMotorolaByteOrder: false), ifdOffset: makernoteOffset + 8);
            }
            else if (string.Equals("LEICA", cameraMake, StringComparison.Ordinal))
            {
                // Some Leica cameras use Panasonic makernote tags
                PushDirectory(new PanasonicMakernoteDirectory());
                TiffReader.ProcessIfd(this, context.WithByteOrder(isMotorolaByteOrder: false), ifdOffset: makernoteOffset + 8);
            }
            else
            {
                return false;
            }
        }
        else if (headerBytes.StartsWith("Panasonic\0\0\0"u8))
        {
            // NON-Standard TIFF IFD Data using Panasonic Tags. There is no Next-IFD pointer after the IFD
            // Offsets are relative to the start of the TIFF header at the beginning of the EXIF segment
            // more information here: http://www.ozhiker.com/electronics/pjmt/jpeg_info/panasonic_mn.html
            PushDirectory(new PanasonicMakernoteDirectory());
            TiffReader.ProcessIfd(this, context, ifdOffset: makernoteOffset + 12);
        }
        else if (headerBytes.StartsWith("PENTAX \0"u8) && headerBytes.Length >= 10 && TryGetPentaxByteOrder(headerBytes, 8) is { } pentaxIsMotorola)
        {
            // Used by cameras such as the Q, Optio S1, RS1500 and WG-1, whatever the make.
            // Offsets are relative to the start of the makernote.
            PushDirectory(new PentaxType2MakernoteDirectory { Make = GetMake(), Model = GetModel() });
            TiffReader.ProcessIfd(this, context.WithByteOrder(pentaxIsMotorola).WithShiftedBaseOffset(makernoteOffset), ifdOffset: 10);
        }
        else if (headerBytes.StartsWith("AOC\0"u8) && headerBytes.Length >= 6 && TryGetPentaxByteOrder(headerBytes, 4) is { } aocIsMotorola && !IsAsahiOptioRs())
        {
            // Most Pentax cameras (the *ist D and later, and Samsung cameras with a Pentax style note).
            // Offsets are relative to the start of the TIFF header.
            PushDirectory(new PentaxType2MakernoteDirectory { Make = GetMake(), Model = GetModel() });
            TiffReader.ProcessIfd(this, context.WithByteOrder(aocIsMotorola), ifdOffset: makernoteOffset + 6);
        }
        else if (headerBytes.StartsWith("AOC\0"u8))
        {
            // NON-Standard TIFF IFD Data using Casio Type 2 Tags
            // IFD has no Next-IFD pointer at end of IFD, and
            // Offsets are relative to the start of the current IFD tag, not the TIFF header
            // Observed for:
            // - Pentax ist D
            PushDirectory(new CasioType2MakernoteDirectory());
            TiffReader.ProcessIfd(this, context.WithShiftedBaseOffset(makernoteOffset), ifdOffset: 6);
        }
        else if (cameraMake is not null && (cameraMake.StartsWith("PENTAX", StringComparison.OrdinalIgnoreCase) || cameraMake.StartsWith("ASAHI", StringComparison.OrdinalIgnoreCase)))
        {
            // NON-Standard TIFF IFD Data using Pentax Tags
            // IFD has no Next-IFD pointer at end of IFD, and
            // Offsets are relative to the start of the current IFD tag, not the TIFF header
            // Observed for:
            // - PENTAX Optio 330
            // - PENTAX Optio 430
            PushDirectory(new PentaxMakernoteDirectory());
            TiffReader.ProcessIfd(this, context.WithShiftedBaseOffset(makernoteOffset), ifdOffset: 0);
        }
        /*
        else if (headerBytes.StartsWith("KC"u8) || headerBytes.StartsWith("MINOL"u8) || headerBytes.StartsWith("MLY"u8) || headerBytes.StartsWith("+M+M+M+M"u8))
        {
            // This Konica data is not understood.  Header identified in accordance with information at this site:
            // http://www.ozhiker.com/electronics/pjmt/jpeg_info/minolta_mn.html
            // TODO add support for minolta/konica cameras
            exifDirectory.addError("Unsupported Konica/Minolta data ignored.");
        }
        */
        else if (headerBytes.StartsWith("SANYO\x0\x1\x0"u8))
        {
            PushDirectory(new SanyoMakernoteDirectory());
            TiffReader.ProcessIfd(this, context.WithShiftedBaseOffset(makernoteOffset), ifdOffset: 8);
        }
        else if (cameraMake is not null && cameraMake.StartsWith("RICOH", StringComparison.OrdinalIgnoreCase))
        {
            if (headerBytes.StartsWith("Rv"u8) ||
                headerBytes.StartsWith("Rev"u8))
            {
                // This is a textual format, where the makernote bytes look like:
                //   Rv0103;Rg1C;Bg18;Ll0;Ld0;Aj0000;Bn0473800;Fp2E00:������������������������������
                //   Rv0103;Rg1C;Bg18;Ll0;Ld0;Aj0000;Bn0473800;Fp2D05:������������������������������
                //   Rv0207;Sf6C84;Rg76;Bg60;Gg42;Ll0;Ld0;Aj0004;Bn0B02900;Fp10B8;Md6700;Ln116900086D27;Sv263:0000000000000000000000��
                // This format is currently unsupported
                return false;
            }
            if (headerString.StartsWith("RICOH", StringComparison.OrdinalIgnoreCase))
            {
                PushDirectory(new RicohMakernoteDirectory());
                // Always in Motorola byte order
                TiffReader.ProcessIfd(this, context.WithByteOrder(isMotorolaByteOrder: true).WithShiftedBaseOffset(makernoteOffset), ifdOffset: 8);
            }
        }
        else if (headerBytes.StartsWith("Apple iOS\0"u8))
        {
            PushDirectory(new AppleMakernoteDirectory());
            // Always in Motorola byte order
            TiffReader.ProcessIfd(this, context.WithByteOrder(isMotorolaByteOrder: true).WithShiftedBaseOffset(makernoteOffset), ifdOffset: 14);
        }
        else if (headerString.StartsWith("RECONYXHF4K", StringComparison.OrdinalIgnoreCase))
        {
            var directory = new ReconyxHyperFire4KMakernoteDirectory();
            Directories.Add(directory);
            ProcessReconyxHyperFire4KMakernote(directory, context.Reader.WithShiftedBaseOffset(makernoteOffset));
        }
        else if (context.Reader.GetUInt16(makernoteOffset) == ReconyxHyperFireMakernoteDirectory.MakernoteVersion)
        {
            var directory = new ReconyxHyperFireMakernoteDirectory();
            Directories.Add(directory);
            ProcessReconyxHyperFireMakernote(directory, context.Reader.WithShiftedBaseOffset(makernoteOffset));
        }
        else if (headerString.StartsWith("RECONYXUF", StringComparison.OrdinalIgnoreCase))
        {
            var directory = new ReconyxUltraFireMakernoteDirectory();
            Directories.Add(directory);
            ProcessReconyxUltraFireMakernote(directory, context.Reader.WithShiftedBaseOffset(makernoteOffset));
        }
        else if (headerString.StartsWith("RECONYXH2", StringComparison.OrdinalIgnoreCase))
        {
            var directory = new ReconyxHyperFire2MakernoteDirectory();
            Directories.Add(directory);
            ProcessReconyxHyperFire2Makernote(directory, context.Reader.WithShiftedBaseOffset(makernoteOffset));
        }
        else if (string.Equals(cameraMake, "SAMSUNG", StringComparison.OrdinalIgnoreCase))
        {
            // Only handles Type2 notes correctly. Others aren't implemented, and it's complex to determine which ones to use
            var samsungDirectory = new SamsungType2MakernoteDirectory();
            PushDirectory(samsungDirectory);
            TiffReader.ProcessIfd(this, context, ifdOffset: makernoteOffset);
            FixSamsungSerialNumber(samsungDirectory, context.Reader, makernoteOffset);
        }
        else if (string.Equals(cameraMake, "DJI", StringComparison.Ordinal))
        {
            PushDirectory(new DjiMakernoteDirectory());
            TiffReader.ProcessIfd(this, context, ifdOffset: makernoteOffset);
        }
        else if (string.Equals(cameraMake, "FLIR Systems", StringComparison.Ordinal))
        {
            PushDirectory(new FlirMakernoteDirectory());
            TiffReader.ProcessIfd(this, context, ifdOffset: makernoteOffset);
        }
        else
        {
            // The makernote is not comprehended by this library.
            // If you are reading this and believe a particular camera's image should be processed, get in touch.
            return false;
        }

        return true;
    }

    /// <summary>
    /// Reads a Pentax style maker note ("PENTAX " or "SAMSUNG" with a byte order mark) that starts at <paramref name="offset"/>
    /// and whose offsets are relative to its start. Used for the DNGPrivateData tag and for the "hymn" chunk of Pentax AVI files.
    /// </summary>
    internal bool TryProcessPentaxDngPrivateData(in TiffReaderContext context, int offset, int byteCount)
    {
        if (byteCount < 18 || offset < 0 || offset > context.Reader.Length - byteCount)
            return false;

        Span<byte> header = stackalloc byte[10];
        context.Reader.GetBytes(offset, header);

        if (!(header.StartsWith("PENTAX \0"u8) || header.StartsWith("SAMSUNG\0"u8)) || TryGetPentaxByteOrder(header, 8) is not { } isMotorola)
            return false;

        // Offsets are relative to the start of the block, which is the same layout as the "PENTAX " maker note
        PushDirectory(new PentaxType2MakernoteDirectory { Make = GetMake(), Model = GetModel() });
        TiffReader.ProcessIfd(this, context.WithByteOrder(isMotorola).WithShiftedBaseOffset(offset), ifdOffset: 10);
        return true;
    }

    private const int KodakKdcTagId = 0xFE00;

    private static bool IsKodak(string? make) => make is not null && make.IndexOf("kodak", StringComparison.OrdinalIgnoreCase) >= 0;

    private string? GetMake() => Directories.OfType<ExifIfd0Directory>().FirstOrDefault()?.GetString(ExifDirectoryBase.TagMake);

    /// <summary>The number of faces that the Pentax maker note says were detected, from the face detection tag or the face information.</summary>
    private int GetPentaxFacesDetected()
    {
        // The face detection tag comes after the face information and wins
        if (CurrentDirectory is PentaxType2MakernoteDirectory makernote
            && makernote.GetInt32Array(PentaxType2MakernoteDirectory.TagFaceDetect) is { Length: 2 } faceDetect)
        {
            return faceDetect[1];
        }

        var faceInfo = Directories.OfType<PentaxFaceInfoDirectory>().LastOrDefault(d => d.Parent == CurrentDirectory);
        return faceInfo is not null && faceInfo.TryGetInt32(PentaxFaceInfoDirectory.TagFacesDetected, out var count) ? count : 0;
    }

    private string? GetModel() => Directories.OfType<ExifIfd0Directory>().FirstOrDefault()?.GetString(ExifDirectoryBase.TagModel);

    /// <summary>The byte order of a Motorola note, whose IFD count is a small number in the right byte order.</summary>
    private static bool? GetMotorolaByteOrder(IndexedReader reader, int makernoteOffset)
    {
        if (makernoteOffset + 10 > reader.Length)
            return null;

        foreach (var isMotorola in new[] { true, false })
        {
            if (reader.WithByteOrder(isMotorola).GetUInt16(makernoteOffset + 8) is > 0 and < 256)
                return isMotorola;
        }

        return null;
    }

    /// <summary>
    /// The Samsung compact cameras (EX2F, WB2000) have a note without header whose offsets are relative to the start of the note.
    /// If the serial number was not found with the usual offsets, look for it with relative ones.
    /// </summary>
    private static void FixSamsungSerialNumber(SamsungType2MakernoteDirectory directory, IndexedReader reader, int makernoteOffset)
    {
        static bool IsSerialNumber(string? value) => value is not null && Regex.IsMatch(value, "^[A-Za-z0-9_]{5}");

        if (IsSerialNumber(directory.GetString(SamsungType2MakernoteDirectory.TagSerialNumber)))
            return;

        try
        {
            var relative = reader.WithShiftedBaseOffset(makernoteOffset);
            var count = relative.GetUInt16(0);
            if (count == 0 || count > 500)
                return;

            for (var i = 0; i < count; i++)
            {
                var entry = 2 + i * 12;
                if (relative.GetUInt16(entry) != SamsungType2MakernoteDirectory.TagSerialNumber || relative.GetUInt16(entry + 2) != 2)
                    continue;

                var length = (int)Math.Min(relative.GetUInt32(entry + 4), 64);
                var data = length <= 4 ? relative.GetBytes(entry + 8, length) : relative.GetBytes((int)relative.GetUInt32(entry + 8), length);
                var end = Array.IndexOf(data, (byte)0);
                var serial = Encoding.ASCII.GetString(data, 0, end < 0 ? data.Length : end).Trim();

                if (IsSerialNumber(serial))
                    directory.Set(SamsungType2MakernoteDirectory.TagSerialNumber, new StringValue(Encoding.ASCII.GetBytes(serial), Encoding.ASCII));

                return;
            }
        }
        catch (IOException)
        {
            // Not a note with relative offsets
        }
    }

    /// <summary>The EOS 5D models store the internal serial number in the serial info array (tag 0x96) at offset 9.</summary>
    private void AddCanonInternalSerialNumber(CanonMakernoteDirectory directory)
    {
        const int SerialInfoLength = 16;
        const int SerialOffset = 9;

        var make = GetMake();
        var model = GetModel();

        if (make is null || model is null
            || make.IndexOf("Canon", StringComparison.OrdinalIgnoreCase) < 0
            || model.IndexOf("EOS 5D", StringComparison.Ordinal) < 0)
        {
            return;
        }

        var block = directory.GetObject(CanonMakernoteDirectory.TagSerialInfoArray) switch
        {
            byte[] bytes => bytes,
            StringValue text => text.Bytes,
            _ => null,
        };

        if (block is null || block.Length < SerialInfoLength)
            return;

        var end = Array.IndexOf(block, (byte)0, SerialOffset, SerialInfoLength - SerialOffset);
        var length = (end < 0 ? SerialInfoLength : end) - SerialOffset;
        var serial = Encoding.ASCII.GetString(block, SerialOffset, length);

        if (serial.Length >= 6 && serial.All(c => (c >= '0' && c <= '9') || (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || c == '_'))
            directory.Set(CanonMakernoteDirectory.TagInternalSerialNumber, serial);
    }

    private void AddSonyInternalSerialNumber(SonyType1MakernoteDirectory directory)
    {
        var make = GetMake();
        if (make is null || !make.StartsWith("SONY", StringComparison.OrdinalIgnoreCase))
            return;

        var block = directory.GetObject(Tag9050) switch
        {
            byte[] bytes => bytes,
            StringValue text => text.Bytes,
            _ => null,
        };

        if (SonyInternalSerial.Read(GetModel(), block) is { } serial)
            directory.Set(SonyType1MakernoteDirectory.TagInternalSerialNumber, serial);

        var block9400 = directory.GetObject(Tag9400) switch
        {
            byte[] bytes => bytes,
            StringValue text => text.Bytes,
            _ => null,
        };

        if (block9400 is not null && SonyTag9400Directory.FromBlock(block9400, GetModel()) is { } info)
        {
            info.Parent = directory;
            Directories.Add(info);
        }

        var panorama = directory.TryGetInt64(SonyType1MakernoteDirectory.TagPanorama, out var panoramaValue) && panoramaValue is 0x0101 or 0x01010000;
        // Blocks are read in tag order and share what they learn, such as the lens mount
        var state = new SonyState
        {
            Software = Directories.OfType<ExifIfd0Directory>().FirstOrDefault()?.GetString(ExifDirectoryBase.TagSoftware) ?? "",
        };

        foreach (var tag in SonyBinaryBlocks.Tags.OrderBy(t => t))
        {
            // The enciphered block 0x9400 has its own reader above
            if (tag == Tag9400 || !directory.ContainsTag(tag))
                continue;

            var bytes = directory.GetObject(tag) switch
            {
                byte[] array => array,
                StringValue text => text.Bytes,
                _ => null,
            };

            if (bytes is not null && SonyBinaryBlocks.Read(tag, bytes, GetModel(), state, panorama) is { } blockDirectory)
                AddSonyBlock(blockDirectory, directory);
        }
    }

    private void AddSonyBlock(SonyBinaryDirectory block, Directory parent)
    {
        // A block that only holds nested tables is left out
        if (block.Tags.Count != 0)
        {
            block.Parent = parent;
            Directories.Add(block);
            parent = block;
        }

        foreach (var child in block.Children)
            AddSonyBlock(child, parent);
    }

    private const int Tag9400 = 0x9400;
    private const int Tag9050 = 0x9050;

    private static bool? TryGetPentaxByteOrder(ReadOnlySpan<byte> header, int index)
    {
        if (header.Slice(index).StartsWith("II"u8))
            return false;
        if (header.Slice(index).StartsWith("MM"u8))
            return true;
        return null;
    }

    private bool IsAsahiOptioRs()
    {
        // The Optio 330RS and 430RS use a Casio style note that also starts with "AOC\0"
        var model = Directories.OfType<ExifIfd0Directory>().FirstOrDefault()?.GetString(ExifDirectoryBase.TagModel);
        return model is not null && Regex.IsMatch(model, @"^PENTAX Optio ?[34]30RS\s*$");
    }

    private static bool HandlePrintIM(Directory directory, int tagId)
    {
        if (tagId == ExifDirectoryBase.TagPrintImageMatchingInfo)
            return true;

        if (tagId == 0x0E00)
        {
            // It's tempting to say that every tag with ID 0x0E00 is a PIM tag, but we can't be 100% sure.
            // Limit this to a specific set of directories.
            if (directory is CasioType2MakernoteDirectory or
                KyoceraMakernoteDirectory or
                NikonType2MakernoteDirectory or
                OlympusMakernoteDirectory or
                PanasonicMakernoteDirectory or
                PentaxMakernoteDirectory or
                PentaxType2MakernoteDirectory or
                RicohMakernoteDirectory or
                SanyoMakernoteDirectory or
                SonyType1MakernoteDirectory)
                return true;
        }

        return false;
    }

    /// <summary>
    /// Process PrintIM IFD
    /// </summary>
    /// <remarks>
    /// Converted from Exiftool version 10.33 created by Phil Harvey
    /// http://www.sno.phy.queensu.ca/~phil/exiftool/
    /// lib\Image\ExifTool\PrintIM.pm
    /// </remarks>
    private static void ProcessPrintIM(PrintIMDirectory directory, int tagValueOffset, IndexedReader reader, int byteCount)
    {
        if (byteCount == 0)
        {
            directory.AddError("Empty PrintIM data");
            return;
        }

        if (byteCount <= 15)
        {
            directory.AddError("Bad PrintIM data");
            return;
        }

        var header = reader.GetString(tagValueOffset, 12, Encoding.UTF8);

        if (!header.StartsWith("PrintIM", StringComparison.Ordinal))
        {
            directory.AddError("Invalid PrintIM header");
            return;
        }

        var localReader = reader;
        // check size of PrintIM block
        var num = localReader.GetUInt16(tagValueOffset + 14);
        if (byteCount < 16 + num * 6)
        {
            // size is too big, maybe byte ordering is wrong
            localReader = reader.WithByteOrder(!reader.IsMotorolaByteOrder);
            num = localReader.GetUInt16(tagValueOffset + 14);
            if (byteCount < 16 + num * 6)
            {
                directory.AddError("Bad PrintIM size");
                return;
            }
        }

        directory.Set(PrintIMDirectory.TagPrintImVersion, header.Substring(8, 4));

        for (var n = 0; n < num; n++)
        {
            var pos = tagValueOffset + 16 + n * 6;
            var tag = localReader.GetUInt16(pos);
            var val = localReader.GetUInt32(pos + 2);

            directory.Set(tag, val);
        }
    }

    private static void ProcessKodakMakernote(KodakMakernoteDirectory directory, int tagValueOffset, IndexedReader reader)
    {
        // Kodak's makernote is not in IFD format. It has values at fixed offsets.
        var dataOffset = tagValueOffset + 8;
        try
        {
#pragma warning disable format
            directory.Set(KodakMakernoteDirectory.TagKodakModel,           reader.GetString(dataOffset, 8, Encoding.UTF8));
            directory.Set(KodakMakernoteDirectory.TagQuality,              reader.GetByte(dataOffset + 9));
            directory.Set(KodakMakernoteDirectory.TagBurstMode,            reader.GetByte(dataOffset + 10));
            directory.Set(KodakMakernoteDirectory.TagImageWidth,           reader.GetUInt16(dataOffset + 12));
            directory.Set(KodakMakernoteDirectory.TagImageHeight,          reader.GetUInt16(dataOffset + 14));
            directory.Set(KodakMakernoteDirectory.TagYearCreated,          reader.GetUInt16(dataOffset + 16));
            directory.Set(KodakMakernoteDirectory.TagMonthDayCreated,      reader.GetBytes(dataOffset + 18, 2));
            directory.Set(KodakMakernoteDirectory.TagTimeCreated,          reader.GetBytes(dataOffset + 20, 4));
            directory.Set(KodakMakernoteDirectory.TagBurstMode2,           reader.GetUInt16(dataOffset + 24));
            directory.Set(KodakMakernoteDirectory.TagShutterMode,          reader.GetByte(dataOffset + 27));
            directory.Set(KodakMakernoteDirectory.TagMeteringMode,         reader.GetByte(dataOffset + 28));
            directory.Set(KodakMakernoteDirectory.TagSequenceNumber,       reader.GetByte(dataOffset + 29));
            directory.Set(KodakMakernoteDirectory.TagFNumber,              reader.GetUInt16(dataOffset + 30));
            directory.Set(KodakMakernoteDirectory.TagExposureTime,         reader.GetUInt32(dataOffset + 32));
            directory.Set(KodakMakernoteDirectory.TagExposureCompensation, reader.GetInt16(dataOffset + 36));
            directory.Set(KodakMakernoteDirectory.TagFocusMode,            reader.GetByte(dataOffset + 56));
            directory.Set(KodakMakernoteDirectory.TagWhiteBalance,         reader.GetByte(dataOffset + 64));
            directory.Set(KodakMakernoteDirectory.TagFlashMode,            reader.GetByte(dataOffset + 92));
            directory.Set(KodakMakernoteDirectory.TagFlashFired,           reader.GetByte(dataOffset + 93));
            directory.Set(KodakMakernoteDirectory.TagIsoSetting,           reader.GetUInt16(dataOffset + 94));
            directory.Set(KodakMakernoteDirectory.TagIso,                  reader.GetUInt16(dataOffset + 96));
            directory.Set(KodakMakernoteDirectory.TagTotalZoom,            reader.GetUInt16(dataOffset + 98));
            directory.Set(KodakMakernoteDirectory.TagDateTimeStamp,        reader.GetUInt16(dataOffset + 100));
            directory.Set(KodakMakernoteDirectory.TagColorMode,            reader.GetUInt16(dataOffset + 102));
            directory.Set(KodakMakernoteDirectory.TagDigitalZoom,          reader.GetUInt16(dataOffset + 104));
            directory.Set(KodakMakernoteDirectory.TagSharpness,            reader.GetSByte(dataOffset + 107));
#pragma warning restore format
        }
        catch (IOException ex)
        {
            directory.AddError("Error processing Kodak makernote data: " + ex.Message);
        }
    }

    private static void ProcessReconyxHyperFireMakernote(ReconyxHyperFireMakernoteDirectory directory, IndexedReader reader)
    {
        directory.Set(ReconyxHyperFireMakernoteDirectory.TagMakernoteVersion, reader.GetUInt16(0));

        // revision and build are reversed from .NET ordering
        ushort major = reader.GetUInt16(ReconyxHyperFireMakernoteDirectory.TagFirmwareVersion);
        ushort minor = reader.GetUInt16(ReconyxHyperFireMakernoteDirectory.TagFirmwareVersion + 2);
        ushort revision = reader.GetUInt16(ReconyxHyperFireMakernoteDirectory.TagFirmwareVersion + 4);
        string buildYear = reader.GetUInt16(ReconyxHyperFireMakernoteDirectory.TagFirmwareVersion + 6).ToString("x4");
        string buildDate = reader.GetUInt16(ReconyxHyperFireMakernoteDirectory.TagFirmwareVersion + 8).ToString("x4");
        string buildYearAndDate = buildYear + buildDate;
        if (int.TryParse(buildYear + buildDate, out int build))
        {
            directory.Set(ReconyxHyperFireMakernoteDirectory.TagFirmwareVersion, new Version(major, minor, revision, build));
        }
        else
        {
            directory.Set(ReconyxHyperFireMakernoteDirectory.TagFirmwareVersion, new Version(major, minor, revision));
            directory.AddError("Error processing Reconyx HyperFire makernote data: build '" + buildYearAndDate + "' is not in the expected format and will be omitted from Firmware Version.");
        }

        directory.Set(ReconyxHyperFireMakernoteDirectory.TagTriggerMode, new string((char)reader.GetUInt16(ReconyxHyperFireMakernoteDirectory.TagTriggerMode), 1));
        directory.Set(ReconyxHyperFireMakernoteDirectory.TagSequence,
                      new[]
                      {
                          reader.GetUInt16(ReconyxHyperFireMakernoteDirectory.TagSequence),
                          reader.GetUInt16(ReconyxHyperFireMakernoteDirectory.TagSequence + 2)
                      });

        uint eventNumberHigh = reader.GetUInt16(ReconyxHyperFireMakernoteDirectory.TagEventNumber);
        uint eventNumberLow = reader.GetUInt16(ReconyxHyperFireMakernoteDirectory.TagEventNumber + 2);
        directory.Set(ReconyxHyperFireMakernoteDirectory.TagEventNumber, (eventNumberHigh << 16) + eventNumberLow);

        ushort seconds = reader.GetUInt16(ReconyxHyperFireMakernoteDirectory.TagDateTimeOriginal);
        ushort minutes = reader.GetUInt16(ReconyxHyperFireMakernoteDirectory.TagDateTimeOriginal + 2);
        ushort hour = reader.GetUInt16(ReconyxHyperFireMakernoteDirectory.TagDateTimeOriginal + 4);
        ushort month = reader.GetUInt16(ReconyxHyperFireMakernoteDirectory.TagDateTimeOriginal + 6);
        ushort day = reader.GetUInt16(ReconyxHyperFireMakernoteDirectory.TagDateTimeOriginal + 8);
        ushort year = reader.GetUInt16(ReconyxHyperFireMakernoteDirectory.TagDateTimeOriginal + 10);
        if (seconds < 60 &&
            minutes < 60 &&
            hour < 24 &&
            month is >= 1 and < 13 &&
            day is >= 1 and < 32 &&
            year >= DateTime.MinValue.Year && year <= DateTime.MaxValue.Year)
        {
            directory.Set(ReconyxHyperFireMakernoteDirectory.TagDateTimeOriginal, new DateTime(year, month, day, hour, minutes, seconds, DateTimeKind.Unspecified));
        }
        else
        {
            directory.AddError("Error processing Reconyx HyperFire makernote data: Date/Time Original " + year + "-" + month + "-" + day + " " + hour + ":" + minutes + ":" + seconds + " is not a valid date/time.");
        }

        directory.Set(ReconyxHyperFireMakernoteDirectory.TagMoonPhase, reader.GetUInt16(ReconyxHyperFireMakernoteDirectory.TagMoonPhase));
        directory.Set(ReconyxHyperFireMakernoteDirectory.TagAmbientTemperatureFahrenheit, reader.GetInt16(ReconyxHyperFireMakernoteDirectory.TagAmbientTemperatureFahrenheit));
        directory.Set(ReconyxHyperFireMakernoteDirectory.TagAmbientTemperature, reader.GetInt16(ReconyxHyperFireMakernoteDirectory.TagAmbientTemperature));
        directory.Set(ReconyxHyperFireMakernoteDirectory.TagSerialNumber, reader.GetString(ReconyxHyperFireMakernoteDirectory.TagSerialNumber, 28, Encoding.Unicode));
        // two unread bytes: the serial number's terminating null

        directory.Set(ReconyxHyperFireMakernoteDirectory.TagContrast, reader.GetUInt16(ReconyxHyperFireMakernoteDirectory.TagContrast));
        directory.Set(ReconyxHyperFireMakernoteDirectory.TagBrightness, reader.GetUInt16(ReconyxHyperFireMakernoteDirectory.TagBrightness));
        directory.Set(ReconyxHyperFireMakernoteDirectory.TagSharpness, reader.GetUInt16(ReconyxHyperFireMakernoteDirectory.TagSharpness));
        directory.Set(ReconyxHyperFireMakernoteDirectory.TagSaturation, reader.GetUInt16(ReconyxHyperFireMakernoteDirectory.TagSaturation));
        directory.Set(ReconyxHyperFireMakernoteDirectory.TagInfraredIlluminator, reader.GetUInt16(ReconyxHyperFireMakernoteDirectory.TagInfraredIlluminator));
        directory.Set(ReconyxHyperFireMakernoteDirectory.TagMotionSensitivity, reader.GetUInt16(ReconyxHyperFireMakernoteDirectory.TagMotionSensitivity));
        directory.Set(ReconyxHyperFireMakernoteDirectory.TagBatteryVoltage, reader.GetUInt16(ReconyxHyperFireMakernoteDirectory.TagBatteryVoltage) / 1000.0);
        directory.Set(ReconyxHyperFireMakernoteDirectory.TagUserLabel, reader.GetNullTerminatedString(ReconyxHyperFireMakernoteDirectory.TagUserLabel, 44));
    }

    private static void ProcessReconyxUltraFireMakernote(ReconyxUltraFireMakernoteDirectory directory, IndexedReader reader)
    {
        directory.Set(ReconyxUltraFireMakernoteDirectory.TagLabel, reader.GetString(0, 9, Encoding.UTF8));
        uint makernoteId = ByteConvert.FromBigEndianToNative(reader.GetUInt32(ReconyxUltraFireMakernoteDirectory.TagMakernoteId));
        directory.Set(ReconyxUltraFireMakernoteDirectory.TagMakernoteId, makernoteId);
        if (makernoteId != ReconyxUltraFireMakernoteDirectory.MakernoteId)
        {
            directory.AddError("Error processing Reconyx UltraFire makernote data: unknown Makernote ID 0x" + makernoteId.ToString("x8"));
            return;
        }
        directory.Set(ReconyxUltraFireMakernoteDirectory.TagMakernoteSize, ByteConvert.FromBigEndianToNative(reader.GetUInt32(ReconyxUltraFireMakernoteDirectory.TagMakernoteSize)));
        uint makernotePublicId = ByteConvert.FromBigEndianToNative(reader.GetUInt32(ReconyxUltraFireMakernoteDirectory.TagMakernotePublicId));
        directory.Set(ReconyxUltraFireMakernoteDirectory.TagMakernotePublicId, makernotePublicId);
        if (makernotePublicId != ReconyxUltraFireMakernoteDirectory.MakernotePublicId)
        {
            directory.AddError("Error processing Reconyx UltraFire makernote data: unknown Makernote Public ID 0x" + makernotePublicId.ToString("x8"));
            return;
        }
        directory.Set(ReconyxUltraFireMakernoteDirectory.TagMakernotePublicSize, ByteConvert.FromBigEndianToNative(reader.GetUInt16(ReconyxUltraFireMakernoteDirectory.TagMakernotePublicSize)));

        directory.Set(ReconyxUltraFireMakernoteDirectory.TagCameraVersion, ProcessReconyxUltraFireVersion(ReconyxUltraFireMakernoteDirectory.TagCameraVersion, reader));
        directory.Set(ReconyxUltraFireMakernoteDirectory.TagUibVersion, ProcessReconyxUltraFireVersion(ReconyxUltraFireMakernoteDirectory.TagUibVersion, reader));
        directory.Set(ReconyxUltraFireMakernoteDirectory.TagBtlVersion, ProcessReconyxUltraFireVersion(ReconyxUltraFireMakernoteDirectory.TagBtlVersion, reader));
        directory.Set(ReconyxUltraFireMakernoteDirectory.TagPexVersion, ProcessReconyxUltraFireVersion(ReconyxUltraFireMakernoteDirectory.TagPexVersion, reader));

        directory.Set(ReconyxUltraFireMakernoteDirectory.TagEventType, reader.GetString(ReconyxUltraFireMakernoteDirectory.TagEventType, 1, Encoding.UTF8));
        directory.Set(ReconyxUltraFireMakernoteDirectory.TagSequence,
                      new[]
                      {
                          reader.GetByte(ReconyxUltraFireMakernoteDirectory.TagSequence),
                          reader.GetByte(ReconyxUltraFireMakernoteDirectory.TagSequence + 1)
                      });
        directory.Set(ReconyxUltraFireMakernoteDirectory.TagEventNumber, ByteConvert.FromBigEndianToNative(reader.GetUInt32(ReconyxUltraFireMakernoteDirectory.TagEventNumber)));

        byte seconds = reader.GetByte(ReconyxUltraFireMakernoteDirectory.TagDateTimeOriginal);
        byte minutes = reader.GetByte(ReconyxUltraFireMakernoteDirectory.TagDateTimeOriginal + 1);
        byte hour = reader.GetByte(ReconyxUltraFireMakernoteDirectory.TagDateTimeOriginal + 2);
        byte day = reader.GetByte(ReconyxUltraFireMakernoteDirectory.TagDateTimeOriginal + 3);
        byte month = reader.GetByte(ReconyxUltraFireMakernoteDirectory.TagDateTimeOriginal + 4);
        ushort year = ByteConvert.FromBigEndianToNative(reader.GetUInt16(ReconyxUltraFireMakernoteDirectory.TagDateTimeOriginal + 5));
        if (seconds < 60 &&
            minutes < 60 &&
            hour < 24 &&
            month is >= 1 and < 13 &&
            day is >= 1 and < 32 &&
            year >= DateTime.MinValue.Year && year <= DateTime.MaxValue.Year)
        {
            directory.Set(ReconyxUltraFireMakernoteDirectory.TagDateTimeOriginal, new DateTime(year, month, day, hour, minutes, seconds, DateTimeKind.Unspecified));
        }
        else
        {
            directory.AddError("Error processing Reconyx UltraFire makernote data: Date/Time Original " + year + "-" + month + "-" + day + " " + hour + ":" + minutes + ":" + seconds + " is not a valid date/time.");
        }
        directory.Set(ReconyxUltraFireMakernoteDirectory.TagDayOfWeek, reader.GetByte(ReconyxUltraFireMakernoteDirectory.TagDayOfWeek));

        directory.Set(ReconyxUltraFireMakernoteDirectory.TagMoonPhase, reader.GetByte(ReconyxUltraFireMakernoteDirectory.TagMoonPhase));
        directory.Set(ReconyxUltraFireMakernoteDirectory.TagAmbientTemperatureFahrenheit, ByteConvert.FromBigEndianToNative(reader.GetInt16(ReconyxUltraFireMakernoteDirectory.TagAmbientTemperatureFahrenheit)));
        directory.Set(ReconyxUltraFireMakernoteDirectory.TagAmbientTemperature, ByteConvert.FromBigEndianToNative(reader.GetInt16(ReconyxUltraFireMakernoteDirectory.TagAmbientTemperature)));

        directory.Set(ReconyxUltraFireMakernoteDirectory.TagFlash, reader.GetByte(ReconyxUltraFireMakernoteDirectory.TagFlash));
        directory.Set(ReconyxUltraFireMakernoteDirectory.TagBatteryVoltage, ByteConvert.FromBigEndianToNative(reader.GetUInt16(ReconyxUltraFireMakernoteDirectory.TagBatteryVoltage)) / 1000.0);
        directory.Set(ReconyxUltraFireMakernoteDirectory.TagSerialNumber, reader.GetString(ReconyxUltraFireMakernoteDirectory.TagSerialNumber, 14, Encoding.UTF8));
        // unread byte: the serial number's terminating null
        directory.Set(ReconyxUltraFireMakernoteDirectory.TagUserLabel, reader.GetNullTerminatedString(ReconyxUltraFireMakernoteDirectory.TagUserLabel, 20, Encoding.UTF8));
    }

    private static string ProcessReconyxUltraFireVersion(int versionOffset, IndexedReader reader)
    {
        string major = reader.GetByte(versionOffset).ToString();
        string minor = reader.GetByte(versionOffset + 1).ToString();
        string year = ByteConvert.FromBigEndianToNative(reader.GetUInt16(versionOffset + 2)).ToString("x4");
        string month = reader.GetByte(versionOffset + 4).ToString("x2");
        string day = reader.GetByte(versionOffset + 5).ToString("x2");
        string revision = reader.GetString(versionOffset + 6, 1, Encoding.UTF8);
        return major + "." + minor + "." + year + "." + month + "." + day + revision;
    }

    private static void ProcessReconyxHyperFire2Makernote(ReconyxHyperFire2MakernoteDirectory directory, IndexedReader reader)
    {
        directory.Set(ReconyxHyperFire2MakernoteDirectory.TagFileNumber, reader.GetUInt16(ReconyxHyperFire2MakernoteDirectory.TagFileNumber));
        directory.Set(ReconyxHyperFire2MakernoteDirectory.TagDirectoryNumber, reader.GetUInt16(ReconyxHyperFire2MakernoteDirectory.TagDirectoryNumber));

        ushort major = reader.GetUInt16(ReconyxHyperFire2MakernoteDirectory.TagFirmwareVersion);
        ushort minor = reader.GetUInt16(ReconyxHyperFire2MakernoteDirectory.TagFirmwareVersion + 2);
        ushort revision = reader.GetUInt16(ReconyxHyperFire2MakernoteDirectory.TagFirmwareVersion + 4);
        directory.Set(ReconyxHyperFire2MakernoteDirectory.TagFirmwareVersion, new Version(major, minor, revision));

        ushort year = reader.GetUInt16(ReconyxHyperFire2MakernoteDirectory.TagFirmwareDate);
        ushort other = reader.GetUInt16(ReconyxHyperFire2MakernoteDirectory.TagFirmwareDate + 2);
        directory.Set(ReconyxHyperFire2MakernoteDirectory.TagFirmwareDate, new DateTime(int.Parse(year.ToString("x4")), int.Parse((other >> 8).ToString("x2")), int.Parse((other & 0xFF).ToString("x2"))));

        directory.Set(ReconyxHyperFire2MakernoteDirectory.TagTriggerMode,
            reader.GetNullTerminatedString(ReconyxHyperFire2MakernoteDirectory.TagTriggerMode, 2));
        directory.Set(ReconyxHyperFire2MakernoteDirectory.TagSequence,
            new[]
            {
                reader.GetUInt16(ReconyxHyperFire2MakernoteDirectory.TagSequence),
                reader.GetUInt16(ReconyxHyperFire2MakernoteDirectory.TagSequence + 2)
            });

        ushort eventNumberHigh = reader.GetUInt16(ReconyxHyperFire2MakernoteDirectory.TagEventNumber);
        ushort eventNumberLow = reader.GetUInt16(ReconyxHyperFire2MakernoteDirectory.TagEventNumber + 2);
        directory.Set(ReconyxHyperFire2MakernoteDirectory.TagEventNumber, (eventNumberHigh << 16) + eventNumberLow);

        ushort seconds = reader.GetUInt16(ReconyxHyperFire2MakernoteDirectory.TagDateTimeOriginal);
        ushort minutes = reader.GetUInt16(ReconyxHyperFire2MakernoteDirectory.TagDateTimeOriginal + 2);
        ushort hour = reader.GetUInt16(ReconyxHyperFire2MakernoteDirectory.TagDateTimeOriginal + 4);
        ushort month = reader.GetUInt16(ReconyxHyperFire2MakernoteDirectory.TagDateTimeOriginal + 6);
        ushort day = reader.GetUInt16(ReconyxHyperFire2MakernoteDirectory.TagDateTimeOriginal + 8);
        year = reader.GetUInt16(ReconyxHyperFire2MakernoteDirectory.TagDateTimeOriginal + 10);
        if (seconds < 60 &&
            minutes < 60 &&
            hour < 24 &&
            month is >= 1 and < 13 &&
            day is >= 1 and < 32 &&
            year >= DateTime.MinValue.Year && year <= DateTime.MaxValue.Year)
        {
            directory.Set(ReconyxHyperFire2MakernoteDirectory.TagDateTimeOriginal, new DateTime(year, month, day, hour, minutes, seconds, DateTimeKind.Unspecified));
        }
        else
        {
            directory.AddError("Error processing Reconyx HyperFire 2 makernote data: Date/Time Original " + year + "-" + month + "-" + day + " " + hour + ":" + minutes + ":" + seconds + " is not a valid date/time.");
        }
        directory.Set(ReconyxHyperFire2MakernoteDirectory.TagDayOfWeek, reader.GetUInt16(ReconyxHyperFire2MakernoteDirectory.TagDayOfWeek));

        directory.Set(ReconyxHyperFire2MakernoteDirectory.TagMoonPhase, reader.GetUInt16(ReconyxHyperFire2MakernoteDirectory.TagMoonPhase));
        directory.Set(ReconyxHyperFire2MakernoteDirectory.TagAmbientTemperatureFahrenheit, reader.GetInt16(ReconyxHyperFire2MakernoteDirectory.TagAmbientTemperatureFahrenheit));
        directory.Set(ReconyxHyperFire2MakernoteDirectory.TagAmbientTemperatureCelcius, reader.GetInt16(ReconyxHyperFire2MakernoteDirectory.TagAmbientTemperatureCelcius));

        directory.Set(ReconyxHyperFire2MakernoteDirectory.TagContrast, reader.GetUInt16(ReconyxHyperFire2MakernoteDirectory.TagContrast));
        directory.Set(ReconyxHyperFire2MakernoteDirectory.TagBrightness, reader.GetUInt16(ReconyxHyperFire2MakernoteDirectory.TagBrightness));
        directory.Set(ReconyxHyperFire2MakernoteDirectory.TagSharpness, reader.GetUInt16(ReconyxHyperFire2MakernoteDirectory.TagSharpness));
        directory.Set(ReconyxHyperFire2MakernoteDirectory.TagSaturation, reader.GetUInt16(ReconyxHyperFire2MakernoteDirectory.TagSaturation));
        directory.Set(ReconyxHyperFire2MakernoteDirectory.TagFlash, reader.GetUInt16(ReconyxHyperFire2MakernoteDirectory.TagFlash));
        directory.Set(ReconyxHyperFire2MakernoteDirectory.TagAmbientInfrared, reader.GetUInt16(ReconyxHyperFire2MakernoteDirectory.TagAmbientInfrared));
        directory.Set(ReconyxHyperFire2MakernoteDirectory.TagAmbientLight, reader.GetUInt16(ReconyxHyperFire2MakernoteDirectory.TagAmbientLight));
        directory.Set(ReconyxHyperFire2MakernoteDirectory.TagMotionSensitivity, reader.GetUInt16(ReconyxHyperFire2MakernoteDirectory.TagMotionSensitivity));
        directory.Set(ReconyxHyperFire2MakernoteDirectory.TagBatteryVoltage, reader.GetUInt16(ReconyxHyperFire2MakernoteDirectory.TagBatteryVoltage) / 1000.0);
        directory.Set(ReconyxHyperFire2MakernoteDirectory.TagBatteryVoltageAvg, reader.GetUInt16(ReconyxHyperFire2MakernoteDirectory.TagBatteryVoltageAvg) / 1000.0);
        directory.Set(ReconyxHyperFire2MakernoteDirectory.TagBatteryType, reader.GetUInt16(ReconyxHyperFire2MakernoteDirectory.TagBatteryType));
        directory.Set(ReconyxHyperFire2MakernoteDirectory.TagUserLabel, reader.GetNullTerminatedString(ReconyxHyperFire2MakernoteDirectory.TagUserLabel, 22));
        // two unread bytes: terminating null of unicode string
        directory.Set(ReconyxHyperFire2MakernoteDirectory.TagSerialNumber, reader.GetString(ReconyxHyperFire2MakernoteDirectory.TagSerialNumber, 28, Encoding.Unicode));
    }

    private static void ProcessReconyxHyperFire4KMakernote(ReconyxHyperFire4KMakernoteDirectory directory, IndexedReader reader)
    {
        try
        {
            // Read the identifier string
            directory.Set(ReconyxHyperFire4KMakernoteDirectory.TagMakernoteIdentifier,
                reader.GetNullTerminatedString(ReconyxHyperFire4KMakernoteDirectory.TagMakernoteIdentifier, 12));

            // Read aggregate makernote structure information
            directory.Set(ReconyxHyperFire4KMakernoteDirectory.TagAggregateMakernoteVersion,
                reader.GetUInt32(ReconyxHyperFire4KMakernoteDirectory.TagAggregateMakernoteVersion));
            directory.Set(ReconyxHyperFire4KMakernoteDirectory.TagAggregateMakernoteSize,
                reader.GetUInt32(ReconyxHyperFire4KMakernoteDirectory.TagAggregateMakernoteSize));
            directory.Set(ReconyxHyperFire4KMakernoteDirectory.TagMakernoteInfoVersion,
                reader.GetUInt32(ReconyxHyperFire4KMakernoteDirectory.TagMakernoteInfoVersion));
            directory.Set(ReconyxHyperFire4KMakernoteDirectory.TagMakernoteInfoSize,
                reader.GetUInt16(ReconyxHyperFire4KMakernoteDirectory.TagMakernoteInfoSize));

            // Read camera firmware information
            byte cameraFirmwareMajor = reader.GetByte(ReconyxHyperFire4KMakernoteDirectory.TagCameraFirmwareMajor);
            byte cameraFirmwareMinor = reader.GetByte(ReconyxHyperFire4KMakernoteDirectory.TagCameraFirmwareMinor);
            ushort cameraFirmwareBuildYear = reader.GetUInt16(ReconyxHyperFire4KMakernoteDirectory.TagCameraFirmwareBuildYear);
            byte cameraFirmwareBuildMonth = reader.GetByte(ReconyxHyperFire4KMakernoteDirectory.TagCameraFirmwareBuildMonth);
            byte cameraFirmwareBuildDay = reader.GetByte(ReconyxHyperFire4KMakernoteDirectory.TagCameraFirmwareBuildDay);
            byte cameraFirmwareRevision = reader.GetByte(ReconyxHyperFire4KMakernoteDirectory.TagCameraFirmwareRevision);

            directory.Set(ReconyxHyperFire4KMakernoteDirectory.TagCameraFirmwareMajor, cameraFirmwareMajor);
            directory.Set(ReconyxHyperFire4KMakernoteDirectory.TagCameraFirmwareMinor, cameraFirmwareMinor);
            directory.Set(ReconyxHyperFire4KMakernoteDirectory.TagCameraFirmwareBuildYear, cameraFirmwareBuildYear);
            directory.Set(ReconyxHyperFire4KMakernoteDirectory.TagCameraFirmwareBuildMonth, cameraFirmwareBuildMonth);
            directory.Set(ReconyxHyperFire4KMakernoteDirectory.TagCameraFirmwareBuildDay, cameraFirmwareBuildDay);
            directory.Set(ReconyxHyperFire4KMakernoteDirectory.TagCameraFirmwareRevision, cameraFirmwareRevision);

            // Read UIB firmware information
            byte uibFirmwareMajor = reader.GetByte(ReconyxHyperFire4KMakernoteDirectory.TagUibFirmwareMajor);
            byte uibFirmwareMinor = reader.GetByte(ReconyxHyperFire4KMakernoteDirectory.TagUibFirmwareMinor);
            ushort uibFirmwareBuildYear = reader.GetUInt16(ReconyxHyperFire4KMakernoteDirectory.TagUibFirmwareBuildYear);
            byte uibFirmwareBuildMonth = reader.GetByte(ReconyxHyperFire4KMakernoteDirectory.TagUibFirmwareBuildMonth);
            byte uibFirmwareBuildDay = reader.GetByte(ReconyxHyperFire4KMakernoteDirectory.TagUibFirmwareBuildDay);
            byte uibFirmwareRevision = reader.GetByte(ReconyxHyperFire4KMakernoteDirectory.TagUibFirmwareRevision);

            directory.Set(ReconyxHyperFire4KMakernoteDirectory.TagUibFirmwareMajor, uibFirmwareMajor);
            directory.Set(ReconyxHyperFire4KMakernoteDirectory.TagUibFirmwareMinor, uibFirmwareMinor);
            directory.Set(ReconyxHyperFire4KMakernoteDirectory.TagUibFirmwareBuildYear, uibFirmwareBuildYear);
            directory.Set(ReconyxHyperFire4KMakernoteDirectory.TagUibFirmwareBuildMonth, uibFirmwareBuildMonth);
            directory.Set(ReconyxHyperFire4KMakernoteDirectory.TagUibFirmwareBuildDay, uibFirmwareBuildDay);
            directory.Set(ReconyxHyperFire4KMakernoteDirectory.TagUibFirmwareRevision, uibFirmwareRevision);

            // Read event information
            directory.Set(ReconyxHyperFire4KMakernoteDirectory.TagEventType,
                reader.GetByte(ReconyxHyperFire4KMakernoteDirectory.TagEventType));
            directory.Set(ReconyxHyperFire4KMakernoteDirectory.TagEventSequenceNumber,
                reader.GetByte(ReconyxHyperFire4KMakernoteDirectory.TagEventSequenceNumber));
            directory.Set(ReconyxHyperFire4KMakernoteDirectory.TagMaxEventSequenceNumber,
                reader.GetByte(ReconyxHyperFire4KMakernoteDirectory.TagMaxEventSequenceNumber));
            directory.Set(ReconyxHyperFire4KMakernoteDirectory.TagEventNumber,
                reader.GetUInt32(ReconyxHyperFire4KMakernoteDirectory.TagEventNumber));

            // Read timestamp information
            byte timeSeconds = reader.GetByte(ReconyxHyperFire4KMakernoteDirectory.TagTimeSeconds);
            byte timeMinutes = reader.GetByte(ReconyxHyperFire4KMakernoteDirectory.TagTimeMinutes);
            byte timeHours = reader.GetByte(ReconyxHyperFire4KMakernoteDirectory.TagTimeHours);
            byte dateDay = reader.GetByte(ReconyxHyperFire4KMakernoteDirectory.TagDateDay);
            byte dateMonth = reader.GetByte(ReconyxHyperFire4KMakernoteDirectory.TagDateMonth);
            ushort dateYear = reader.GetUInt16(ReconyxHyperFire4KMakernoteDirectory.TagDateYear);
            byte dateDayOfWeek = reader.GetByte(ReconyxHyperFire4KMakernoteDirectory.TagDateDayOfWeek);

            directory.Set(ReconyxHyperFire4KMakernoteDirectory.TagTimeSeconds, timeSeconds);
            directory.Set(ReconyxHyperFire4KMakernoteDirectory.TagTimeMinutes, timeMinutes);
            directory.Set(ReconyxHyperFire4KMakernoteDirectory.TagTimeHours, timeHours);
            directory.Set(ReconyxHyperFire4KMakernoteDirectory.TagDateDay, dateDay);
            directory.Set(ReconyxHyperFire4KMakernoteDirectory.TagDateMonth, dateMonth);
            directory.Set(ReconyxHyperFire4KMakernoteDirectory.TagDateYear, dateYear);
            directory.Set(ReconyxHyperFire4KMakernoteDirectory.TagDateDayOfWeek, dateDayOfWeek);

            // Read environmental information
            directory.Set(ReconyxHyperFire4KMakernoteDirectory.TagMoonPhase,
                reader.GetByte(ReconyxHyperFire4KMakernoteDirectory.TagMoonPhase));
            directory.Set(ReconyxHyperFire4KMakernoteDirectory.TagTemperatureFahrenheit,
                reader.GetInt16(ReconyxHyperFire4KMakernoteDirectory.TagTemperatureFahrenheit));
            directory.Set(ReconyxHyperFire4KMakernoteDirectory.TagTemperatureCelsius,
                reader.GetInt16(ReconyxHyperFire4KMakernoteDirectory.TagTemperatureCelsius));

            // Read camera settings
            directory.Set(ReconyxHyperFire4KMakernoteDirectory.TagContrast,
                reader.GetUInt16(ReconyxHyperFire4KMakernoteDirectory.TagContrast));
            directory.Set(ReconyxHyperFire4KMakernoteDirectory.TagBrightness,
                reader.GetUInt16(ReconyxHyperFire4KMakernoteDirectory.TagBrightness));
            directory.Set(ReconyxHyperFire4KMakernoteDirectory.TagSharpness,
                reader.GetUInt16(ReconyxHyperFire4KMakernoteDirectory.TagSharpness));
            directory.Set(ReconyxHyperFire4KMakernoteDirectory.TagSaturation,
                reader.GetUInt16(ReconyxHyperFire4KMakernoteDirectory.TagSaturation));
            directory.Set(ReconyxHyperFire4KMakernoteDirectory.TagFlash,
                reader.GetByte(ReconyxHyperFire4KMakernoteDirectory.TagFlash));

            // Read sensor information
            directory.Set(ReconyxHyperFire4KMakernoteDirectory.TagAmbientLightReading,
                reader.GetUInt32(ReconyxHyperFire4KMakernoteDirectory.TagAmbientLightReading));
            directory.Set(ReconyxHyperFire4KMakernoteDirectory.TagMotionSensorSensitivity,
                reader.GetUInt16(ReconyxHyperFire4KMakernoteDirectory.TagMotionSensorSensitivity));

            // Read battery information  
            ushort batteryVoltageInstantaneous = reader.GetUInt16(ReconyxHyperFire4KMakernoteDirectory.TagBatteryVoltageInstantaneous);
            ushort batteryVoltageAverage = reader.GetUInt16(ReconyxHyperFire4KMakernoteDirectory.TagBatteryVoltageAverage);
            directory.Set(ReconyxHyperFire4KMakernoteDirectory.TagBatteryVoltageInstantaneous, batteryVoltageInstantaneous / 1000.0);
            directory.Set(ReconyxHyperFire4KMakernoteDirectory.TagBatteryVoltageAverage, batteryVoltageAverage / 1000.0);
            directory.Set(ReconyxHyperFire4KMakernoteDirectory.TagBatteryType,
                reader.GetUInt16(ReconyxHyperFire4KMakernoteDirectory.TagBatteryType));

            // Read device identification
            directory.Set(ReconyxHyperFire4KMakernoteDirectory.TagUserLabel,
                reader.GetNullTerminatedString(ReconyxHyperFire4KMakernoteDirectory.TagUserLabel, 51));
            directory.Set(ReconyxHyperFire4KMakernoteDirectory.TagCameraSerialNumber,
                reader.GetNullTerminatedString(ReconyxHyperFire4KMakernoteDirectory.TagCameraSerialNumber, 15));
            directory.Set(ReconyxHyperFire4KMakernoteDirectory.TagRECNXDirectoryNumber,
                reader.GetUInt16(ReconyxHyperFire4KMakernoteDirectory.TagRECNXDirectoryNumber));
            directory.Set(ReconyxHyperFire4KMakernoteDirectory.TagFileNumber,
                reader.GetUInt16(ReconyxHyperFire4KMakernoteDirectory.TagFileNumber));
        }
        catch (Exception ex)
        {
            directory.AddError("Error processing Reconyx HyperFire 4K makernote data: " + ex.Message);
        }
    }
}
