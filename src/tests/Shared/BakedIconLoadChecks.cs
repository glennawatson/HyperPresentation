// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Icons;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Icons;

namespace HyperPresentation.Testing;

/// <summary>
/// Bakes each kind of icon for a render backend, loads it with the icon set, draws every baked size through the backend and reads the frame
/// back. The expected pixels come straight from the baked rows, so a row pitch, an alignment or a channel order the backend reads wrongly
/// shows as a difference.
/// </summary>
internal static class BakedIconLoadChecks
{
    /// <summary>The colour a mask is drawn in; white makes each channel of the result the mask's opacity.</summary>
    private const uint White = 0xFFFFFFFF;

    /// <summary>The colour under the icon.</summary>
    private const uint Black = 0xFF000000;

    /// <summary>The bytes in one pixel.</summary>
    private const int PixelBytes = sizeof(uint);

    /// <summary>Checks a mask, a colour SVG and a PNG at every usual size.</summary>
    /// <param name="under">The backend, already sized to at least the largest usual size.</param>
    /// <param name="target">The baked format the backend reads.</param>
    /// <param name="cancellationToken">Cancels the check.</param>
    /// <returns>One line for each baked size that was not drawn exactly, and the number of sizes drawn.</returns>
    internal static async Task<BakedIconLoadResult> RunAsync(GpuBackendUnderTest under, BakeTarget target, CancellationToken cancellationToken)
    {
        var png = await BakedIconSources.PngAsync(cancellationToken).ConfigureAwait(false);
        var wrong = new List<string>();
        var drawn = Check(under, target, "svg mask", BakedIconSources.MaskSvg, true, wrong, cancellationToken);
        drawn += Check(under, target, "svg picture", BakedIconSources.ColourSvg, false, wrong, cancellationToken);
        drawn += Check(under, target, "png picture", png, false, wrong, cancellationToken);
        return new(drawn, wrong);
    }

    /// <summary>Checks every size of one icon.</summary>
    /// <param name="under">The backend.</param>
    /// <param name="target">The baked format.</param>
    /// <param name="name">What the icon is.</param>
    /// <param name="source">The source's bytes.</param>
    /// <param name="mask">Whether it bakes to a mask.</param>
    /// <param name="wrong">Receives the sizes that differ.</param>
    /// <param name="cancellationToken">Cancels the bake.</param>
    /// <returns>The number of sizes drawn.</returns>
    private static int Check(GpuBackendUnderTest under, BakeTarget target, string name, ReadOnlyMemory<byte> source, bool mask, List<string> wrong, CancellationToken cancellationToken)
    {
        var baked = IconBaker.Bake(source, BakedIconSources.Declaration(name, mask), target, cancellationToken);
        if (baked.Status != BakeStatus.Baked)
        {
            wrong.Add($"{name}: {baked.Message}");
            return 0;
        }

        using var shapes = new ShapeCache(under.Backend.Surfaces);
        using var set = new IconSet(target, shapes);
        using var lease = set.Open(new("Checks.Screen", target, [name], _ => baked.Bytes));
        if (!set.TryGet(name, out var image) || image.IsMask != mask)
        {
            wrong.Add($"{name}: the set did not load it as baked");
            return 0;
        }

        var frame = new byte[under.Size().Width * under.Size().Height * PixelBytes];
        foreach (var level in image.Levels)
        {
            var surface = shapes.Icon(new(image, level.Size, image.ColorFor(White)));
            using (var pass = under.Backend.BeginFrame())
            {
                pass.Clear(Black);
                pass.DrawSurface(surface, new(0, 0, level.Size, level.Size), false);
            }

            under.ReadPixels(frame);
            var differing = Differing(baked.Bytes, level, mask, frame, under.Size().Width);
            if (differing != 0)
            {
                wrong.Add($"{name} at {level.Size}: {differing} pixels differ");
            }
        }

        return image.Levels.Length;
    }

    /// <summary>Counts the pixels of a drawn size that are not the baked row composited over black.</summary>
    /// <param name="baked">The baked bytes.</param>
    /// <param name="level">The size.</param>
    /// <param name="mask">Whether the icon is a mask.</param>
    /// <param name="frame">The frame read back.</param>
    /// <param name="width">The frame's width in pixels.</param>
    /// <returns>The number of pixels that differ.</returns>
    private static int Differing(ReadOnlySpan<byte> baked, in BakedLevel level, bool mask, ReadOnlySpan<byte> frame, int width)
    {
        var differing = 0;
        var pixelBytes = BakedLayout.PixelBytes(mask);
        Span<byte> expected = stackalloc byte[PixelBytes];
        for (var y = 0; y < level.Size; y++)
        {
            var row = baked.Slice(level.Offset + (y * level.RowBytes), level.Size * pixelBytes);
            for (var x = 0; x < level.Size; x++)
            {
                if (mask)
                {
                    expected.Fill(row[x]);
                }
                else
                {
                    row.Slice(x * PixelBytes, PixelBytes).CopyTo(expected);
                }

                expected[^1] = byte.MaxValue;
                if (!frame.Slice(((y * width) + x) * PixelBytes, PixelBytes).SequenceEqual(expected))
                {
                    differing++;
                }
            }
        }

        return differing;
    }
}
