// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Elements;

/// <summary>Where a colour wheel is inside the box of its canvas: a disc in the middle, small enough that its handle stays inside the box.</summary>
/// <param name="X">The disc's middle, across.</param>
/// <param name="Y">The disc's middle, down.</param>
/// <param name="Diameter">The disc's width in pixels, which is the side of the surface that holds it.</param>
[DebuggerDisplay("ColorWheel: {X}, {Y}, {Diameter}")]
public readonly record struct ColorWheel(double X, double Y, int Diameter)
{
    /// <summary>The number of halves in a whole.</summary>
    private const double Two = 2;

    /// <summary>The degrees of a full turn.</summary>
    private const double FullTurn = 360;

    /// <summary>The degrees in half a turn, for turning radians into degrees.</summary>
    private const double HalfTurn = 180;

    /// <summary>Gets the disc's radius, which is how far from the middle the handle goes at full saturation.</summary>
    public double Radius => Diameter / Two;

    /// <summary>Gets the wheel of a canvas.</summary>
    /// <param name="bounds">The canvas's box.</param>
    /// <param name="handle">The handle's side.</param>
    /// <returns>The wheel; its diameter is 0 when the box is too small.</returns>
    public static ColorWheel Of(in LayoutRect bounds, double handle) =>
        new(bounds.X + (bounds.Width / Two), bounds.Y + (bounds.Height / Two), (int)Math.Max(0, Math.Floor(Math.Min(bounds.Width, bounds.Height) - handle)));

    /// <summary>Gets the hue at a point, as a share of a turn: 0 to the right of the middle, rising clockwise.</summary>
    /// <param name="x">The point's x.</param>
    /// <param name="y">The point's y.</param>
    /// <returns>The share, from 0 up to but not including 1.</returns>
    public double HueAt(double x, double y)
    {
        var degrees = Math.Atan2(y - Y, x - X) * (HalfTurn / Math.PI);
        var turn = (degrees < 0 ? degrees + FullTurn : degrees) / FullTurn;

        // A point a hair below the right-hand axis is a tiny negative angle whose sum with a full turn rounds up to a whole turn.
        return turn >= 1 ? 0 : turn;
    }

    /// <summary>Gets the saturation at a point: the share of the radius it is from the middle, kept to 1.</summary>
    /// <param name="x">The point's x.</param>
    /// <param name="y">The point's y.</param>
    /// <returns>The share, from 0 to 1.</returns>
    public double SaturationAt(double x, double y) => Radius > 0 ? Math.Min(Math.Sqrt(((x - X) * (x - X)) + ((y - Y) * (y - Y))) / Radius, 1) : 0;

    /// <summary>Gets the box of the handle for a hue and saturation.</summary>
    /// <param name="hue">The hue as a share of a turn.</param>
    /// <param name="saturation">The saturation.</param>
    /// <param name="size">The handle's side.</param>
    /// <returns>The handle's box, centred on its place.</returns>
    public LayoutRect HandleBox(double hue, double saturation, double size)
    {
        var angle = hue * FullTurn / (HalfTurn / Math.PI);
        var middleX = X + (Math.Cos(angle) * saturation * Radius);
        var middleY = Y + (Math.Sin(angle) * saturation * Radius);
        return new(Math.Round(middleX - (size / Two)), Math.Round(middleY - (size / Two)), size, size);
    }

    /// <summary>Gets the box of the disc.</summary>
    /// <returns>The box.</returns>
    public LayoutRect Box() => new(Math.Round(X - Radius), Math.Round(Y - Radius), Diameter, Diameter);
}
