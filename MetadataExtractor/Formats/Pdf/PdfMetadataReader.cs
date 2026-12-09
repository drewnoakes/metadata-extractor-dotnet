// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using MetadataExtractor.Util;

namespace MetadataExtractor.Formats.Pdf;

/// <summary>Reads the document information dictionary (<c>/Info</c> in the trailer) of PDF files.</summary>
/// <remarks>
/// Encrypted files and information dictionaries inside compressed object streams are not read.
/// The trailer is searched for in the last 16 MiB of the file, then in the first 16 MiB.
/// </remarks>
public static class PdfMetadataReader
{
    private const int MaxScanSize = 16 * 1024 * 1024;

    private static readonly Regex _infoReference = new(@"/Info\s+(\d+)\s+(\d+)\s+R", RegexOptions.CultureInvariant);
    private static readonly Regex _encryptReference = new(@"/Encrypt\b", RegexOptions.CultureInvariant);
    private static readonly Regex _pdfDate = new(@"^(?:D:)?(\d{4})(\d\d)?(\d\d)?(\d\d)?(\d\d)?(\d\d)?(?:([Zz])|([+-])(\d\d)'?(?:(\d\d)'?)?)?", RegexOptions.CultureInvariant);

    /// <exception cref="IOException"/>
    public static IReadOnlyList<Directory> ReadMetadata(Stream stream)
    {
        var directory = new PdfDirectory();

        try
        {
            var length = stream.Length;
            var tail = ReadText(stream, Math.Max(0, length - MaxScanSize), (int)Math.Min(length, MaxScanSize));
            var head = length > MaxScanSize ? ReadText(stream, 0, MaxScanSize) : null;

            var texts = head is null ? new[] { tail } : new[] { tail, head };

            // The reference is taken from the first window that has one, and the object is looked for in all windows.
            Match? reference = null;
            foreach (var text in texts)
            {
                var references = _infoReference.Matches(text);
                if (references.Count == 0)
                    continue;

                if (_encryptReference.IsMatch(text))
                    return [directory];

                reference = references[references.Count - 1];
                break;
            }

            Dictionary<string, string>? info = null;
            if (reference is not null)
            {
                foreach (var text in texts)
                {
                    info = FindObject(text, reference.Groups[1].Value, reference.Groups[2].Value);
                    if (info is not null)
                        break;
                }
            }

            if (info is not null)
            {
                Set(directory, PdfDirectory.TagTitle, info, "Title");
                Set(directory, PdfDirectory.TagAuthor, info, "Author");
                Set(directory, PdfDirectory.TagSubject, info, "Subject");
                Set(directory, PdfDirectory.TagKeywords, info, "Keywords");
                Set(directory, PdfDirectory.TagCreator, info, "Creator");
                Set(directory, PdfDirectory.TagProducer, info, "Producer");
                SetDate(directory, PdfDirectory.TagCreationDate, info.TryGetValue("CreationDate", out var created) ? created : null);
                SetDate(directory, PdfDirectory.TagModifyDate, info.TryGetValue("ModDate", out var modified) ? modified : null);
            }
        }
        catch (Exception ex) when (StreamHelper.IsCorruption(ex))
        {
            directory.AddError("Unable to read the PDF information dictionary: " + ex.Message);
        }

        return [directory];
    }

    private static void Set(PdfDirectory directory, int tag, Dictionary<string, string> info, string key)
    {
        if (info.TryGetValue(key, out var value) && !string.IsNullOrEmpty(value))
            directory.Set(tag, value);
    }

    private static string ReadText(Stream stream, long offset, int length)
    {
        var buffer = new byte[length];
        stream.Position = offset;
        var read = 0;
        while (read < length)
        {
            var count = stream.Read(buffer, read, length - read);
            if (count <= 0)
                break;
            read += count;
        }
        return StreamHelper.Latin1.GetString(buffer, 0, read);
    }

    // Returns the entries of the last "number generation obj << ... >>" in the text.
    private static Dictionary<string, string>? FindObject(string text, string number, string generation)
    {
        var matches = Regex.Matches(text, @"(?<![0-9])" + number + @"\s+" + generation + @"\s+obj\s*<<", RegexOptions.CultureInvariant);
        if (matches.Count == 0)
            return null;

        var result = new Dictionary<string, string>();
        var match = matches[matches.Count - 1];
        var i = match.Index + match.Length;
        var depth = 1;
        string? key = null;
        while (i < text.Length && depth > 0)
        {
            var c = text[i];
            if (c == '<' && i + 1 < text.Length && text[i + 1] == '<')
            {
                depth++;
                i += 2;
            }
            else if (c == '>' && i + 1 < text.Length && text[i + 1] == '>')
            {
                depth--;
                i += 2;
            }
            else if (c == '%')
            {
                // A comment runs to the end of the line, and is not part of the dictionary.
                while (i < text.Length && text[i] is not ('\r' or '\n'))
                    i++;
            }
            else if (c == '(')
            {
                var value = ReadLiteralString(text, ref i);
                if (depth == 1 && key is not null)
                    result[key] = value;
                key = null;
            }
            else if (c == '<')
            {
                var value = ReadHexString(text, ref i);
                if (depth == 1 && key is not null && value is not null)
                    result[key] = value;
                key = null;
            }
            else if (c == '/')
            {
                var start = ++i;
                while (i < text.Length && !char.IsWhiteSpace(text[i]) && "/<>[]()".IndexOf(text[i]) < 0)
                    i++;
                if (depth == 1)
                    key = text.Substring(start, i - start);
            }
            else
            {
                i++;
            }
        }

        return result;
    }

    private static string ReadLiteralString(string text, ref int i)
    {
        var bytes = new List<byte>();
        var depth = 0;
        for (; i < text.Length; i++)
        {
            var c = text[i];
            if (c == '\\' && i + 1 < text.Length)
            {
                c = text[++i];
                switch (c)
                {
                    case 'n': bytes.Add((byte)'\n'); break;
                    case 'r': bytes.Add((byte)'\r'); break;
                    case 't': bytes.Add((byte)'\t'); break;
                    case 'b': bytes.Add((byte)'\b'); break;
                    case 'f': bytes.Add((byte)'\f'); break;
                    case '\r':
                        if (i + 1 < text.Length && text[i + 1] == '\n')
                            i++;
                        break;
                    case '\n': break;
                    case >= '0' and <= '7':
                        var value = c - '0';
                        for (var digits = 1; digits < 3 && i + 1 < text.Length && text[i + 1] is >= '0' and <= '7'; digits++)
                            value = value * 8 + (text[++i] - '0');
                        bytes.Add((byte)value);
                        break;
                    default: bytes.Add((byte)c); break;
                }
            }
            else if (c == '(' && depth++ == 0)
            {
                continue; // the opening parenthesis
            }
            else if (c == ')' && --depth == 0)
            {
                i++;
                break;
            }
            else
            {
                bytes.Add((byte)c);
            }
        }

        return Decode(bytes.ToArray());
    }

    private static string? ReadHexString(string text, ref int i)
    {
        var end = text.IndexOf('>', i);
        if (end < 0)
        {
            i = text.Length;
            return null;
        }

        var hex = Regex.Replace(text.Substring(i + 1, end - i - 1), @"\s", "");
        i = end + 1;
        if (hex.Length % 2 == 1)
            hex += "0";

        var bytes = new byte[hex.Length / 2];
        for (var b = 0; b < bytes.Length; b++)
        {
            if (!byte.TryParse(hex.Substring(b * 2, 2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out bytes[b]))
                return null;
        }

        return Decode(bytes);
    }

    // PDFDocEncoding differs from Latin-1 for these bytes (the same table as ExifTool's PDFDoc charset), and is the same elsewhere.
    private static readonly Dictionary<byte, char> _pdfDocEncoding = new()
    {
        [0x18] = '\u02D8', [0x19] = '\u02C7', [0x1A] = '\u02C6', [0x1B] = '\u02D9', [0x1C] = '\u02DD', [0x1D] = '\u02DB', [0x1E] = '\u02DA', [0x1F] = '\u02DC',
        [0x80] = '\u2022', [0x81] = '\u2020', [0x82] = '\u2021', [0x83] = '\u2026', [0x84] = '\u2014', [0x85] = '\u2013', [0x86] = '\u0192', [0x87] = '\u2044',
        [0x88] = '\u2039', [0x89] = '\u203A', [0x8A] = '\u2212', [0x8B] = '\u2030', [0x8C] = '\u201E', [0x8D] = '\u201C', [0x8E] = '\u201D', [0x8F] = '\u2018',
        [0x90] = '\u2019', [0x91] = '\u201A', [0x92] = '\u2122', [0x93] = '\uFB01', [0x94] = '\uFB02', [0x95] = '\u0141', [0x96] = '\u0152', [0x97] = '\u0160',
        [0x98] = '\u0178', [0x99] = '\u017D', [0x9A] = '\u0131', [0x9B] = '\u0142', [0x9C] = '\u0153', [0x9D] = '\u0161', [0x9E] = '\u017E', [0xA0] = '\u20AC',
    };

    private static string DecodePdfDoc(byte[] bytes)
    {
        var chars = new char[bytes.Length];
        for (var i = 0; i < bytes.Length; i++)
            chars[i] = _pdfDocEncoding.TryGetValue(bytes[i], out var c) ? c : (char)bytes[i];
        return new string(chars);
    }

    // Text strings are UTF-16 or UTF-8 with a byte order mark, otherwise PDFDocEncoding.
    private static string Decode(byte[] bytes)
    {
        if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
            return Encoding.BigEndianUnicode.GetString(bytes, 2, bytes.Length - 2);
        if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
            return Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2);
        if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
            return Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
        return DecodePdfDoc(bytes);
    }

    // "D:20050718143045-04'00'" is stored as a DateTimeOffset, or as a DateTime if the string has no time zone.
    private static void SetDate(PdfDirectory directory, int tag, string? value)
    {
        var match = value is null ? null : _pdfDate.Match(value.Trim());
        if (match is not { Success: true })
            return;

        int Part(int group, int fallback) => match.Groups[group].Success ? int.Parse(match.Groups[group].Value, CultureInfo.InvariantCulture) : fallback;

        int year = Part(1, 1), month = Part(2, 1), day = Part(3, 1);
        if (year < 1 || month is < 1 or > 12 || day < 1 || day > DateTime.DaysInMonth(year, month) || Part(4, 0) > 23 || Part(5, 0) > 59 || Part(6, 0) > 59)
            return;

        var date = new DateTime(year, month, day, Part(4, 0), Part(5, 0), Part(6, 0), DateTimeKind.Unspecified);

        if (match.Groups[7].Success)
        {
            directory.Set(tag, new DateTimeOffset(date, TimeSpan.Zero));
        }
        else if (match.Groups[8].Success)
        {
            var offset = new TimeSpan(Part(9, 0), Part(10, 0), 0);
            if (offset > TimeSpan.FromHours(14))
                return;
            directory.Set(tag, new DateTimeOffset(date, match.Groups[8].Value == "-" ? -offset : offset));
        }
        else
        {
            directory.Set(tag, date);
        }
    }
}
