// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MetadataExtractor;

/// <summary>
/// Wraps a byte array with an <see cref="Encoding"/>. Allows consumers to override the encoding if required.
/// </summary>
/// <remarks>
/// String data is often in the incorrect format, and many issues have been raised in the past related to string
/// encoding. Metadata Extractor used to decode string bytes at read-time, after which it was not possible to
/// override the encoding at a later time by the user.
/// <para />
/// The introduction of this type allows full transparency and control over the use of string data extracted
/// by the library during the read phase.
/// <para />
/// <see cref="Bytes"/> holds the complete value, which may contain several NUL-terminated strings (as TIFF ASCII
/// fields can). Text and numeric conversions decode the bytes and then use only the characters before the first
/// NUL character.
/// </remarks>
/// <param name="bytes">The raw bytes of the value, including any NUL characters.</param>
/// <param name="encoding">The encoding of <paramref name="bytes"/>, or <see langword="null"/> if unknown, in which case <see cref="DefaultEncoding"/> is used when decoding.</param>
public readonly struct StringValue(byte[] bytes, Encoding? encoding = null) : IConvertible
{
    /// <summary>
    /// The encoding used when decoding a <see cref="StringValue"/> that does not specify its encoding.
    /// </summary>
    public static readonly Encoding DefaultEncoding = Encoding.UTF8;

    /// <summary>
    /// Gets the complete raw bytes of the value, as read from the file. These may include NUL terminators and
    /// further NUL-separated strings, which text conversions ignore.
    /// </summary>
    public byte[] Bytes { get; } = bytes;

    /// <summary>
    /// Gets the encoding of <see cref="Bytes"/>, if known. When <see langword="null"/>, <see cref="DefaultEncoding"/> is used for decoding.
    /// </summary>
    public Encoding? Encoding { get; } = encoding;

    #region IConvertible

    TypeCode IConvertible.GetTypeCode() => TypeCode.Object;

    string IConvertible.ToString(IFormatProvider? provider) => ToString();

    double IConvertible.ToDouble(IFormatProvider? provider) => Parse(static s => double.Parse(s));

    decimal IConvertible.ToDecimal(IFormatProvider? provider) => Parse(static s => decimal.Parse(s));

    float IConvertible.ToSingle(IFormatProvider? provider) => Parse(static s => float.Parse(s));

    bool IConvertible.ToBoolean(IFormatProvider? provider) => Parse(static s => bool.Parse(s));

    byte IConvertible.ToByte(IFormatProvider? provider) => Parse(static s => byte.Parse(s));

    char IConvertible.ToChar(IFormatProvider? provider)
    {
        var s = ToString();
        if (s.Length != 1)
            throw new FormatException();
        return s[0];
    }

    DateTime IConvertible.ToDateTime(IFormatProvider? provider) => Parse(static s => DateTime.Parse(s));

    short IConvertible.ToInt16(IFormatProvider? provider) => Parse(static s => short.Parse(s));

    int IConvertible.ToInt32(IFormatProvider? provider)
    {
        try
        {
            return Parse(static s => int.Parse(s));
        }
        catch (Exception)
        {
            long val = 0;
            foreach (var b in Bytes)
            {
                if (b == 0)
                    break;
                val <<= 8;
                val += b;
            }
            return (int)val;
        }
    }

    long IConvertible.ToInt64(IFormatProvider? provider) => Parse(static s => long.Parse(s));

    sbyte IConvertible.ToSByte(IFormatProvider? provider) => Parse(static s => sbyte.Parse(s));

    ushort IConvertible.ToUInt16(IFormatProvider? provider) => Parse(static s => ushort.Parse(s));

    uint IConvertible.ToUInt32(IFormatProvider? provider)
    {
        try
        {
            return Parse(static s => uint.Parse(s));
        }
        catch (Exception)
        {
            ulong val = 0;
            foreach (var b in Bytes)
            {
                if (b == 0)
                    break;
                val <<= 8;
                val += b;
            }
            return (uint)val;
        }
    }

    ulong IConvertible.ToUInt64(IFormatProvider? provider) => Parse(static s => ulong.Parse(s));

    object IConvertible.ToType(Type conversionType, IFormatProvider? provider) => Convert.ChangeType(ToString(), conversionType, provider);

    #endregion

    #region Formatting

    /// <summary>
    /// Decodes <see cref="Bytes"/> using <see cref="Encoding"/> (or <see cref="DefaultEncoding"/> when <see langword="null"/>),
    /// returning the characters before the first NUL character, if any.
    /// </summary>
    public override string ToString() => ToString(Encoding ?? DefaultEncoding);

    /// <summary>
    /// Decodes <see cref="Bytes"/> using <paramref name="encoding"/>, returning the characters before the first NUL character, if any.
    /// </summary>
    public string ToString(Encoding encoding)
    {
        string text = encoding.GetString(Bytes, 0, Bytes.Length);
        int nul = text.IndexOf('\0');
        return nul < 0 ? text : text.Substring(0, nul);
    }

    /// <summary>
    /// Decodes <paramref name="count"/> bytes of <see cref="Bytes"/> starting at <paramref name="index"/>, using
    /// <see cref="Encoding"/> (or <see cref="DefaultEncoding"/> when <see langword="null"/>). Unlike <see cref="ToString()"/>,
    /// NUL characters in the range are not removed.
    /// </summary>
    /// <param name="index">The index of the first byte to decode.</param>
    /// <param name="count">The number of bytes to decode.</param>
    public string ToString(int index, int count) => (Encoding ?? DefaultEncoding).GetString(Bytes, index, count);

    #endregion

#if NETSTANDARD2_0
    private T Parse<T>(Func<string, T> parse) => parse(ToString());
#else
    // Func<ReadOnlySpan<char>, T> is not allowed because ReadOnlySpan<char> cannot be a generic type argument.
    private delegate T Parser<T>(ReadOnlySpan<char> s);

    // Decodes short values on the stack, avoiding a string allocation.
    private T Parse<T>(Parser<T> parse)
    {
        if (Bytes.Length >= 100)
            return parse(ToString());

        var encoding = Encoding ?? DefaultEncoding;
        Span<char> chars = stackalloc char[encoding.GetCharCount(Bytes)];
        encoding.GetChars(Bytes, chars);
        int nul = chars.IndexOf('\0');
        return parse(nul < 0 ? chars : chars.Slice(0, nul));
    }
#endif
}
