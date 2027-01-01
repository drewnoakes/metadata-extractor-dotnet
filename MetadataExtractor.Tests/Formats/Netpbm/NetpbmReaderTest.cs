// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MetadataExtractor.Formats.Netpbm;

/// <summary>Unit tests for <see cref="NetpbmReader"/>.</summary>
/// <author>Drew Noakes https://drewnoakes.com</author>
[SuppressMessage("ReSharper", "UnusedParameter.Local")]
public sealed class NetpbmReaderTest
{
    [Fact]
    public void HeaderParsing()
    {
        Verify("P1 1024 768 255 "u8, formatType: 1, width: 1024, height: 768, maxVal: null);
        Verify("P2 1024 768 255 "u8, formatType: 2, width: 1024, height: 768, maxVal: 255);
        Verify("P3 1024 768 255 "u8, formatType: 3, width: 1024, height: 768, maxVal: 255);
        Verify("P4 1024 768 255 "u8, formatType: 4, width: 1024, height: 768, maxVal: null);
        Verify("P5 1024 768 255 "u8, formatType: 5, width: 1024, height: 768, maxVal: 255);
        Verify("P6 1024 768 255 "u8, formatType: 6, width: 1024, height: 768, maxVal: 255);
        Verify("P2\t1024\t768\t255 "u8, formatType: 2, width: 1024, height: 768, maxVal: 255);
        Verify("P2\n1024\n768\n255\n"u8, formatType: 2, width: 1024, height: 768, maxVal: 255);
        Verify("P2\r\n1024\r\n768\r\n255\n"u8, formatType: 2, width: 1024, height: 768, maxVal: 255);
        Verify("P2\r\n# comment\r\n1024\r\n768\r\n255\n"u8, formatType: 2, width: 1024, height: 768, maxVal: 255);
        Verify("P2\r\n1024\r\n# comment\r\n768\r\n255\n"u8, formatType: 2, width: 1024, height: 768, maxVal: 255);
        Verify("P2\r\n1024 # comment\r\n768\r\n255\n"u8, formatType: 2, width: 1024, height: 768, maxVal: 255);
    }

    [Fact]
    public void BitmapRasterIsNotReadAsMaximumValue()
    {
        // PBM headers end after the height; what follows is pixel data
        Verify("P1\n2 2\n0 1\n1 0\n"u8, formatType: 1, width: 2, height: 2, maxVal: null, expectedRasterOffset: "P1\n2 2\n"u8.Length);
        Verify([.. "P4\n8 2\n"u8, 0xAA, 0x55], formatType: 4, width: 8, height: 2, maxVal: null, expectedRasterOffset: "P4\n8 2\n"u8.Length);
        Verify([.. "P4\n8 2\f"u8, 0xAA, 0x55], formatType: 4, width: 8, height: 2, maxVal: null, expectedRasterOffset: "P4\n8 2\f"u8.Length);
        Verify("P4\n8 2\n  "u8, formatType: 4, width: 8, height: 2, maxVal: null, expectedRasterOffset: "P4\n8 2\n"u8.Length);
    }

    [Fact]
    public void PixMapMaximumValue()
    {
        Verify([.. "P6\n2 1\n65535\n"u8, 0xFF, 0x00, 0x00, 0x00, 0xFF, 0x00, 0x00, 0x00, 0xFF, 0x00, 0x00, 0x00], formatType: 6, width: 2, height: 1, maxVal: 65535, expectedRasterOffset: "P6\n2 1\n65535\n"u8.Length);
        Verify([.. "P6\n2 1\n255\f"u8, (byte)'9', 0x80, 0xFF, 0x00, 0x55, 0xAA], formatType: 6, width: 2, height: 1, maxVal: 255, expectedRasterOffset: "P6\n2 1\n255\f"u8.Length);
        Verify([.. "P6\n2 1\n255\v"u8, 0xAA, 0x55, 0x00, 0x01, 0x02, 0x03], formatType: 6, width: 2, height: 1, maxVal: 255, expectedRasterOffset: "P6\n2 1\n255\v"u8.Length);
    }

    [Fact]
    public void ArbitraryMapHeaderParsing()
    {
        Verify("P7\nWIDTH 227\nHEIGHT 149\nDEPTH 3\nMAXVAL 255\nTUPLTYPE RGB\nENDHDR\n"u8, formatType: 7, width: 227, height: 149, maxVal: 255);
        // Header lines may come in any order, with comments and blank lines between them
        Verify("P7\n# comment\n\nTUPLTYPE GRAYSCALE\nMAXVAL 15\nDEPTH 1\nHEIGHT 2\nWIDTH 4\nENDHDR\nWIDTH 9"u8, formatType: 7, width: 4, height: 2, maxVal: 15, expectedRasterOffset: "P7\n# comment\n\nTUPLTYPE GRAYSCALE\nMAXVAL 15\nDEPTH 1\nHEIGHT 2\nWIDTH 4\nENDHDR\n"u8.Length);
        // Only the first token on each PAM header line identifies the field
        var pamHeader = "P7\nWIDTH 2\nHEIGHT 1\nDEPTH 1\nMAXVAL 1\nTUPLTYPE custom WIDTH 99\nENDHDR\n"u8;
        Verify([.. pamHeader, 0x01, 0x00], formatType: 7, width: 2, height: 1, maxVal: 1, expectedRasterOffset: pamHeader.Length);
    }

    [Fact]
    public void ArbitraryMapWithoutEndOfHeader()
    {
        var stream = new MemoryStream("P7\nWIDTH 1\nHEIGHT 1\n"u8.ToArray());

        Assert.Throws<IOException>(() => new NetpbmReader().Extract(stream));
    }

    private static void Verify(ReadOnlySpan<byte> content, int formatType, int width, int height, int? maxVal, int? expectedRasterOffset = null)
    {
        var stream = new MemoryStream(content.ToArray());
        var directory = new NetpbmReader().Extract(stream);

        Assert.Equal(formatType, directory.GetInt32(NetpbmHeaderDirectory.TagFormatType));
        Assert.Equal(width, directory.GetInt32(NetpbmHeaderDirectory.TagWidth));
        Assert.Equal(height, directory.GetInt32(NetpbmHeaderDirectory.TagHeight));

        if (maxVal != null)
            Assert.Equal(maxVal, directory.GetInt32(NetpbmHeaderDirectory.TagMaximumValue));
        else
            Assert.False(directory.ContainsTag(NetpbmHeaderDirectory.TagMaximumValue));

        if (expectedRasterOffset != null)
            Assert.Equal(expectedRasterOffset.Value, stream.Position);
    }
}
