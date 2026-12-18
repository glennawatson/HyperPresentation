// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using System.Buffers.Binary;
using System.Security.Cryptography;
using HyperCodecs.Images;
using HyperCodecs.Imaging;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Icons;
using HyperPresentation.Controls.Theming;

namespace HyperPresentation.Icons;

/// <summary>
/// Bakes one icon: reads a picture in any format the codecs read, draws it at each size the layout asks for, and writes the rows in the
/// format of an end point, ready for the end point to use as they are. A source that is empty, damaged or not baked as declared gives a
/// result that says so; nothing here throws for what a file holds.
/// </summary>
public static class IconBaker
{
    /// <summary>The most pixels a picture may have, so a few bytes cannot ask for gigabytes.</summary>
    public static readonly long MostPixels = 1L << 24;

    /// <summary>The smallest side an icon can be baked at.</summary>
    private const int LeastSize = 4;

    /// <summary>The bytes in one pixel of a decoded picture.</summary>
    private const int PixelBytes = sizeof(uint);

    /// <summary>The offset of the alpha byte in a pixel.</summary>
    private const int AlphaAt = 3;

    /// <summary>The bytes of the identity taken from the hash of the baked rows.</summary>
    private const int IdBytes = sizeof(long);

    /// <summary>The display scales windows commonly run at; an icon beside text is drawn at the size the controls use at each.</summary>
    private static readonly double[] CommonScales = [1, 1.25, 1.5, 1.75, 2, 2.5, 3];

    /// <summary>The usual sizes, which never change.</summary>
    private static readonly int[] UsualSizes = MakeUsualSizes();

    /// <summary>
    /// Gets the sizes an icon is baked at when its declaration lists none: the exact side the controls draw an icon beside text at, and the
    /// double side of a large icon, for each common display scale. They come from the controls' own metrics, so a window at one of those
    /// scales draws a baked size as it is, never scaled.
    /// </summary>
    /// <returns>The sizes, smallest first, in an array the caller owns.</returns>
    public static int[] DefaultSizes() => [.. UsualSizes];

    /// <summary>Bakes an icon.</summary>
    /// <param name="source">The bytes of the source file.</param>
    /// <param name="declaration">What the layout declares for the icon.</param>
    /// <param name="target">The end point to bake for.</param>
    /// <param name="cancellationToken">Cancels the bake.</param>
    /// <returns>The baked icon, or why it could not be.</returns>
    public static BakeResult Bake(ReadOnlyMemory<byte> source, IconDeclaration declaration, BakeTarget target, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(declaration);
        if (source.IsEmpty)
        {
            return BakeResult.Failed(BakeStatus.Empty, "the file has no bytes");
        }

        if (target == BakeTarget.None)
        {
            return BakeResult.Failed(BakeStatus.Refused, "there is no end point to bake for");
        }

        if (!TrySizes(declaration.Sizes, out var sizes, out var message))
        {
            return BakeResult.Failed(BakeStatus.Refused, message);
        }

        var svg = declaration.Kind switch
        {
            "svg" => true,
            "bitmap" => false,
            _ => SvgText.IsSvg(source.Span),
        };
        var mask = declaration.Tint.Length > 0 ? declaration.Tint == "true" : svg;
        try
        {
            var baked = svg ? BakeSvg(source, mask, sizes, target, cancellationToken) : BakeBitmap(source, mask, sizes, target, cancellationToken);
            return baked is null
                ? BakeResult.Failed(BakeStatus.Refused, "the SVG uses currentColor, which only a mask follows; declare it with \"tint\": true")
                : new(BakeStatus.Baked, baked, string.Empty);
        }
        catch (Exception problem) when (problem is not (OperationCanceledException or OutOfMemoryException))
        {
            // Every codec refuses a file it cannot read in its own way, so any failure of the read is the file's.
            // The first cause says what failed; an outer exception such as a type initializer's only says where.
            return BakeResult.Failed(BakeStatus.Undecodable, problem.GetBaseException().Message);
        }
    }

    /// <summary>Reads the sizes of a declaration.</summary>
    /// <param name="text">The sizes as comma separated numbers, or empty for the usual ones.</param>
    /// <param name="sizes">Receives the sizes, smallest first.</param>
    /// <param name="message">Receives what is wrong when they are not valid.</param>
    /// <returns><see langword="true"/> when the sizes are valid.</returns>
    public static bool TrySizes(string text, out int[] sizes, out string message)
    {
        sizes = text.Length == 0 ? DefaultSizes() : Parse(text);
        Array.Sort(sizes);
        message = Fault(sizes);
        return message.Length == 0;
    }

    /// <summary>Reads the comma separated numbers a declaration lists; one that is not a whole number reads as zero, which is not a size.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The numbers read, with a zero for each that is not a whole number.</returns>
    private static int[] Parse(string text)
    {
        var list = text.AsSpan();
        var sizes = new int[list.Count(',') + 1];
        var index = 0;
        foreach (var part in list.Split(','))
        {
            sizes[index] = int.TryParse(list[part], out var size) ? size : 0;
            index++;
        }

        return sizes;
    }

    /// <summary>Finds what is wrong with a list of sizes.</summary>
    /// <param name="sizes">The sizes, smallest first.</param>
    /// <returns>What is wrong, or empty when they are valid.</returns>
    private static string Fault(int[] sizes)
    {
        foreach (var size in sizes)
        {
            if (size < LeastSize || size > BakedLayout.MostSize)
            {
                return $"sizes are whole numbers from {LeastSize} to {BakedLayout.MostSize}";
            }
        }

        for (var i = 1; i < sizes.Length; i++)
        {
            if (sizes[i] == sizes[i - 1])
            {
                return "a size is listed twice";
            }
        }

        return sizes.Length > BakedLayout.MostLevels ? $"at most {BakedLayout.MostLevels} sizes can be baked" : string.Empty;
    }

    /// <summary>Gets the sizes the controls draw at the common display scales, and their doubles.</summary>
    /// <returns>The sizes, smallest first.</returns>
    private static int[] MakeUsualSizes()
    {
        var sizes = new SortedSet<int>();
        foreach (var scale in CommonScales)
        {
            var side = ControlMetrics.For(scale).IconSize;
            _ = sizes.Add(side);
            _ = sizes.Add(side << 1);
        }

        return [.. sizes];
    }

    /// <summary>Draws an SVG at each size straight into the baked bytes, through one buffer that all the sizes share.</summary>
    /// <param name="source">The document.</param>
    /// <param name="mask">Whether the icon is a mask.</param>
    /// <param name="sizes">The sizes, smallest first.</param>
    /// <param name="target">The end point.</param>
    /// <param name="cancellationToken">Cancels the drawing.</param>
    /// <returns>The baked bytes, or <see langword="null"/> when the document uses <c>currentColor</c> and is not a mask.</returns>
    private static byte[]? BakeSvg(ReadOnlyMemory<byte> source, bool mask, int[] sizes, BakeTarget target, CancellationToken cancellationToken)
    {
        var text = SvgText.Decompress(source, cancellationToken);
        var uses = SvgText.UsesCurrentColor(text.Span);
        if (uses && !mask)
        {
            return null;
        }

        var document = uses ? new ReadOnlyMemory<byte>(SvgText.BlackenCurrentColor(text.Span)) : text;
        var baked = Allocate(sizes, mask, target);
        var rented = ArrayPool<byte>.Shared.Rent(sizes[^1] * sizes[^1] * PixelBytes);
        try
        {
            for (var i = 0; i < sizes.Length; i++)
            {
                var pixels = rented.AsSpan(0, sizes[i] * sizes[i] * PixelBytes);
                SvgRenderer.Render(document, new(sizes[i], sizes[i]), pixels, cancellationToken);

                // HyperCodecs draws RGBA, and surfaces hold premultiplied BGRA.
                ImageAlpha.PremultiplySwapRedBlue(pixels, pixels);
                WriteRows(pixels, BakedLayout.ReadLevel(baked, i), mask, baked);
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(rented);
        }

        return Seal(baked, sizes.Length, mask, target);
    }

    /// <summary>Decodes a picture and scales it to each size straight into the baked bytes, through one buffer that all the sizes share.</summary>
    /// <param name="source">The picture's bytes.</param>
    /// <param name="mask">Whether the icon is a mask.</param>
    /// <param name="sizes">The sizes, smallest first.</param>
    /// <param name="target">The end point.</param>
    /// <param name="cancellationToken">Cancels the decoding.</param>
    /// <returns>The baked bytes.</returns>
    /// <exception cref="InvalidDataException">The bytes hold no whole picture.</exception>
    private static byte[] BakeBitmap(ReadOnlyMemory<byte> source, bool mask, int[] sizes, BakeTarget target, CancellationToken cancellationToken)
    {
        // The decoder refuses bytes that do not hold a whole picture, so what it gives has all its pixels.
        var picture = ImagePixels.Decode(source, MostPixels, cancellationToken);
        var baked = Allocate(sizes, mask, target);
        var rented = ArrayPool<byte>.Shared.Rent(sizes[^1] * sizes[^1] * PixelBytes);
        try
        {
            for (var i = 0; i < sizes.Length; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var pixels = rented.AsSpan(0, sizes[i] * sizes[i] * PixelBytes);
                Resampler.Fit(picture, sizes[i], pixels);
                WriteRows(pixels, BakedLayout.ReadLevel(baked, i), mask, baked);
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(rented);
        }

        return Seal(baked, sizes.Length, mask, target);
    }

    /// <summary>Makes the baked bytes with their table of sizes written and every row still to be filled.</summary>
    /// <param name="sizes">The sizes.</param>
    /// <param name="mask">Whether the icon is a mask, which keeps only each pixel's opacity.</param>
    /// <param name="target">The end point.</param>
    /// <returns>The bytes.</returns>
    private static byte[] Allocate(int[] sizes, bool mask, BakeTarget target)
    {
        Span<BakedLevel> table = stackalloc BakedLevel[BakedLayout.MostLevels];
        var next = BakedLayout.DataStart(sizes.Length, target);
        for (var i = 0; i < sizes.Length; i++)
        {
            var rowBytes = BakedLayout.RowBytes(sizes[i], mask, target);
            table[i] = new(sizes[i], rowBytes, next);
            next = BakedLayout.Align(next + (rowBytes * sizes[i]), BakedLayout.RowAlignment(target));
        }

        var last = table[sizes.Length - 1];
        var baked = new byte[last.Offset + (last.RowBytes * last.Size)];
        for (var i = 0; i < sizes.Length; i++)
        {
            BakedLayout.WriteLevel(baked.AsSpan(BakedLayout.HeaderBytes + (i * BakedLayout.LevelBytes)), table[i]);
        }

        return baked;
    }

    /// <summary>Writes the header over finished rows, with the identity taken from all the bytes.</summary>
    /// <param name="baked">The baked bytes.</param>
    /// <param name="levelCount">The number of sizes.</param>
    /// <param name="mask">Whether the icon is a mask.</param>
    /// <param name="target">The end point.</param>
    /// <returns>The same bytes.</returns>
    private static byte[] Seal(byte[] baked, int levelCount, bool mask, BakeTarget target)
    {
        BakedLayout.WriteHeader(baked, new(target, mask, levelCount, 0, baked.Length));
        Span<byte> hash = stackalloc byte[SHA256.HashSizeInBytes];
        _ = SHA256.HashData(baked, hash);
        var id = BinaryPrimitives.ReadInt64LittleEndian(hash.Slice(0, IdBytes));
        BakedLayout.WriteHeader(baked, new(target, mask, levelCount, id, baked.Length));
        return baked;
    }

    /// <summary>Writes the rows of one size, with the padding at the end of each.</summary>
    /// <param name="pixels">The tight BGRA pixels.</param>
    /// <param name="level">Where the size goes.</param>
    /// <param name="mask">Whether to keep only each pixel's opacity.</param>
    /// <param name="baked">The baked bytes.</param>
    private static void WriteRows(ReadOnlySpan<byte> pixels, BakedLevel level, bool mask, byte[] baked)
    {
        for (var y = 0; y < level.Size; y++)
        {
            var row = pixels.Slice(y * level.Size * PixelBytes, level.Size * PixelBytes);
            var into = baked.AsSpan(level.Offset + (y * level.RowBytes));
            if (!mask)
            {
                row.CopyTo(into);
                continue;
            }

            for (var x = 0; x < level.Size; x++)
            {
                into[x] = row[(x * PixelBytes) + AlphaAt];
            }
        }
    }
}
