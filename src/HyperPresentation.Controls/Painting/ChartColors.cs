// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperCodecs.Imaging;
using HyperPresentation.Controls.Theming;

namespace HyperPresentation.Controls.Painting;

/// <summary>The colours and line width of a chart, all drawn from the look's palette so a chart follows the theme.</summary>
public static class ChartColors
{
    /// <summary>How far each lap through the palette's hues moves its colours towards the text or the background, so a long list of series stays apart.</summary>
    private const double LapMix = 0.3;

    /// <summary>How much of the series colour fills the space under an area.</summary>
    private const double AreaAlpha = 0.25;

    /// <summary>Gets the colour of a series: the palette's hues in turn, and on each further lap the same hues pulled alternately towards the text and the background.</summary>
    /// <param name="look">The look.</param>
    /// <param name="index">The series' place, from 0.</param>
    /// <param name="faded">Whether the chart is disabled.</param>
    /// <returns>The colour, as 0xAARRGGBB.</returns>
    public static uint Series(ControlLook look, int index, bool faded)
    {
        ArgumentNullException.ThrowIfNull(look);
        var hues = look.Palette.AvatarHues;
        var view = look.Palette.View;
        var lap = Math.DivRem(Math.Max(index, 0), hues.Count, out var place);
        var color = hues[place];
        if (lap > 0)
        {
            color = ColorMath.Mix(color, (lap & 1) == 1 ? view.Foreground : view.Background, LapMix);
        }

        return faded ? Shades.Fade(color, view.Background) : color;
    }

    /// <summary>Gets the colour of the area under a line.</summary>
    /// <param name="color">The line's colour.</param>
    /// <returns>The see-through fill colour.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static uint AreaOf(uint color) => ColorMath.WithAlpha(color, AreaAlpha);

    /// <summary>Gets the colour of the grid lines.</summary>
    /// <param name="look">The look.</param>
    /// <returns>The colour.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static uint Grid(ControlLook look)
    {
        ArgumentNullException.ThrowIfNull(look);
        return Shades.Separator(look.Palette.View);
    }

    /// <summary>Gets a number that changes whenever one of the colours or the line width does, so a picture drawn in them knows when it is out of date.</summary>
    /// <param name="look">The look.</param>
    /// <param name="faded">Whether the chart is disabled.</param>
    /// <returns>The number.</returns>
    public static uint Key(ControlLook look, bool faded)
    {
        ArgumentNullException.ThrowIfNull(look);
        var hues = look.Palette.AvatarHues;
        var view = look.Palette.View;
        return (uint)HashCode.Combine(view.Background, view.Foreground, hues[0], hues[hues.Count - 1], look.Metrics.Line, faded);
    }

    /// <summary>Gets the width of a chart's lines.</summary>
    /// <param name="look">The look.</param>
    /// <returns>The width in device pixels.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float StrokeOf(ControlLook look)
    {
        ArgumentNullException.ThrowIfNull(look);
        return Math.Max(look.Metrics.Line + look.Metrics.Line, look.Metrics.Line + 1);
    }
}
