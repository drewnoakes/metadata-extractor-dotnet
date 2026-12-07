// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using System.Buffers.Binary;
using System.Text.RegularExpressions;

namespace MetadataExtractor.Formats.Exif.Makernotes;

/// <summary>Reads the MoreInfo block of the Sony maker note, an index of blocks that each have their own table.</summary>
public sealed class SonyMoreInfoDirectory : SonyBinaryDirectory
{
    private static readonly Dictionary<int, string> _tagNameMap = new();

    public SonyMoreInfoDirectory() : base(_tagNameMap, [])
    {
    }

    public override string Name => "Sony MoreInfo";

    internal override void Read(byte[] data, string? model, bool bigEndian, SonyState state)
    {
        model = (model ?? "").TrimEnd('\0', ' ');
        state.Model = model;
        var dirLen = data.Length;
        if (dirLen < 4)
            return;

        int num = BinaryPrimitives.ReadUInt16LittleEndian(data);
        int length = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(2));
        if (dirLen < 4 + num * 4 || num > 50)
            return;
        if (length > dirLen)
            length = dirLen;

        var ids = new int[num];
        var offsets = new int[num];
        for (var i = 0; i < num; i++)
        {
            ids[i] = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(4 + i * 4));
            offsets[i] = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(6 + i * 4));
            if (offsets[i] > length && offsets[i] <= dirLen)
                length = dirLen;
        }

        // The size of a block is the distance to the next one
        var sorted = offsets.OrderBy(o => o).Append(0xffff).ToArray();
        var sizes = new Dictionary<int, int>();
        for (var i = 0; i < num; i++)
        {
            var offset = sorted[i];
            var size = sorted[i + 1] - offset;
            if (size > length - offset)
                size = length - offset;
            if (!sizes.ContainsKey(offset))
                sizes[offset] = size;
        }

        for (var i = 0; i < num; i++)
        {
            if (offsets[i] > dirLen || sizes[offsets[i]] <= 0 || offsets[i] + sizes[offsets[i]] > dirLen)
                continue;

            SonyBinaryDirectory? child = ids[i] switch
            {
                0x0001 => new SonyMoreSettingsDirectory(),
                0x0002 => Regex.IsMatch(model, @"^DSLR-(A450|A500|A550)$") ? new SonyFaceInfoADirectory() : new SonyFaceInfoDirectory(),
                0x0201 => new SonyMoreInfo0201Directory(),
                0x0401 => new SonyMoreInfo0401Directory(),
                _ => null,
            };

            if (child is null)
                continue;

            child.Read(data.AsSpan(offsets[i], sizes[offsets[i]]).ToArray(), model, false, state);
            if (child.Tags.Count != 0)
                Children.Add(child);
        }
    }
}
