// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperCodecs.Imaging;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Sheets;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Elements;

/// <summary>Draws the grid over the sheets of a <see cref="SheetView"/> and the rulers along its edges. Nothing here allocates.</summary>
internal static class SheetRulerPainter
{
    /// <summary>The least device pixels between two grid lines or ticks, below which they would run together.</summary>
    private const double LeastGap = 4;

    /// <summary>How much of the text colour the grid's lines take, as an opacity.</summary>
    private const uint GridAlpha = 0x50;

    /// <summary>The bits of a colour that are not its opacity.</summary>
    private const uint ColorBits = 0x00FFFFFFU;

    /// <summary>The bit offset of a colour's opacity.</summary>
    private const int AlphaShift = 24;

    /// <summary>How much of the text colour a tick takes.</summary>
    private const double TickMix = 0.6;

    /// <summary>The share of the ruler a short tick crosses.</summary>
    private const double ShortTick = 0.3;

    /// <summary>Draws a grid's lines over one sheet.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="spacing">The sheet units between lines, or 0 for none.</param>
    /// <param name="place">Where the sheet is.</param>
    internal static void Grid(IFramePass pass, ControlLook look, double spacing, in SheetPlace place)
    {
        var step = spacing * place.Scale;
        if (!(step >= LeastGap))
        {
            return;
        }

        var sheet = place.Bounds;
        var line = look.Metrics.Line;
        var color = (look.Palette.Window.FocusDecoration & ColorBits) | (GridAlpha << AlphaShift);
        for (var x = step; x < sheet.Width; x += step)
        {
            pass.FillRect(new(Math.Round(sheet.X + x), sheet.Y, line, sheet.Height), color);
        }

        for (var y = step; y < sheet.Height; y += step)
        {
            pass.FillRect(new(sheet.X, Math.Round(sheet.Y + y), sheet.Width, line), color);
        }
    }

    /// <summary>Draws a view's rulers, measured from the sheet in the middle of it.</summary>
    /// <param name="pass">The frame, clipped to the view.</param>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    internal static void Draw(IFramePass pass, ControlLook look, SheetView view)
    {
        if (view.Ruler is not { IsUsable: true } ruler || view.Layout.Count == 0)
        {
            return;
        }

        var bounds = view.Bounds;
        var place = ElementSheets.PlaceOf(view, Math.Clamp(view.CurrentSheet, 0, view.Layout.Count - 1));
        var thick = (double)look.Metrics.RowHeight;
        var line = look.Metrics.Line;
        var window = look.Palette.Window;
        var edge = Shades.Separator(window);
        pass.FillRect(new(bounds.X, bounds.Y, bounds.Width, thick), window.Background);
        pass.FillRect(new(bounds.X, bounds.Y + thick, thick, bounds.Height - thick), window.Background);
        Across(pass, look, ruler, place, bounds with { X = bounds.X + thick, Width = bounds.Width - thick, Height = thick });
        Down(pass, look, ruler, place, new(bounds.X, bounds.Y + thick, thick, bounds.Height - thick));
        pass.FillRect(new(bounds.X, bounds.Y + thick - line, bounds.Width, line), edge);
        pass.FillRect(new(bounds.X + thick - line, bounds.Y, line, bounds.Height), edge);
    }

    /// <summary>Draws the ticks and labels of the ruler along the top.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="ruler">The ruler.</param>
    /// <param name="place">The sheet it measures.</param>
    /// <param name="strip">The ruler in the window.</param>
    private static void Across(IFramePass pass, ControlLook look, SheetRuler ruler, in SheetPlace place, in LayoutRect strip)
    {
        var divisions = Divisions(ruler, place.Scale);
        var step = ruler.Interval / divisions * place.Scale;
        var line = look.Metrics.Line;
        var ink = Tick(look);
        for (var tick = First(strip.X - place.Bounds.X, step); tick * step <= place.Bounds.Width; tick++)
        {
            var x = Math.Round(place.Bounds.X + (tick * step));
            if (x >= strip.Right)
            {
                break;
            }

            var isLabelled = tick % divisions == 0;
            var height = isLabelled ? strip.Height : strip.Height * ShortTick;
            pass.FillRect(new(x, strip.Bottom - height, line, height), ink);
            if (!isLabelled || tick / divisions >= ruler.Labels.Count)
            {
                continue;
            }

            var room = new LayoutRect(x + line + line, strip.Y, Math.Max(0, (step * divisions) - line - line), strip.Height);
            Labels.Fitted(pass, look, room, ruler.Labels[tick / divisions], look.Palette.Window.Foreground, look.Body);
        }
    }

    /// <summary>Draws the ticks and labels of the ruler down the side.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="ruler">The ruler.</param>
    /// <param name="place">The sheet it measures.</param>
    /// <param name="strip">The ruler in the window.</param>
    private static void Down(IFramePass pass, ControlLook look, SheetRuler ruler, in SheetPlace place, in LayoutRect strip)
    {
        var divisions = Divisions(ruler, place.Scale);
        var step = ruler.Interval / divisions * place.Scale;
        var line = look.Metrics.Line;
        var ink = Tick(look);
        for (var tick = First(strip.Y - place.Bounds.Y, step); tick * step <= place.Bounds.Height; tick++)
        {
            var y = Math.Round(place.Bounds.Y + (tick * step));
            if (y >= strip.Bottom)
            {
                break;
            }

            var isLabelled = tick % divisions == 0;
            var width = isLabelled ? strip.Width : strip.Width * ShortTick;
            pass.FillRect(new(strip.Right - width, y, width, line), ink);
            if (!isLabelled || tick / divisions >= ruler.Labels.Count)
            {
                continue;
            }

            var room = new LayoutRect(strip.X + line, y + line, strip.Width - line - line, Math.Min(look.Metrics.RowHeight, step * divisions));
            Labels.Fitted(pass, look, room, ruler.Labels[tick / divisions], look.Palette.Window.Foreground, look.Body);
        }
    }

    /// <summary>Gets the steps between labelled ticks: the ruler's own, or one where they would run together.</summary>
    /// <param name="ruler">The ruler.</param>
    /// <param name="scale">Device pixels per sheet unit.</param>
    /// <returns>The steps.</returns>
    private static int Divisions(SheetRuler ruler, double scale) => ruler.Interval * scale / ruler.Divisions >= LeastGap ? ruler.Divisions : 1;

    /// <summary>Gets the first tick at or past the start of a strip.</summary>
    /// <param name="start">How far past the sheet's corner the strip starts.</param>
    /// <param name="step">The distance between ticks.</param>
    /// <returns>The tick.</returns>
    private static int First(double start, double step) => (int)Math.Max(0, Math.Ceiling(start / step));

    /// <summary>Gets a tick's colour.</summary>
    /// <param name="look">The look.</param>
    /// <returns>The colour.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private static uint Tick(ControlLook look) => ColorMath.Mix(look.Palette.Window.Background, look.Palette.Window.Foreground, TickMix);
}
