// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using MetadataExtractor.Formats.Jpeg;
using XmpCore;
using XmpCore.Options;

namespace MetadataExtractor.Formats.Xmp;

/// <summary>Extracts XMP data JPEG APP1 segments.</summary>
/// <remarks>
/// XMP uses a namespace and path format for identifying values, which does not map to metadata-extractor's
/// integer based tag identifiers. Therefore, XMP data is extracted and exposed via <see cref="XmpDirectory.XmpMeta"/>
/// which returns an instance of Adobe's <see cref="IXmpMeta"/> which exposes the full XMP data set.
/// <para />
/// The extraction is done with Adobe's XmpCore-Library (XMP-Toolkit)
/// Copyright (c) 1999 - 2007, Adobe Systems Incorporated All rights reserved.
/// </remarks>
/// <author>Torsten Skadell</author>
/// <author>Drew Noakes https://drewnoakes.com</author>
public sealed class XmpReader : IJpegSegmentMetadataReader
{
    public static ReadOnlySpan<byte> JpegSegmentPreamble => "http://ns.adobe.com/xap/1.0/\0"u8;
    public static ReadOnlySpan<byte> JpegSegmentPreambleExtension => "http://ns.adobe.com/xmp/extension/\0"u8;

    IReadOnlyCollection<JpegSegmentType> IJpegSegmentMetadataReader.SegmentTypes { get; } = [JpegSegmentType.App1];

    public IEnumerable<Directory> ReadJpegSegments(IEnumerable<JpegSegment> segments)
    {
        // Ensure collection materialised (avoiding multiple lazy enumeration)
        segments = segments.ToList();

        foreach (var segment in segments)
        {
            if (IsXmpSegment(segment))
            {
                yield return Extract(segment.Bytes, JpegSegmentPreamble.Length, segment.Bytes.Length - JpegSegmentPreamble.Length);
            }
            else if (segment.Span.StartsWith(JpegSegmentPreambleExtension) && segment.Bytes.Length < ExtendedXmpHeaderLength)
            {
                var directory = new XmpDirectory();
                directory.AddError($"Extended XMP segment is too short to contain its header (length={segment.Bytes.Length}, required={ExtendedXmpHeaderLength})");
                yield return directory;
            }
        }

        var extensionGroups = segments.Where(IsExtendedXmpSegment).GroupBy(GetExtendedDataGuid);

        foreach (var extensionGroup in extensionGroups)
        {
            var buffer = new MemoryStream();
            foreach (var segment in extensionGroup)
            {
                buffer.Write(segment.Bytes, ExtendedXmpHeaderLength, segment.Bytes.Length - ExtendedXmpHeaderLength);
            }

            buffer.Position = 0;
            var directory = new XmpDirectory();
            try
            {
                var xmpMeta = XmpMetaFactory.Parse(buffer);
                directory.SetXmpMeta(xmpMeta);
            }
            catch (XmpException e)
            {
                directory.AddError("Error processing extended XMP data: " + e.Message);
            }
            yield return directory;
        }
    }

    /// <summary>Length of the preamble, GUID, full length and chunk offset that precede each extended XMP payload.</summary>
    private static int ExtendedXmpHeaderLength => JpegSegmentPreambleExtension.Length + 32 + 4 + 4;

    private static string GetExtendedDataGuid(JpegSegment segment) => Encoding.UTF8.GetString(segment.Bytes, JpegSegmentPreambleExtension.Length, 32);

    private static bool IsXmpSegment(JpegSegment segment) => segment.Span.StartsWith(JpegSegmentPreamble);
    private static bool IsExtendedXmpSegment(JpegSegment segment) => segment.Bytes.Length >= ExtendedXmpHeaderLength && segment.Span.StartsWith(JpegSegmentPreambleExtension);

    public XmpDirectory Extract(byte[] xmpBytes) => Extract(xmpBytes, 0, xmpBytes.Length);

    public XmpDirectory Extract(byte[] xmpBytes, int offset, int length)
    {
        if (offset < 0)
            throw new ArgumentOutOfRangeException(nameof(offset), "Must be zero or greater.");
        if (length < 0)
            throw new ArgumentOutOfRangeException(nameof(length), "Must be zero or greater.");
        if (xmpBytes.Length < offset + length)
            throw new ArgumentException("Extends beyond length of byte array.", nameof(length));

        ReadOnlySpan<byte> bytes = xmpBytes.AsSpan(offset, length);

        // Trim any trailing null bytes
        // https://github.com/drewnoakes/metadata-extractor-dotnet/issues/154
        while (bytes.Length > 0 && bytes[bytes.Length - 1] == 0)
            bytes = bytes.Slice(0, bytes.Length - 1);
        // Only an empty payload changes the length: trimming single bytes would cut a UTF-16 code unit in half.
        if (bytes.Length == 0)
            length = 0;

        var directory = new XmpDirectory();
        try
        {
            // Limit photoshop:DocumentAncestors node as it can reach over 100000 items and make parsing extremely slow. 
            // This is not a typical value but it may happen https://forums.adobe.com/thread/2081839
            var parseOptions = new ParseOptions();
            parseOptions.SetXMPNodesToLimit(new Dictionary<string, int>() { { "photoshop:DocumentAncestors", 1000 } });

            IXmpMeta xmpMeta;
            try
            {
                xmpMeta = XmpMetaFactory.ParseFromBuffer(xmpBytes, offset, length, parseOptions);
            }
            catch (XmpException) when (FindShorterPacketLength(xmpBytes.AsSpan(offset, length)) is int packetLength)
            {
                xmpMeta = XmpMetaFactory.ParseFromBuffer(xmpBytes, offset, packetLength, parseOptions);
            }

            directory.SetXmpMeta(xmpMeta);
        }
        catch (XmpException e)
        {
            directory.AddError("Error processing XMP data: " + e.Message);
        }
        return directory;
    }

    // Editors can leave stale bytes after overwriting an XMP packet in place (#195, #356).
    // Only attempt recovery after parsing fails, as a marker can also occur in valid XML content.
    private static int? FindShorterPacketLength(ReadOnlySpan<byte> bytes)
    {
        if (bytes.IsEmpty)
            return null;

        // Look for the last complete marker that would actually shorten the packet.
        // This skips examples in XML comments and a stale trailer at the very end.
        bytes = bytes.Slice(0, bytes.Length - 1);
        int length = 0;
        ScanForEnding(bytes, """<?xpacket end="r"?>"""u8);
        ScanForEnding(bytes, """<?xpacket end="w"?>"""u8);
        ScanForEnding(bytes, "<?xpacket end='r'?>"u8);
        ScanForEnding(bytes, "<?xpacket end='w'?>"u8);
        return length > 0 ? length : null;

        void ScanForEnding(ReadOnlySpan<byte> data, ReadOnlySpan<byte> marker)
        {
            int index = data.LastIndexOf(marker);
            if (index >= 0)
                length = Math.Max(length, index + marker.Length);
        }
    }
}
