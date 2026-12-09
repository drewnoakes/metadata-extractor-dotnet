// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;

namespace MetadataExtractor.Formats.Png;

/// <summary>Unit tests for <see cref="PngMetadataReader"/>.</summary>
/// <author>Drew Noakes https://drewnoakes.com</author>
public sealed class PngMetadataReaderTest
{
    private const int MaxInflatedByteCount = 16 * 1024 * 1024;

    /// <exception cref="PngProcessingException"/>
    /// <exception cref="IOException"/>
    private static IEnumerable<Directory> ProcessFile(string filePath)
    {
        using var stream = TestDataUtil.OpenRead(filePath);
        return PngMetadataReader.ReadMetadata(stream);
    }

    [Fact, UseCulture("en-GB")]
    public void GimpGreyscaleWithManyChunks()
    {
        var directories = ProcessFile("Data/gimp-8x12-greyscale-alpha-time-background.png").OfType<PngDirectory>().ToList();
        Assert.NotNull(directories);
        Assert.Equal(6, directories.Count);
        Assert.Equal(PngChunkType.IHDR, directories[0].GetPngChunkType());
        Assert.Equal(8, directories[0].GetInt32(PngDirectory.TagImageWidth));
        Assert.Equal(12, directories[0].GetInt32(PngDirectory.TagImageHeight));
        Assert.Equal(8, directories[0].GetInt32(PngDirectory.TagBitsPerSample));
        Assert.Equal(4, directories[0].GetInt32(PngDirectory.TagColorType));
        Assert.Equal(0, directories[0].GetInt32(PngDirectory.TagCompressionType));
        Assert.Equal(0, directories[0].GetInt32(PngDirectory.TagFilterMethod));
        Assert.Equal(0, directories[0].GetInt32(PngDirectory.TagInterlaceMethod));
        Assert.Equal(PngChunkType.gAMA, directories[1].GetPngChunkType());
        Assert.Equal(0.45455, directories[1].GetDouble(PngDirectory.TagGamma), 5);
        Assert.Equal(PngChunkType.bKGD, directories[2].GetPngChunkType());
        Assert.Equal(new byte[] { 0, 52 }, directories[2].GetByteArray(PngDirectory.TagBackgroundColor));
        Assert.Equal(PngChunkType.pHYs, directories[3].GetPngChunkType());
        Assert.Equal(1, directories[3].GetInt32(PngDirectory.TagUnitSpecifier));
        Assert.Equal(2835, directories[3].GetInt32(PngDirectory.TagPixelsPerUnitX));
        Assert.Equal(2835, directories[3].GetInt32(PngDirectory.TagPixelsPerUnitY));
        Assert.Equal(PngChunkType.tIME, directories[4].GetPngChunkType());
        //Sharpen.Tests.AreEqual("Tue Jan 01 04:08:30 GMT 2013", Sharpen.Extensions.ConvertToString(dirs[4].GetDateTimeNullable(PngDirectory.TagLastModificationTime)));
        var testString = CreateTestString(2013, 01, 01, 04, 08, 30);
        Assert.Equal(testString, directories[4].GetDateTime(PngDirectory.TagLastModificationTime).ToString("ddd MMM dd HH:mm:ss zzz yyyy"));
        Assert.Equal("Tue Jan 01 04:08:30 2013", directories[4].GetString(PngDirectory.TagLastModificationTime));
        Assert.Equal(PngChunkType.iTXt, directories[5].GetPngChunkType());
        var pairs = (IList<KeyValuePair>?)directories[5].GetObject(PngDirectory.TagTextualData);
        Assert.NotNull(pairs);
        Assert.Single(pairs);
        Assert.Equal("Comment", pairs[0].Key);
        Assert.Equal("Created with GIMP", pairs[0].Value.ToString());
    }

    private static string CreateTestString(int year, int month, int day, int hourOfDay, int minute, int second)
    {
        return new DateTime(year, month, day, hourOfDay, minute, second)
            .ToString("ddd MMM dd HH:mm:ss zzz yyyy");
    }

    [Fact]
    public void CompressedChunksShareInflateBudget()
    {
        const int half = MaxInflatedByteCount / 2;

        var png = CreatePng(
            Chunk("zTXt", CompressedText("First", half)),
            Chunk("zTXt", CompressedText("Second", half)),
            Chunk("zTXt", CompressedText("Third", 1)),
            Chunk("tEXt", [.. "Plain"u8, 0, .. "value"u8]));

        var directories = PngMetadataReader.ReadMetadata(new MemoryStream(png)).OfType<PngDirectory>().ToList();

        var textValues = directories
            .Where(d => d.ContainsTag(PngDirectory.TagTextualData))
            .SelectMany(d => (IList<KeyValuePair>)d.GetObject(PngDirectory.TagTextualData)!)
            .Select(p => p.Key)
            .ToList();
        Assert.Equal(["First", "Second", "Plain"], textValues);

        var error = Assert.Single(directories.SelectMany(d => d.Errors));
        Assert.Contains("\"Third\"", error);
        Assert.Contains($"exceeds the limit of {MaxInflatedByteCount} bytes", error);
    }

    [Fact]
    public void IccProfileIsChargedToExhaustedInflateBudget()
    {
        var png = CreatePng(
            Chunk("zTXt", CompressedText("Big", MaxInflatedByteCount)),
            Chunk("iCCP", [.. "icc"u8, 0, .. CompressedText(null, 128)]));

        var directories = PngMetadataReader.ReadMetadata(new MemoryStream(png));

        var error = Assert.Single(directories.SelectMany(d => d.Errors));
        Assert.Contains($"exceeds the limit of {MaxInflatedByteCount} bytes", error);
    }

    // Creates a zTXt-style body: optional keyword and null, compression method, then a zlib stream of zero bytes.
    private static byte[] CompressedText(string? keyword, int inflatedLength)
    {
        var output = new MemoryStream();
        if (keyword is not null)
        {
            var keywordBytes = Encoding.ASCII.GetBytes(keyword);
            output.Write(keywordBytes, 0, keywordBytes.Length);
            output.WriteByte(0);
        }
        output.WriteByte(0); // compression method
        output.WriteByte(0x78);
        output.WriteByte(0x9C);
        using (var deflate = new DeflateStream(output, CompressionLevel.Optimal, leaveOpen: true))
        {
            var zeros = new byte[64 * 1024];
            for (var remaining = inflatedLength; remaining > 0; remaining -= zeros.Length)
                deflate.Write(zeros, 0, Math.Min(zeros.Length, remaining));
        }
        output.Write(new byte[4], 0, 4); // Adler-32 (not verified)
        return output.ToArray();
    }

    private static byte[] Chunk(string type, byte[] data)
    {
        var chunk = new byte[4 + 4 + data.Length + 4];
        BinaryPrimitives.WriteInt32BigEndian(chunk, data.Length);
        Encoding.ASCII.GetBytes(type).CopyTo(chunk, 4);
        data.CopyTo(chunk, 8);
        return chunk; // CRC is not verified
    }

    private static byte[] CreatePng(params byte[][] chunks)
    {
        var ihdr = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(ihdr, 1);
        BinaryPrimitives.WriteInt32BigEndian(ihdr.AsSpan(4), 1);
        ihdr[8] = 8;

        var output = new MemoryStream();
        output.Write([0x89, (byte)'P', (byte)'N', (byte)'G', 0x0D, 0x0A, 0x1A, 0x0A], 0, 8);
        foreach (var chunk in (byte[][])[Chunk("IHDR", ihdr), .. chunks, Chunk("IEND", [])])
            output.Write(chunk, 0, chunk.Length);
        return output.ToArray();
    }
}
