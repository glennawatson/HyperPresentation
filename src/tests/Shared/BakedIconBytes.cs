// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Icons;

namespace HyperPresentation.Testing;

/// <summary>
/// Makes baked icons for tests straight from the format's description, so what the loader reads is checked against the format and not against the baker.
/// It needs only the baked format, so test projects that hold the format as source, and not the controls, can use it.
/// </summary>
internal static class BakedIconBytes
{
    /// <summary>The offset of basis of the hash that gives an icon its identity.</summary>
    private const ulong HashBasis = 0xCBF2_9CE4_8422_2325UL;

    /// <summary>The prime of the hash that gives an icon its identity.</summary>
    private const ulong HashPrime = 0x0000_0100_0000_01B3UL;

    /// <summary>The bytes in a BGRA pixel.</summary>
    private const int BitmapBytes = 4;

    /// <summary>Writes the pixel at a place of a baked icon.</summary>
    /// <param name="baked">The baked bytes.</param>
    /// <param name="at">Where the pixel starts.</param>
    /// <param name="size">The side of the size.</param>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    private delegate void PixelWriter(byte[] baked, int at, int size, int x, int y);

    /// <summary>Makes a baked mask.</summary>
    /// <param name="target">The end point.</param>
    /// <param name="sizes">The sizes, smallest first.</param>
    /// <param name="opacity">Gives the opacity of the pixel at a size, a column and a row.</param>
    /// <returns>The baked bytes.</returns>
    internal static byte[] Mask(BakeTarget target, int[] sizes, Func<int, int, int, byte> opacity)
    {
        ArgumentNullException.ThrowIfNull(opacity);
        return Make(target, true, sizes, (baked, at, size, x, y) => baked[at] = opacity(size, x, y));
    }

    /// <summary>Makes a baked picture.</summary>
    /// <param name="target">The end point.</param>
    /// <param name="sizes">The sizes, smallest first.</param>
    /// <param name="pixel">Gives the premultiplied pixel at a size, a column and a row as 0xAARRGGBB.</param>
    /// <returns>The baked bytes.</returns>
    internal static byte[] Bitmap(BakeTarget target, int[] sizes, Func<int, int, int, uint> pixel)
    {
        ArgumentNullException.ThrowIfNull(pixel);
        return Make(target, false, sizes, (baked, at, size, x, y) => BitConverter.TryWriteBytes(baked.AsSpan(at, BitmapBytes), pixel(size, x, y)));
    }

    /// <summary>Makes a baked icon.</summary>
    /// <param name="target">The end point.</param>
    /// <param name="mask">Whether it is a mask.</param>
    /// <param name="sizes">The sizes.</param>
    /// <param name="write">Writes a pixel.</param>
    /// <returns>The baked bytes.</returns>
    private static byte[] Make(BakeTarget target, bool mask, int[] sizes, PixelWriter write)
    {
        var table = new BakedLevel[sizes.Length];
        var next = BakedLayout.DataStart(sizes.Length, target);
        for (var i = 0; i < sizes.Length; i++)
        {
            var rowBytes = BakedLayout.RowBytes(sizes[i], mask, target);
            table[i] = new(sizes[i], rowBytes, next);
            next = BakedLayout.Align(next + (rowBytes * sizes[i]), BakedLayout.RowAlignment(target));
        }

        var last = table[^1];
        var baked = new byte[last.Offset + (last.RowBytes * last.Size)];
        for (var i = 0; i < table.Length; i++)
        {
            BakedLayout.WriteLevel(baked.AsSpan(BakedLayout.HeaderBytes + (i * BakedLayout.LevelBytes)), table[i]);
            for (var y = 0; y < table[i].Size; y++)
            {
                for (var x = 0; x < table[i].Size; x++)
                {
                    write(baked, table[i].Offset + (y * table[i].RowBytes) + (x * BakedLayout.PixelBytes(mask)), table[i].Size, x, y);
                }
            }
        }

        BakedLayout.WriteHeader(baked, new(target, mask, sizes.Length, 0, baked.Length));
        BakedLayout.WriteHeader(baked, new(target, mask, sizes.Length, Hash(baked), baked.Length));
        return baked;
    }

    /// <summary>Gives bytes an identity.</summary>
    /// <param name="bytes">The bytes.</param>
    /// <returns>The identity.</returns>
    private static long Hash(byte[] bytes)
    {
        var hash = HashBasis;
        foreach (var value in bytes)
        {
            hash = (hash ^ value) * HashPrime;
        }

        return (long)hash;
    }
}
