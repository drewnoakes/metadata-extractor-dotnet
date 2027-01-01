// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MetadataExtractor.Formats.Netpbm;

/// <summary>
/// Reads metadata from Netpbm files.
/// </summary>
/// <remarks>
/// Resources:
/// <list type="bullet">
///     <item>https://en.wikipedia.org/wiki/Netpbm_format</item>
///     <item>http://netpbm.sourceforge.net/doc/ppm.html</item>
///     <item>http://paulbourke.net/dataformats/ppm/</item>
/// </list>
/// </remarks>
/// <author>Drew Noakes https://drewnoakes.com</author>
public sealed class NetpbmReader
{
    private static readonly char[] WhitespaceChars = [' ', '\t', '\n', '\v', '\f', '\r'];

    public NetpbmHeaderDirectory Extract(Stream stream)
    {
        var directory = new NetpbmHeaderDirectory();

        var magic = ReadWord(stream) ?? throw new IOException("Unexpected EOF.");
        if (magic.Length != 2 || magic[0] != 'P')
            throw new ImageProcessingException("Invalid Netpbm magic number");

        var magicNum = magic[1] - '0';
        if (magicNum < 1 || magicNum > 7)
            throw new ImageProcessingException("Invalid Netpbm magic number");

        directory.Set(NetpbmHeaderDirectory.TagFormatType, magicNum);

        if (magicNum == 7)
        {
            ReadArbitraryMapHeader(stream, directory);
        }
        else
        {
            ReadHeaderValue(stream, directory, NetpbmHeaderDirectory.TagWidth, "Width");
            ReadHeaderValue(stream, directory, NetpbmHeaderDirectory.TagHeight, "Height");

            // Bitmaps (P1 and P4) have no maximum value. Their raster follows the height.
            if (magicNum != 1 && magicNum != 4)
                ReadHeaderValue(stream, directory, NetpbmHeaderDirectory.TagMaximumValue, "MaxValue");
        }

        return directory;
    }

    // PAM (P7) headers hold one keyword/value line per field, ending with ENDHDR.
    private static void ReadArbitraryMapHeader(Stream stream, NetpbmHeaderDirectory directory)
    {
        while (true)
        {
            var line = ReadLine(stream) ?? throw new IOException("Unexpected EOF.");
            var trimmed = line.TrimStart(WhitespaceChars);
            if (trimmed.Length == 0 || trimmed[0] == '#')
                continue;

            var separatorIndex = trimmed.IndexOfAny(WhitespaceChars);
            var keyword = separatorIndex == -1 ? trimmed : trimmed.Substring(0, separatorIndex);

            switch (keyword)
            {
                case "ENDHDR":
                    return;
                case "WIDTH":
                    SetHeaderValue(ExtractLineValue(trimmed, separatorIndex), directory, NetpbmHeaderDirectory.TagWidth, "Width");
                    break;
                case "HEIGHT":
                    SetHeaderValue(ExtractLineValue(trimmed, separatorIndex), directory, NetpbmHeaderDirectory.TagHeight, "Height");
                    break;
                case "MAXVAL":
                    SetHeaderValue(ExtractLineValue(trimmed, separatorIndex), directory, NetpbmHeaderDirectory.TagMaximumValue, "MaxValue");
                    break;
            }
        }
    }

    private static string? ExtractLineValue(string trimmed, int separatorIndex)
    {
        if (separatorIndex == -1)
            return null;

        var rest = trimmed.Substring(separatorIndex + 1).TrimStart(WhitespaceChars);
        if (rest.Length == 0 || rest[0] == '#')
            return null;

        var endIndex = rest.IndexOfAny(WhitespaceChars);
        return endIndex == -1 ? rest : rest.Substring(0, endIndex);
    }

    private static void ReadHeaderValue(Stream stream, NetpbmHeaderDirectory directory, int tagType, string name)
    {
        var token = ReadWord(stream) ?? throw new IOException("Unexpected EOF.");
        SetHeaderValue(token, directory, tagType, name);
    }

    private static void SetHeaderValue(string? token, NetpbmHeaderDirectory directory, int tagType, string name)
    {
        if (!int.TryParse(token, out int value))
            throw new IOException($"{name} is not parseable as an integer.");

        directory.Set(tagType, value);
    }

    private static string? ReadLine(Stream stream)
    {
        StringBuilder? sb = null;

        while (true)
        {
            var b = stream.ReadByte();
            if (b == -1)
                return sb?.ToString();

            sb ??= new StringBuilder();
            if (b == '\n')
                return sb.ToString();

            if (b != '\r')
                sb.Append((char)b);
        }
    }

    private static string? ReadWord(Stream stream)
    {
        while (true)
        {
            var b = stream.ReadByte();
            if (b == -1)
                return null;

            if (IsWhitespace(b))
                continue;

            if (b == '#')
            {
                SkipComment(stream);
                continue;
            }

            var sb = new StringBuilder();
            sb.Append((char)b);

            while (true)
            {
                b = stream.ReadByte();
                if (b == -1 || IsWhitespace(b))
                    return sb.ToString();

                if (b == '#')
                {
                    SkipComment(stream);
                    return sb.ToString();
                }

                sb.Append((char)b);
            }
        }
    }

    private static void SkipComment(Stream stream)
    {
        while (true)
        {
            var b = stream.ReadByte();
            if (b is -1 or '\n' or '\r')
                return;
        }
    }

    private static bool IsWhitespace(int b) =>
        b is ' ' or '\t' or '\n' or '\v' or '\f' or '\r';
}
