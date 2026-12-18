// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Sheets;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks that a sheet view draws in any tone, arrangement, fit, zoom and state, keeps its zoom between the least and most, and draws the same each time.</summary>
public sealed class ElementSheetPainterFuzzTests
{
    /// <summary>The most sheets.</summary>
    private const int MostSheets = 6;

    /// <summary>The gap between the pixels that are compared.</summary>
    private const int PixelGap = 40;

    /// <summary>Gets any state of a control.</summary>
    private static Gen<ControlState> States { get; } = Gen.Int.Select(static bits => (ControlState)bits);

    /// <summary>Verifies a sheet view draws in any setting, keeps its zoom in range, and draws the same pixels when nothing changed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Draw_AnySettings_KeepsZoomInRangeAndDrawsTheSameEachTime()
    {
        var checkedCases = 0;
        var tones = Gen.Select(Gen.UInt, Gen.UInt, static (paper, ink) => new SheetTone(paper, ink));
        Gen.Select(Gen.Int[0, MostSheets], tones, Gen.Enum<SheetArrangement>(), Gen.Enum<SheetFit>(), FuzzValues.Double, Gen.Int[-1, MostSheets], States).Sample(
            (sheets, tone, arrangement, fit, zoom, current, state) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var fixture = new SheetViewFixture(sheets);
                var view = fixture.View;
                view.Tone = tone;
                view.Arrangement = arrangement;
                view.Fit = fit;
                view.Zoom = zoom;
                view.CurrentSheet = current;
                fixture.Paint();
                using (var pass = fixture.Frame.Backend.BeginFrame())
                {
                    ElementSheetPainter.Draw(pass, fixture.Host, view, state);
                }

                var first = Pixels(fixture);
                using (var pass = fixture.Frame.Backend.BeginFrame())
                {
                    ElementSheetPainter.Draw(pass, fixture.Host, view, state);
                }

                var inRange = view.Zoom >= SheetView.MinZoom && view.Zoom <= SheetView.MaxZoom;
                return inRange && first.AsSpan().SequenceEqual(Pixels(fixture));
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Reads every few pixels of the fixture's frame.</summary>
    /// <param name="fixture">The fixture.</param>
    /// <returns>The pixels.</returns>
    private static uint[] Pixels(SheetViewFixture fixture)
    {
        var pixels = new List<uint>();
        for (var y = 0; y < SheetViewFixture.Side; y += PixelGap)
        {
            for (var x = 0; x < SheetViewFixture.Side; x += PixelGap)
            {
                pixels.Add(fixture.Frame.Pixel(x, y));
            }
        }

        return [.. pixels];
    }
}
