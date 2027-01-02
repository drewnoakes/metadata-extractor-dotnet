// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

namespace MetadataExtractor.Formats.Tga;

/// <summary>Reads TGA image file header.</summary>
/// <author>Dmitry Shechtman</author>
internal sealed class TgaHeaderReader : TgaDirectoryReader<TgaHeaderDirectory>
{
    private readonly struct ColormapInfo(byte type, int origin, int length, int depth)
    {
        public byte Type { get; } = type;

        public int Origin { get; } = origin;

        public int Length { get; } = length;

        public int Depth { get; } = depth;
    }

    public const int HeaderSize = 18;

    public static bool TryExtract(ReadOnlySpan<byte> buffer, out TgaHeaderDirectory? directory)
    {
        directory = null;
        if (buffer.Length < HeaderSize)
            return false;

        var reader = new BufferReader(buffer, isBigEndian: false);
        var header = new TgaHeaderDirectory();
        if (PopulateHeader(reader, header, out _, out _) is not null)
            return false;

        directory = header;
        return true;
    }

    protected override void Populate(Stream stream, int offset, TgaHeaderDirectory directory)
    {
        var reader = new IndexedSeekingReader(stream, isMotorolaByteOrder: false);

        Span<byte> header = stackalloc byte[(int)Math.Min(reader.Length, HeaderSize)];
        reader.GetBytes(0, header);
        var error = PopulateHeader(new BufferReader(header, isBigEndian: false), directory, out var idLength, out var colormapInfo);
        if (error is not null)
            throw new ImageProcessingException(error);

        if (idLength > 0)
        {
            var id = reader.GetBytes(HeaderSize, idLength);
            directory.Set(TgaHeaderDirectory.TagId, id);
        }

        if (colormapInfo.Type > 0)
        {
            var colormapLength = colormapInfo.Length * (Math.Max(colormapInfo.Depth / 3, 8) / 8);
            var colormap = reader.GetBytes(HeaderSize + idLength, colormapLength);
            directory.Set(TgaHeaderDirectory.TagColormap, colormap);
        }
    }

    // Return the reason for rejection so file type detection can skip non-TGA
    // files without throwing, while explicit reads still report the error.
    private static string? PopulateHeader(BufferReader reader, TgaHeaderDirectory directory, out int idLength, out ColormapInfo colormap)
    {
        colormap = default;
        idLength = reader.GetByte(0);
        directory.Set(TgaHeaderDirectory.TagIdLength, idLength);

        var dataType = reader.GetByte(2);
        if (dataType is not (1 or 2 or 3 or 9 or 10 or 11))
            return "Invalid TGA data type";

        var colormapType = reader.GetByte(1);
        if ((dataType is 1 or 9) != (colormapType != 0))
            return "Invalid TGA data type / color map type combo";
        directory.Set(TgaHeaderDirectory.TagDataType, dataType);

        if (colormapType > 1)
            return "Invalid TGA color map type";
        directory.Set(TgaHeaderDirectory.TagColormapType, colormapType);

        if (colormapType == 1)
        {
            colormap = new ColormapInfo(
                type: colormapType,
                origin: reader.GetInt16(3),
                length: reader.GetInt16(5),
                depth: reader.GetByte(7));

            if (colormap.Origin < 0)
                return "Invalid TGA color map origin";
            directory.Set(TgaHeaderDirectory.TagColormapOrigin, colormap.Origin);

            if (colormap.Length < 0)
                return "Invalid TGA color map length";
            directory.Set(TgaHeaderDirectory.TagColormapLength, colormap.Length);

            if (colormap.Depth is not (15 or 16 or 24 or 32))
                return "Invalid TGA color map depth";
            directory.Set(TgaHeaderDirectory.TagColormapDepth, colormap.Depth);
        }

        directory.Set(TgaHeaderDirectory.TagXOrigin, reader.GetUInt16(8));
        directory.Set(TgaHeaderDirectory.TagYOrigin, reader.GetUInt16(10));

        var width = reader.GetInt16(12);
        if (width <= 0)
            return "Invalid TGA image width";
        directory.Set(TgaHeaderDirectory.TagImageWidth, width);

        var height = reader.GetInt16(14);
        if (height <= 0)
            return "Invalid TGA image height";
        directory.Set(TgaHeaderDirectory.TagImageHeight, height);

        var depth = reader.GetByte(16);
        if (depth is not (8 or 16 or 24 or 32))
            return "Invalid TGA pixel depth";

        var isTrueColor = dataType is 2 or 10;
        if ((depth == 8 && isTrueColor) || (depth is 24 or 32 && !isTrueColor))
            return "Invalid TGA data type / depth combo";
        directory.Set(TgaHeaderDirectory.TagImageDepth, depth);

        var flags = reader.GetByte(17);
        if ((flags & 0xC0) != 0)
            return "Invalid TGA image flags";

        var abpp = flags & 0x0F;
        if (abpp > 0)
        {
            if (abpp is not (6 or 8))
                return "Invalid TGA attribute bits per pixel";
            directory.Set(TgaHeaderDirectory.TagAttributeBitsPerPixel, abpp);
        }

        directory.Set(TgaHeaderDirectory.TagHorizontalOrder, (flags & 0x10) != 0);
        directory.Set(TgaHeaderDirectory.TagVerticalOrder, (flags & 0x20) != 0);
        return null;
    }
}
