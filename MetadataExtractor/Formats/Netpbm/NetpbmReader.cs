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
    public NetpbmHeaderDirectory Extract(Stream stream)
    {
        var directory = new NetpbmHeaderDirectory();

        var reader = new StreamReader(stream, Encoding.UTF8);

        using (var words = ReadWords(reader).GetEnumerator())
        {
            if (!words.MoveNext())
                throw new IOException("Unexpected EOF.");
            var magic = words.Current;

            if (magic[0] != 'P')
                throw new ImageProcessingException("Invalid Netpbm magic number");
            var magicNum = magic[1] - '0';
            if (magicNum < 1 || magicNum > 7)
                throw new ImageProcessingException("Invalid Netpbm magic number");

            directory.Set(NetpbmHeaderDirectory.TagFormatType, magicNum);

            if (magicNum == 7)
            {
                ReadArbitraryMapHeader(words, directory);
            }
            else
            {
                ReadHeaderValue(words, directory, NetpbmHeaderDirectory.TagWidth, "Width");
                ReadHeaderValue(words, directory, NetpbmHeaderDirectory.TagHeight, "Height");

                // Bitmaps (P1 and P4) have no maximum value. Their raster follows the height.
                if (magicNum != 1 && magicNum != 4)
                    ReadHeaderValue(words, directory, NetpbmHeaderDirectory.TagMaximumValue, "MaxValue");
            }
        }

        return directory;
    }

    // PAM (P7) headers hold named values in any order, ending with ENDHDR.
    private static void ReadArbitraryMapHeader(IEnumerator<string> words, NetpbmHeaderDirectory directory)
    {
        while (true)
        {
            if (!words.MoveNext())
                throw new IOException("Unexpected EOF.");

            switch (words.Current)
            {
                case "ENDHDR":
                    return;
                case "WIDTH":
                    ReadHeaderValue(words, directory, NetpbmHeaderDirectory.TagWidth, "Width");
                    break;
                case "HEIGHT":
                    ReadHeaderValue(words, directory, NetpbmHeaderDirectory.TagHeight, "Height");
                    break;
                case "MAXVAL":
                    ReadHeaderValue(words, directory, NetpbmHeaderDirectory.TagMaximumValue, "MaxValue");
                    break;
            }
        }
    }

    private static void ReadHeaderValue(IEnumerator<string> words, NetpbmHeaderDirectory directory, int tagType, string name)
    {
        if (!words.MoveNext())
            throw new IOException("Unexpected EOF.");

        if (!int.TryParse(words.Current, out int value))
            throw new IOException($"{name} is not parseable as an integer.");

        directory.Set(tagType, value);
    }

    private static IEnumerable<string> ReadWords(TextReader reader)
    {
        while (true)
        {
            var line = reader.ReadLine();
            if (line is null)
                yield break;

            var commentFromIndex = line.IndexOf('#');
            if (commentFromIndex != -1)
                line = line.Substring(0, commentFromIndex);

            var words = line.Split(new[] { ' ', '\r', '\n', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var word in words)
                yield return word.Trim();
        }
    }
}
