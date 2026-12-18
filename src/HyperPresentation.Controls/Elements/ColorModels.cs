// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Theming;

namespace HyperPresentation.Controls.Elements;

/// <summary>Moves a <see cref="ColorEditor"/>'s colour to and from the shares its area and bar move, for each <see cref="ColorModel"/>.</summary>
public static class ColorModels
{
    /// <summary>The degrees of a full turn of the hue.</summary>
    private const float FullTurn = 360;

    /// <summary>The largest level of one channel.</summary>
    private const float ChannelMax = 255;

    /// <summary>The lightness of a pure hue.</summary>
    private const float HalfLight = 0.5F;

    /// <summary>The bits to move red up to its place in a colour.</summary>
    private const int RedShift = 16;

    /// <summary>The bits to move green up to its place in a colour.</summary>
    private const int GreenShift = 8;

    /// <summary>The bits to move alpha up to its place in a colour.</summary>
    private const int AlphaShift = 24;

    /// <summary>The bits of one channel.</summary>
    private const uint ChannelMask = 0xFF;

    /// <summary>The bits that hold a colour's red, green and blue.</summary>
    private const uint ColorBits = 0x00FFFFFF;

    /// <summary>Gets whether an editor's area is a wheel: it is asked to be, and its model has a hue to put round it.</summary>
    /// <param name="editor">The editor.</param>
    /// <returns><see langword="true"/> for a wheel.</returns>
    public static bool IsWheel(ColorEditor editor)
    {
        ArgumentNullException.ThrowIfNull(editor);
        return editor.Area == ColorArea.Wheel && editor.Model != ColorModel.Rgb;
    }

    /// <summary>Reads an editor's colour as the shares of its model.</summary>
    /// <param name="editor">The editor.</param>
    /// <returns>The shares.</returns>
    public static ColorPlane PlaneOf(ColorEditor editor)
    {
        ArgumentNullException.ThrowIfNull(editor);
        var hsv = editor.Hsv;
        switch (editor.Model)
        {
            case ColorModel.Rgb:
            {
                var argb = editor.Color;
                return new((argb & ChannelMask) / ChannelMax, ((argb >> RedShift) & ChannelMask) / ChannelMax, ((argb >> GreenShift) & ChannelMask) / ChannelMax);
            }

            case ColorModel.Hsl:
            {
                var hsl = HslColors.FromHsv(hsv);
                return new(hsl.Hue / FullTurn, hsl.Saturation, hsl.Lightness);
            }

            default:
            {
                return new(hsv.Hue / FullTurn, hsv.Saturation, hsv.Value);
            }
        }
    }

    /// <summary>Sets an editor's colour from the shares of its model, as a drag or a key does.</summary>
    /// <param name="editor">The editor.</param>
    /// <param name="plane">The shares, each kept within 0 to 1.</param>
    public static void Apply(ColorEditor editor, ColorPlane plane)
    {
        ArgumentNullException.ThrowIfNull(editor);
        var bar = Math.Clamp(plane.Bar, 0, 1);
        var across = Math.Clamp(plane.Across, 0, 1);
        var up = Math.Clamp(plane.Up, 0, 1);
        switch (editor.Model)
        {
            case ColorModel.Rgb:
            {
                var rgb = ((uint)Math.Round(across * ChannelMax) << RedShift) | ((uint)Math.Round(up * ChannelMax) << GreenShift) | (uint)Math.Round(bar * ChannelMax);
                editor.Apply((uint)editor.Alpha << AlphaShift | rgb);
                break;
            }

            case ColorModel.Hsl:
            {
                editor.Apply(HslColors.ToHsv(new(bar * FullTurn, across, up)), editor.Alpha);
                break;
            }

            default:
            {
                editor.Apply(new(bar * FullTurn, across, up), editor.Alpha);
                break;
            }
        }
    }

    /// <summary>Gets the colour of a bar's or area's pure end for a model: the hue and saturation of the colour at full value, or at half lightness.</summary>
    /// <param name="editor">The editor.</param>
    /// <returns>The colour as RGB with full alpha.</returns>
    public static uint FullColor(ColorEditor editor)
    {
        ArgumentNullException.ThrowIfNull(editor);
        var hsv = editor.Hsv;
        return editor.Model == ColorModel.Hsl
            ? HslColors.ToRgb(new(hsv.Hue, HslColors.FromHsv(hsv).Saturation, HalfLight))
            : HsvColors.ToRgb(hsv with { Value = 1 });
    }

    /// <summary>Gets the word for what the third share is called in a model, in lower case.</summary>
    /// <param name="model">The model.</param>
    /// <returns>The word.</returns>
    public static string LevelWord(ColorModel model) => model == ColorModel.Hsl ? "lightness" : "brightness";

    /// <summary>Gets the word for what the third share is called in a model, with a capital.</summary>
    /// <param name="model">The model.</param>
    /// <returns>The word.</returns>
    public static string LevelTitle(ColorModel model) => model == ColorModel.Hsl ? "Lightness" : "Brightness";

    /// <summary>Sets an editor's alpha, keeping its colour, as a drag or a key on the alpha bar does.</summary>
    /// <param name="editor">The editor.</param>
    /// <param name="alpha">The alpha, from 0 to 255.</param>
    public static void ApplyAlpha(ColorEditor editor, int alpha)
    {
        ArgumentNullException.ThrowIfNull(editor);
        editor.Apply(((uint)Math.Clamp(alpha, 0, (int)ChannelMax) << AlphaShift) | (editor.Color & ColorBits));
    }
}
