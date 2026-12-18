// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Core.Rendering;

namespace HyperPresentation.Controls.Painting;

/// <summary>
/// Fills the pixels of the colour chooser's surfaces: the squares, the wheel, the bars. Each writes whole opaque or premultiplied
/// BGRA pixels, which are the same as a 0xAARRGGBB number on a little-endian machine, straight into a locked surface, so drawing
/// again only blits the finished surface.
/// </summary>
public static class ColorRasters
{
    /// <summary>The largest level of one channel.</summary>
    private const float ChannelMax = 255;

    /// <summary>The degrees of a full turn of the hue.</summary>
    private const float FullTurn = 360;

    /// <summary>Added to a level before it is cut to a whole number, so that it rounds.</summary>
    private const float Rounding = 0.5F;

    /// <summary>The number of halves in a whole.</summary>
    private const float Two = 2;

    /// <summary>The lightness of a pure hue.</summary>
    private const float HalfLight = 0.5F;

    /// <summary>The degrees in half a turn, for turning radians into degrees.</summary>
    private const float HalfTurn = 180;

    /// <summary>The bits to move red up to its place in a colour.</summary>
    private const int RedShift = 16;

    /// <summary>The bits to move green up to its place in a colour.</summary>
    private const int GreenShift = 8;

    /// <summary>The bits to move alpha up to its place in a colour.</summary>
    private const int AlphaShift = 24;

    /// <summary>The bits of one channel.</summary>
    private const uint ChannelMask = 0xFF;

    /// <summary>The bytes of a pixel.</summary>
    private const int PixelBytes = 4;

    /// <summary>Fills a surface with the square of one hue in hue, saturation and value: saturation rises from left to right and value falls from top to bottom.</summary>
    /// <param name="target">The surface's pixels.</param>
    /// <param name="hue">The hue in degrees.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Square(RenderTarget target, float hue) => Square(target, hue, ColorModel.Hsv);

    /// <summary>Fills a surface with the square of one hue: saturation rises from left to right, and value or lightness falls from top to bottom.</summary>
    /// <param name="target">The surface's pixels.</param>
    /// <param name="hue">The hue in degrees.</param>
    /// <param name="model">The model; lightness for <see cref="ColorModel.Hsl"/>, value for any other.</param>
    public static void Square(RenderTarget target, float hue, ColorModel model)
    {
        var pure = HsvColors.ToPure(hue);
        var red = Share(pure >> RedShift);
        var green = Share(pure >> GreenShift);
        var blue = Share(pure);
        var lastColumn = Math.Max(1, target.Width - 1);
        var lastRow = Math.Max(1, target.Height - 1);
        for (var y = 0; y < target.Height; y++)
        {
            var level = 1 - (y / (float)lastRow);
            var row = MemoryMarshal.Cast<byte, uint>(target.Pixels.Slice(y * target.Stride, target.Width * PixelBytes));
            for (var x = 0; x < row.Length; x++)
            {
                var saturation = x / (float)lastColumn;
                var chroma = model == ColorModel.Hsl ? (1 - MathF.Abs((Two * level) - 1)) * saturation : level * saturation;
                var floor = model == ColorModel.Hsl ? level - (chroma / Two) : level - chroma;
                row[x] = Pixel(ChannelMax, (floor + (chroma * red)) * ChannelMax, (floor + (chroma * green)) * ChannelMax, (floor + (chroma * blue)) * ChannelMax);
            }
        }
    }

    /// <summary>Fills a surface with the plane of red and green at one level of blue: red rises from left to right and green from bottom to top.</summary>
    /// <param name="target">The surface's pixels.</param>
    /// <param name="blue">The level of blue, from 0 to 255.</param>
    public static void RgbPlane(RenderTarget target, uint blue)
    {
        var lastColumn = Math.Max(1, target.Width - 1);
        var lastRow = Math.Max(1, target.Height - 1);
        var level = Math.Min(blue, (uint)ChannelMax);
        for (var y = 0; y < target.Height; y++)
        {
            var green = (1 - (y / (float)lastRow)) * ChannelMax;
            var row = MemoryMarshal.Cast<byte, uint>(target.Pixels.Slice(y * target.Stride, target.Width * PixelBytes));
            for (var x = 0; x < row.Length; x++)
            {
                row[x] = Pixel(ChannelMax, x / (float)lastColumn * ChannelMax, green, level);
            }
        }
    }

    /// <summary>
    /// Fills a surface with a colour wheel as a disc that fills it: the hue goes round it from red on the right, clockwise, and the
    /// saturation rises from the middle to the rim. It is drawn at full value, or half lightness, so a darker or lighter wheel is the
    /// same pixels with black or white laid over them. Outside the disc the pixels are clear.
    /// </summary>
    /// <param name="target">The surface's pixels.</param>
    /// <param name="model">The model; half lightness for <see cref="ColorModel.Hsl"/>, full value for any other.</param>
    public static void Wheel(RenderTarget target, ColorModel model)
    {
        var radius = Math.Min(target.Width, target.Height) / Two;
        var middleX = target.Width / Two;
        var middleY = target.Height / Two;
        for (var y = 0; y < target.Height; y++)
        {
            var row = MemoryMarshal.Cast<byte, uint>(target.Pixels.Slice(y * target.Stride, target.Width * PixelBytes));
            for (var x = 0; x < row.Length; x++)
            {
                row[x] = WheelPixel(x + Rounding - middleX, y + Rounding - middleY, radius, model);
            }
        }
    }

    /// <summary>Fills a surface with the hue bar: every hue from red at the left round to red at the right, the same down every row.</summary>
    /// <param name="target">The surface's pixels.</param>
    public static void HueBar(RenderTarget target)
    {
        var first = MemoryMarshal.Cast<byte, uint>(target.Pixels[..(target.Width * PixelBytes)]);
        var last = Math.Max(1, target.Width - 1);
        for (var x = 0; x < first.Length; x++)
        {
            first[x] = HsvColors.ToPure(x / (float)last * FullTurn);
        }

        CopyDown(target);
    }

    /// <summary>Fills a surface with the bar of value or lightness: black at the left, the colour in the middle or at the right, and for lightness white at the right.</summary>
    /// <param name="target">The surface's pixels.</param>
    /// <param name="rgb">The colour of the hue and saturation at full value, or at half lightness, as RGB.</param>
    /// <param name="model">The model; lightness for <see cref="ColorModel.Hsl"/>, value for any other.</param>
    public static void LevelBar(RenderTarget target, uint rgb, ColorModel model)
    {
        var red = (rgb >> RedShift) & ChannelMask;
        var green = (rgb >> GreenShift) & ChannelMask;
        var blue = rgb & ChannelMask;
        var first = MemoryMarshal.Cast<byte, uint>(target.Pixels[..(target.Width * PixelBytes)]);
        var last = Math.Max(1, target.Width - 1);
        for (var x = 0; x < first.Length; x++)
        {
            var level = x / (float)last;
            first[x] = model == ColorModel.Hsl
                ? Pixel(ChannelMax, Lighten(red, level), Lighten(green, level), Lighten(blue, level))
                : Pixel(ChannelMax, level * red, level * green, level * blue);
        }

        CopyDown(target);
    }

    /// <summary>Fills a surface with the bar of blue: no blue at the left to all of it at the right, with the red and green of a colour.</summary>
    /// <param name="target">The surface's pixels.</param>
    /// <param name="rgb">The colour whose red and green the bar keeps, as RGB.</param>
    public static void BlueBar(RenderTarget target, uint rgb)
    {
        var red = (rgb >> RedShift) & ChannelMask;
        var green = (rgb >> GreenShift) & ChannelMask;
        var first = MemoryMarshal.Cast<byte, uint>(target.Pixels[..(target.Width * PixelBytes)]);
        var last = Math.Max(1, target.Width - 1);
        for (var x = 0; x < first.Length; x++)
        {
            first[x] = Pixel(ChannelMax, red, green, x / (float)last * ChannelMax);
        }

        CopyDown(target);
    }

    /// <summary>Fills a surface with the alpha bar: the colour fading from clear at the left to solid at the right, the same down every row.</summary>
    /// <param name="target">The surface's pixels.</param>
    /// <param name="rgb">The colour, as RGB; its alpha is not read.</param>
    public static void AlphaBar(RenderTarget target, uint rgb)
    {
        var red = (rgb >> RedShift) & ChannelMask;
        var green = (rgb >> GreenShift) & ChannelMask;
        var blue = rgb & ChannelMask;
        var first = MemoryMarshal.Cast<byte, uint>(target.Pixels[..(target.Width * PixelBytes)]);
        var last = Math.Max(1, target.Width - 1);
        for (var x = 0; x < first.Length; x++)
        {
            var alpha = x / (float)last;
            first[x] = Pixel(alpha * ChannelMax, alpha * red, alpha * green, alpha * blue);
        }

        CopyDown(target);
    }

    /// <summary>Copies a surface's first row to every row under it.</summary>
    /// <param name="target">The surface's pixels.</param>
    private static void CopyDown(RenderTarget target)
    {
        var first = target.Pixels[..(target.Width * PixelBytes)];
        for (var y = 1; y < target.Height; y++)
        {
            first.CopyTo(target.Pixels.Slice(y * target.Stride, first.Length));
        }
    }

    /// <summary>Gets the pixel of the wheel at a place from its middle.</summary>
    /// <param name="across">How far right of the middle the pixel's centre is.</param>
    /// <param name="down">How far below the middle it is.</param>
    /// <param name="radius">The wheel's radius.</param>
    /// <param name="model">The model.</param>
    /// <returns>The pixel, premultiplied, and clear outside the wheel.</returns>
    private static uint WheelPixel(float across, float down, float radius, ColorModel model)
    {
        var distance = MathF.Sqrt((across * across) + (down * down));
        var cover = Math.Clamp(radius + Rounding - distance, 0, 1);
        if (cover <= 0)
        {
            return 0;
        }

        var saturation = Math.Min(distance / radius, 1);
        var hue = MathF.Atan2(down, across) * (HalfTurn / MathF.PI);
        var pure = HsvColors.ToPure(hue);
        var floor = model == ColorModel.Hsl ? HalfLight - (saturation / Two) : 1 - saturation;
        var scale = cover * ChannelMax;
        return Pixel(
            scale,
            (floor + (saturation * Share(pure >> RedShift))) * scale,
            (floor + (saturation * Share(pure >> GreenShift))) * scale,
            (floor + (saturation * Share(pure))) * scale);
    }

    /// <summary>Gets a channel of a pure hue as a share from 0 to 1.</summary>
    /// <param name="shifted">The colour moved down so the channel is the lowest byte.</param>
    /// <returns>The share.</returns>
    private static float Share(uint shifted) => (shifted & ChannelMask) / ChannelMax;

    /// <summary>Gets a channel at a lightness: scaled up from black to the channel at half lightness, then on to white.</summary>
    /// <param name="channel">The channel at half lightness, from 0 to 255.</param>
    /// <param name="level">The lightness, from 0 to 1.</param>
    /// <returns>The level, from 0 to 255.</returns>
    private static float Lighten(uint channel, float level) =>
        level <= HalfLight ? Two * level * channel : channel + (((Two * level) - 1) * (ChannelMax - channel));

    /// <summary>Packs levels from 0 to 255 into a BGRA pixel.</summary>
    /// <param name="alpha">Alpha.</param>
    /// <param name="red">Red, already scaled by the alpha for a premultiplied pixel.</param>
    /// <param name="green">Green.</param>
    /// <param name="blue">Blue.</param>
    /// <returns>The pixel.</returns>
    private static uint Pixel(float alpha, float red, float green, float blue) =>
        ((uint)(alpha + Rounding) << AlphaShift) | ((uint)(red + Rounding) << RedShift) | ((uint)(green + Rounding) << GreenShift) | (uint)(blue + Rounding);
}
