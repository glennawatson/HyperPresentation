// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Shapes;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Painting;

/// <summary>
/// Draws a busy indicator: a ring of dots in the accent, the brightest one turning once a second. The dots use a few fixed
/// shades, so the cached shapes stay few however long it turns.
/// </summary>
public static class BusyPainter
{
    /// <summary>The fewest pixels across a dot, so a small ring still shows its dots.</summary>
    public static readonly int LeastDot = 2;

    /// <summary>The dots of the ring, which is also the number of shades.</summary>
    private const int Dots = 8;

    /// <summary>The turns of the ring each second.</summary>
    private const double TurnsPerSecond = 1;

    /// <summary>The parts of the ring's side a dot is.</summary>
    private const int DotParts = 5;

    /// <summary>The faintest dot's alpha.</summary>
    private const double Faintest = 0.2;

    /// <summary>The icon sizes the ring is across.</summary>
    private const double RingIcons = 1.5;

    /// <summary>Measures a busy indicator.</summary>
    /// <param name="look">The look.</param>
    /// <returns>The size.</returns>
    public static ControlSize Measure(ControlLook look)
    {
        ArgumentNullException.ThrowIfNull(look);
        var side = Math.Ceiling(look.Metrics.IconSize * RingIcons);
        return new(side, Math.Max(side, look.Metrics.RowHeight));
    }

    /// <summary>Draws a busy indicator at a moment.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The indicator.</param>
    /// <param name="seconds">The moment, in seconds; with reduced motion the ring holds still.</param>
    public static void Draw(IFramePass pass, ControlLook look, in LayoutRect bounds, double seconds)
    {
        ArgumentNullException.ThrowIfNull(look);
        var side = Math.Ceiling(look.Metrics.IconSize * RingIcons);
        var dot = Math.Max(LeastDot, Math.Round(side / DotParts));
        var centreX = bounds.X + (side * Ink.Half);
        var centreY = bounds.Y + (bounds.Height * Ink.Half);
        var radius = (side - dot) * Ink.Half;
        var lead = look.ReduceMotion ? 0 : (int)Math.Floor(seconds * TurnsPerSecond * Dots) % Dots;
        for (var i = 0; i < Dots; i++)
        {
            var angle = Math.Tau * i / Dots;
            var alpha = 1 - ((1 - Faintest) * ((lead - i + Dots) % Dots) / (Dots - 1));
            var x = Math.Round(centreX + (radius * Math.Sin(angle)) - (dot * Ink.Half));
            var y = Math.Round(centreY - (radius * Math.Cos(angle)) - (dot * Ink.Half));
            ShapePainter.Fill(pass, look.Shapes, new(x, y, dot, dot), (int)dot >> 1, ColorMath.WithAlpha(look.Palette.Accent, alpha));
        }
    }
}
