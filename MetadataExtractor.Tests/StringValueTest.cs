// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MetadataExtractor;

public sealed class StringValueTest
{
    [Theory]
    [MemberData(nameof(GetToStringVariations))]
    public void ToStringVariations(Encoding encoding, string expected, byte[] bytes)
    {
        StringValue stringValue = new(bytes, encoding);

        Assert.Equal(expected, stringValue.ToString());
    }

    public static IEnumerable<object[]> GetToStringVariations()
    {
        yield return [Encoding.ASCII, "NEUTRAL", new byte[] { 78, 69, 85, 84, 82, 65, 76, 0, 0, 0 }];
        yield return [Encoding.ASCII, "N", new byte[] { 78, 0, 78, 0 }];
        yield return [Encoding.ASCII, "N", new byte[] { 78, 0, 78 }];
        yield return [Encoding.ASCII, "", new byte[] { 0, 78 }];
        yield return [Encoding.Unicode, "NN", new byte[] { 78, 0, 78, 0 }];
        yield return [Encoding.Unicode, "N", new byte[] { 78, 0, 0, 0, 78, 0 }];
        yield return [Encoding.BigEndianUnicode, "N", new byte[] { 0, 78, 0, 0, 0, 78 }];
    }

    [Theory]
    [InlineData("us-ascii", new byte[] { (byte)'4', (byte)'2', 0, (byte)'7' }, 42)]
    [InlineData("us-ascii", new byte[] { (byte)'A', 0, (byte)'B' }, 65)] // Falls back to the bytes before the NUL
    [InlineData("us-ascii", new byte[] { 0, (byte)'B' }, 0)]
    [InlineData("utf-16", new byte[] { (byte)'A', 0, 0, 0, (byte)'B', 0 }, 0x4100)]
    public void NumericConversionsUseTextBeforeNul(string encodingName, byte[] bytes, int expected)
    {
        IConvertible value = new StringValue(bytes, Encoding.GetEncoding(encodingName));

        Assert.Equal(expected, value.ToInt32(null));
        Assert.Equal((uint)expected, value.ToUInt32(null));
    }
}
