// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using System.Globalization;
using MetadataExtractor.Formats.Jpeg;

namespace MetadataExtractor.Tools.FileProcessor;

internal static class OutlineCommand
{
    public const string Usage = "mex outline [--hex] [--markdown] [--] <file>";

    public static int Run(IEnumerable<string> args)
    {
        bool showHex = false;
        bool markdown = false;
        bool endOfOptions = false;
        string? filePath = null;

        foreach (string arg in args)
        {
            switch (endOfOptions ? null : arg)
            {
                case "--":
                    endOfOptions = true;
                    break;
                case "--hex":
                    showHex = true;
                    break;
                case "--markdown":
                    markdown = true;
                    break;
                default:
                    if (!endOfOptions && arg.StartsWith("--", StringComparison.Ordinal))
                        return UsageError($"Unknown outline option '{arg}'.");
                    if (filePath is not null)
                        return UsageError("The outline command expects exactly one file.");

                    filePath = arg;
                    break;
            }
        }

        if (filePath is null)
            return UsageError("The outline command expects exactly one file.");

        try
        {
            using FileStream stream = File.OpenRead(filePath);
            FileType fileType = FileTypeDetector.DetectFileType(stream, filePath);

            switch (fileType)
            {
                case FileType.Jpeg:
                    WriteJpegOutline(stream, showHex, markdown);
                    return 0;
                default:
                    Console.Error.WriteLine($"Cannot outline '{filePath}': unsupported file type ({fileType}).");
                    return 1;
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException or JpegProcessingException)
        {
            Console.Error.WriteLine($"Cannot outline '{filePath}': {e.Message}");
            return 1;
        }
    }

    private static void WriteJpegOutline(Stream stream, bool showHex, bool markdown)
    {
        if (markdown)
        {
            Console.Out.WriteLine("| Segment | Marker | Payload offset | Payload length (bytes) |");
            Console.Out.WriteLine("| --- | ---: | ---: | ---: |");
        }

        foreach (JpegSegment segment in JpegSegmentReader.ReadSegments(new SequentialStreamReader(stream)))
        {
            string name = Enum.GetName(typeof(JpegSegmentType), segment.Type) ?? "Unknown";
            string marker = FormatNumber(0xFF00 | (byte)segment.Type, showHex);
            string offset = FormatNumber(segment.Offset, showHex);
            string length = FormatNumber(segment.Bytes.Length, showHex);

            Console.Out.WriteLine(markdown
                ? $"| {name} | {marker} | {offset} | {length} |"
                : $"[{name}] marker {marker}, payload offset {offset}, payload length {length} bytes");
        }
    }

    private static string FormatNumber(long value, bool showHex)
    {
        return showHex
            ? "0x" + value.ToString("X", CultureInfo.InvariantCulture)
            : value.ToString(CultureInfo.InvariantCulture);
    }

    private static int UsageError(string message)
    {
        Console.Error.WriteLine(message);
        Console.Error.WriteLine($"Usage: {Usage}");
        return 1;
    }
}
