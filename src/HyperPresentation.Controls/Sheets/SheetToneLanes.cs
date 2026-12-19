// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics;

namespace HyperPresentation.Controls.Sheets;

/// <summary>The sums that recolour the pixels of a sheet, for one channel, two pixels or four pixels at a time.</summary>
internal static class SheetToneLanes
{
    /// <summary>The maximum channel value.</summary>
    internal const int ChannelMax = 255;

    /// <summary>The bit offset of red in 0xRRGGBB.</summary>
    internal const int RedShift = 16;

    /// <summary>The bit offset of green in 0xRRGGBB.</summary>
    internal const int GreenShift = 8;

    /// <summary>The bias added before dividing by 255 so the result rounds to nearest.</summary>
    private const ushort DivideBias = 128;

    /// <summary>The shift used by the divide-by-255 approximation.</summary>
    private const int DivideShift = 8;

    /// <summary>The bit offset of a pixel's second 16 bit lane in its 64 bit lane.</summary>
    private const int FirstLane = 16;

    /// <summary>The bit offset of a pixel's third 16 bit lane.</summary>
    private const int SecondLane = 32;

    /// <summary>The bit offset of a pixel's fourth 16 bit lane.</summary>
    private const int ThirdLane = 48;

    /// <summary>The Rec. 601 weight of blue in brightness, out of 256.</summary>
    private const ushort BlueWeight = 29;

    /// <summary>The Rec. 601 weight of green in brightness, out of 256.</summary>
    private const ushort GreenWeight = 150;

    /// <summary>The Rec. 601 weight of red in brightness, out of 256.</summary>
    private const ushort RedWeight = 77;

    /// <summary>The brightness weights of two pixels' B, G, R, A lanes.</summary>
    private static readonly Vector128<ushort> TwoPixelWeights = Vector128.Create<ushort>([BlueWeight, GreenWeight, RedWeight, 0, BlueWeight, GreenWeight, RedWeight, 0]);

    /// <summary>The brightness weights of four pixels' B, G, R, A lanes.</summary>
    private static readonly Vector256<ushort> LumaWeights = Vector256.Create(TwoPixelWeights, TwoPixelWeights);

    /// <summary>Masks the low 16 bit lane of each 64 bit pixel.</summary>
    private static readonly Vector256<ulong> LowLane = Vector256.Create((ulong)ushort.MaxValue);

    /// <summary>Selects the alpha lanes, which are kept as they are.</summary>
    private static readonly Vector256<ushort> AlphaLanes = Vector256.Create(0, 0, 0, ushort.MaxValue, 0, 0, 0, ushort.MaxValue, 0, 0, 0, ushort.MaxValue, 0, 0, 0, ushort.MaxValue);

    /// <summary>Gets a pixel's brightness.</summary>
    /// <param name="blue">The blue channel.</param>
    /// <param name="green">The green channel.</param>
    /// <param name="red">The red channel.</param>
    /// <returns>The brightness, from 0 to 255.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int Brightness(byte blue, byte green, byte red) => ((blue * BlueWeight) + (green * GreenWeight) + (red * RedWeight)) >> DivideShift;

    /// <summary>Adds a channel's offset from the pixel's brightness back onto the toned brightness, so hue survives.</summary>
    /// <param name="toned">The toned brightness for this channel.</param>
    /// <param name="value">The channel value.</param>
    /// <param name="luma">The pixel's brightness.</param>
    /// <returns>The toned channel.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static byte Shift(byte toned, byte value, int luma) => (byte)Math.Clamp(toned + value - luma, 0, ChannelMax);

    /// <summary>Fills one channel's table with a linear ramp from ink (0) to paper (255).</summary>
    /// <param name="table">The channel's table.</param>
    /// <param name="paper">The paper channel value.</param>
    /// <param name="ink">The ink channel value.</param>
    internal static void Fill(Span<byte> table, uint paper, uint ink)
    {
        for (var value = 0; value < table.Length; value++)
        {
            var sum = (int)((ink * (uint)(ChannelMax - value)) + (paper * (uint)value) + DivideBias);
            table[value] = (byte)((sum + (sum >> DivideShift)) >> DivideShift);
        }
    }

    /// <summary>Builds lane weights repeating B, G, R, A for one colour.</summary>
    /// <param name="rgb">The colour as 0xRRGGBB.</param>
    /// <param name="alpha">The alpha weight.</param>
    /// <returns>The lanes.</returns>
    internal static Vector256<ushort> Lanes(uint rgb, ushort alpha)
    {
        var blue = (ushort)(rgb & ChannelMax);
        var green = (ushort)((rgb >> GreenShift) & ChannelMax);
        var red = (ushort)((rgb >> RedShift) & ChannelMax);
        return Vector256.Create(blue, green, red, alpha, blue, green, red, alpha, blue, green, red, alpha, blue, green, red, alpha);
    }

    /// <summary>Tones two pixels held as eight 16 bit B, G, R, A lanes.</summary>
    /// <param name="value">The channel values.</param>
    /// <param name="ink">The ink weight of each lane.</param>
    /// <param name="paper">The paper weight of each lane.</param>
    /// <returns>The toned values.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static Vector128<ushort> Blend(Vector128<ushort> value, Vector128<ushort> ink, Vector128<ushort> paper)
    {
        var weighted = (value * TwoPixelWeights).AsUInt64();
        var total = (weighted + (weighted >>> FirstLane) + (weighted >>> SecondLane) + (weighted >>> ThirdLane)) & LowLane.GetLower();
        var low = total >>> DivideShift;
        var luma = (low | (low << FirstLane) | (low << SecondLane) | (low << ThirdLane)).AsUInt16();

        var max = Vector128.Create((ushort)ChannelMax);
        var sum = (ink * (max - luma)) + (paper * luma) + Vector128.Create(DivideBias);
        var toned = (sum + (sum >>> DivideShift)) >>> DivideShift;
        var shifted = Vector128.Min(Vector128.Max(toned.AsInt16() + value.AsInt16() - luma.AsInt16(), Vector128<short>.Zero), max.AsInt16()).AsUInt16();
        return Vector128.ConditionalSelect(AlphaLanes.GetLower(), value, shifted);
    }

    /// <summary>Tones four pixels held as sixteen 16 bit B, G, R, A lanes.</summary>
    /// <param name="value">The channel values.</param>
    /// <param name="ink">The ink weight of each lane.</param>
    /// <param name="paper">The paper weight of each lane.</param>
    /// <returns>The toned values.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static Vector256<ushort> Blend(Vector256<ushort> value, Vector256<ushort> ink, Vector256<ushort> paper)
    {
        // Brightness: a pixel's four weighted 16 bit lanes fill one 64 bit lane, so shifts sum them into the low 16 bits
        // (carries only move upwards) and spread the result back to all four lanes, with no shuffles.
        var weighted = (value * LumaWeights).AsUInt64();
        var total = (weighted + (weighted >>> FirstLane) + (weighted >>> SecondLane) + (weighted >>> ThirdLane)) & LowLane;
        var low = total >>> DivideShift;
        var luma = (low | (low << FirstLane) | (low << SecondLane) | (low << ThirdLane)).AsUInt16();

        var max = Vector256.Create((ushort)ChannelMax);
        var sum = (ink * (max - luma)) + (paper * luma) + Vector256.Create(DivideBias);
        var toned = (sum + (sum >>> DivideShift)) >>> DivideShift;
        var shifted = Vector256.Min(Vector256.Max(toned.AsInt16() + value.AsInt16() - luma.AsInt16(), Vector256<short>.Zero), max.AsInt16()).AsUInt16();
        return Vector256.ConditionalSelect(AlphaLanes, value, shifted);
    }
}
