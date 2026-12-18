// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Icons;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Fuzzes <see cref="IconRaster.TintRow"/>, <see cref="BakeTargets"/> and the records that describe baked icons.</summary>
public sealed class IconRasterFuzzTests
{
    /// <summary>The most mask bytes a case draws.</summary>
    private const int MostMask = 100;

    /// <summary>The most spare pixels a case leaves after the mask.</summary>
    private const int MostSpare = 4;

    /// <summary>The value the pixels start with, so a write beyond the mask shows.</summary>
    private const byte Untouched = 0xA5;

    /// <summary>The number of bytes in a pixel.</summary>
    private const int PixelBytes = 4;

    /// <summary>The place of green in a pixel.</summary>
    private const int GreenAt = 1;

    /// <summary>The place of red in a pixel.</summary>
    private const int RedAt = 2;

    /// <summary>The place of alpha in a pixel.</summary>
    private const int AlphaAt = 3;

    /// <summary>The largest value of a channel.</summary>
    private const int ChannelMost = 255;

    /// <summary>The mask that clears the alpha of a colour.</summary>
    private const uint ColorOnly = 0x00FFFFFFU;

    /// <summary>The bits a channel is shifted by to reach red.</summary>
    private const int RedShift = 16;

    /// <summary>The bits a channel is shifted by to reach green.</summary>
    private const int GreenShift = 8;

    /// <summary>The bits a channel is shifted by to reach alpha.</summary>
    private const int AlphaShift = 24;

    /// <summary>Gets the masks, as rows of coverage bytes.</summary>
    private static Gen<byte[]> Masks { get; } = Gen.Byte.Array[0, MostMask];

    /// <summary>Verifies that a row is tinted to the premultiplied pixels a plain version works out, and no byte past the mask changes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task TintRow_AnyMaskAndColor_MatchesThePlainVersionAndTouchesNothingElse()
    {
        var checkedCases = 0;
        Gen.Select(Masks, Gen.Int[0, MostSpare], Gen.UInt).Sample(
            (mask, spare, argb) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var pixels = new byte[(mask.Length + spare) * PixelBytes];
                Array.Fill(pixels, Untouched);

                IconRaster.TintRow(mask, pixels, argb);

                return Matches(mask, pixels, argb) && Array.TrueForAll(pixels[(mask.Length * PixelBytes)..], static value => value == Untouched);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a row with no room for four bytes of each mask byte is refused, naming the pixels, and is left as it was.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task TintRow_PixelsTooShortForTheMask_AreRefusedAndLeftAlone()
    {
        var refused = 0;
        Gen.Select(Gen.Byte.Array[1, MostMask], Gen.UInt).Sample(
            (mask, argb) =>
            {
                var pixels = new byte[(mask.Length * PixelBytes) - 1];
                Array.Fill(pixels, Untouched);
                try
                {
                    IconRaster.TintRow(mask, pixels, argb);
                    return false;
                }
                catch (ArgumentException error) when (error.ParamName == "bgra")
                {
                    _ = Interlocked.Increment(ref refused);
                    return Array.TrueForAll(pixels, static value => value == Untouched);
                }
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(refused).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a clear colour draws nothing and an empty mask changes nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task TintRow_ClearColorOrEmptyMask_DrawsNothing()
    {
        var checkedCases = 0;
        Gen.Select(Masks, Gen.UInt).Sample(
            (mask, argb) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var clear = new byte[mask.Length * PixelBytes];
                Array.Fill(clear, Untouched);
                IconRaster.TintRow(mask, clear, argb & ColorOnly);

                var empty = new byte[PixelBytes];
                Array.Fill(empty, Untouched);
                IconRaster.TintRow([], empty, argb);

                return Array.TrueForAll(clear, static value => value == 0) && Array.TrueForAll(empty, static value => value == Untouched);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that every back end gives its own bake target, and a kind that is not defined gives the CPU target.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task ForBackend_AnyKind_GivesTheTargetOfThatBackend()
    {
        Gen.Int.Select(static number => (RenderBackendKind)number).Sample(
            static kind => BakeTargets.ForBackend(kind) == ExpectedTarget(kind),
            iter: FuzzCounts.Iterations);

        foreach (var kind in Enum.GetValues<RenderBackendKind>())
        {
            await Assert.That(BakeTargets.ForBackend(kind)).IsEqualTo(ExpectedTarget(kind));
        }
    }

    /// <summary>Verifies that the baked header and level records read back what they were given, equal when alike, and that a changed part makes them differ.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task BakedRecords_AnyValues_ReadBackAndCompareByValue()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int, Gen.Int, Gen.Int, Gen.Long, Gen.Bool).Sample(
            (size, rowBytes, offset, id, isMask) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var level = new BakedLevel(size, rowBytes, offset);
                var header = new BakedHeader(BakeTarget.Cpu, isMask, size, id, offset);
                return level.Size == size && level.RowBytes == rowBytes && level.Offset == offset
                    && level == new BakedLevel(size, rowBytes, offset)
                    && level != level with { Size = unchecked(size + 1) }
                    && header.Target == BakeTarget.Cpu && header.IsMask == isMask && header.LevelCount == size && header.Id == id && header.Length == offset
                    && header == new BakedHeader(BakeTarget.Cpu, isMask, size, id, offset)
                    && header != header with { Id = unchecked(id + 1) };
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Works out a tinted row the plain way.</summary>
    /// <param name="mask">The coverage bytes.</param>
    /// <param name="pixels">The pixels, four bytes of blue, green, red and alpha for each mask byte.</param>
    /// <param name="argb">The colour.</param>
    /// <returns>Whether every pixel is premultiplied from its coverage.</returns>
    private static bool Matches(byte[] mask, byte[] pixels, uint argb)
    {
        var red = (int)((argb >> RedShift) & ChannelMost);
        var green = (int)((argb >> GreenShift) & ChannelMost);
        var blue = (int)(argb & ChannelMost);
        var opacity = (int)(argb >> AlphaShift);
        for (var i = 0; i < mask.Length; i++)
        {
            var alpha = mask[i] * opacity / ChannelMost;
            var at = i * PixelBytes;
            if (pixels[at] != blue * alpha / ChannelMost
                || pixels[at + GreenAt] != green * alpha / ChannelMost
                || pixels[at + RedAt] != red * alpha / ChannelMost
                || pixels[at + AlphaAt] != alpha)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Gives the bake target a back end is expected to bake for.</summary>
    /// <param name="kind">The back end.</param>
    /// <returns>The target.</returns>
    private static BakeTarget ExpectedTarget(RenderBackendKind kind)
    {
        switch (kind)
        {
            case RenderBackendKind.Direct3D11:
            {
                return BakeTarget.Direct3D11;
            }

            case RenderBackendKind.Metal:
            {
                return BakeTarget.Metal;
            }

            case RenderBackendKind.Vulkan:
            {
                return BakeTarget.Vulkan;
            }

            default:
            {
                return kind == RenderBackendKind.Direct3D12 ? BakeTarget.Direct3D12 : BakeTarget.Cpu;
            }
        }
    }
}
