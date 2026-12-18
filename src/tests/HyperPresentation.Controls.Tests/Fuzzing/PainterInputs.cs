// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Core.Layout;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Generators of the looks, sizes and states the painters' fuzz tests draw and measure with.</summary>
internal static class PainterInputs
{
    /// <summary>The smallest display scale generated.</summary>
    private const double LeastScale = 0.5;

    /// <summary>The largest display scale generated.</summary>
    private const double MostScale = 4;

    /// <summary>The most two numbers made the same way may differ by, in pixels.</summary>
    private const double SamePixelFraction = 1e-6;

    /// <summary>The largest display scale of the small sizes.</summary>
    private const double MostSmallScale = 2;

    /// <summary>The smallest text size in points generated.</summary>
    private const double LeastPoints = 8;

    /// <summary>The largest text size in points generated.</summary>
    private const double MostPoints = 28;

    /// <summary>The largest position or side, in half units.</summary>
    private const int MostHalves = 800;

    /// <summary>The most any position is below zero, in half units.</summary>
    private const int LeastHalves = -100;

    /// <summary>The halves in one unit.</summary>
    private const double HalvesPerUnit = 2;

    /// <summary>The count of values the state flags make together.</summary>
    private const int StateRange = 1 << 9;

    /// <summary>Gets the sizes of controls for display scales and text sizes, as a window can ask for.</summary>
    internal static Gen<ControlMetrics> Metrics => Gen.Select(
        Gen.Double[LeastScale, MostScale],
        Gen.Double[LeastPoints, MostPoints],
        ControlMetrics.For);

    /// <summary>Gets the sizes of controls for display scales up to two, which keep a control's shadow and ring within a known reach.</summary>
    internal static Gen<ControlMetrics> SmallMetrics => Gen.Select(
        Gen.Double[LeastScale, MostSmallScale],
        Gen.Double[LeastPoints, MostPoints],
        ControlMetrics.For);

    /// <summary>Gets every colour set the controls ship: the soft, Breeze and high contrast sets, light and dark.</summary>
    internal static Gen<ControlPalette> Palettes => Gen.OneOf(
        SoftPalettes.Light,
        SoftPalettes.Dark,
        BreezePalettes.Light,
        BreezePalettes.Dark,
        HighContrastPalettes.Light,
        HighContrastPalettes.Dark);

    /// <summary>Gets rectangles of finite, whole or half pixel positions and sides, often empty or with a side of one pixel.</summary>
    internal static Gen<LayoutRect> Bounds => Gen.Select(
        Halves(LeastHalves, MostHalves),
        Halves(LeastHalves, MostHalves),
        Side,
        Side,
        static (x, y, width, height) => new LayoutRect(x, y, width, height));

    /// <summary>Gets every combination of the state flags, with the bits no flag names set now and then.</summary>
    internal static Gen<ControlState> States => Gen.Frequency(
        (FuzzCounts.Common, Gen.Int[0, StateRange - 1].Select(static bits => (ControlState)bits)),
        (FuzzCounts.Rare, Gen.Int.Select(static bits => (ControlState)bits)));

    /// <summary>Gets a side that is empty, one pixel or any length.</summary>
    private static Gen<double> Side => Gen.Frequency(
        (FuzzCounts.Common, Halves(0, MostHalves)),
        (FuzzCounts.Rare, Gen.OneOf(0D, 1D)));

    /// <summary>Tells whether two sizes or positions are the same, as far as the arithmetic that made them can tell.</summary>
    /// <param name="first">The first number.</param>
    /// <param name="second">The second number.</param>
    /// <returns><see langword="true"/> when they differ by no more than a tiny fraction of a pixel.</returns>
    internal static bool Near(double first, double second) => Math.Abs(first - second) <= SamePixelFraction;

    /// <summary>Builds a look around a frame's shapes, with sizes and colours chosen by the case.</summary>
    /// <param name="shapes">The frame's shape cache.</param>
    /// <param name="metrics">The sizes.</param>
    /// <param name="palette">The colours.</param>
    /// <param name="holdStill">Whether moving pictures hold still.</param>
    /// <returns>The look.</returns>
    internal static ControlLook Look(ShapeCache shapes, in ControlMetrics metrics, ControlPalette palette, bool holdStill) =>
        new(palette, metrics, shapes, new BlockTextPainter()) { ReduceMotion = holdStill };

    /// <summary>Generates whole and half numbers in a range.</summary>
    /// <param name="least">The least, in halves.</param>
    /// <param name="most">The most, in halves.</param>
    /// <returns>The generator.</returns>
    private static Gen<double> Halves(int least, int most) => Gen.Int[least, most].Select(static halves => halves / HalvesPerUnit);
}
