// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Sheets;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Turns the wheel over sheets laid out every way and paints while their scroll bars are dragged.</summary>
public sealed class SheetWheelFuzzTests
{
    /// <summary>The most sheets shown.</summary>
    private const int MostSheets = 4;

    /// <summary>The most notches in one turn.</summary>
    private const int MostNotches = 6;

    /// <summary>The smallest zoom, as a percentage, small enough for a sheet to fit its view.</summary>
    private const int LeastZoom = 10;

    /// <summary>The largest zoom, as a percentage, large enough for a sheet to scroll both ways.</summary>
    private const int MostZoom = 400;

    /// <summary>The zoom percentage of one.</summary>
    private const double Percent = 100;

    /// <summary>The distance a bar is dragged.</summary>
    private const int Pull = 40;

    /// <summary>Verifies the wheel, with Shift or not, and dragged bars keep the view scrolled within its sheets.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyWheelAndBarDrag_StayWithinTheSheets()
    {
        var checkedCases = 0;
        var turns = Gen.Select(Gen.Int[-MostNotches, MostNotches], Gen.Bool);
        Gen.Select(Gen.Int[1, MostSheets], Gen.Int[0, (int)SheetArrangement.Row], Gen.Int[LeastZoom, MostZoom], turns.Array[1, MostSheets]).Sample(
            (sheets, arrangement, zoom, wheeled) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var fixture = new SheetViewFixture(sheets);
                var view = fixture.View;
                view.Arrangement = (SheetArrangement)arrangement;
                view.Zoom = zoom / Percent;
                fixture.Paint();
                foreach (var (notches, shift) in wheeled)
                {
                    _ = fixture.Wheel(notches, shift ? KeyModifiers.Shift : KeyModifiers.None);
                    fixture.Paint();
                }

                Drag(fixture, true);
                Drag(fixture, false);
                return view.ScrollX >= 0 && view.ScrollY >= 0;
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Presses a scroll bar, if the view shows it, and paints as it is dragged.</summary>
    /// <param name="fixture">The view and its host.</param>
    /// <param name="down">Whether it is the bar down the side.</param>
    private static void Drag(SheetViewFixture fixture, bool down)
    {
        var look = fixture.Host.Look;
        var bar = down ? ElementSheets.BarDown(look, fixture.View) : ElementSheets.BarAcross(look, fixture.View);
        if (bar.Width <= 0)
        {
            return;
        }

        var x = (int)(bar.X + (bar.Width / (1 + 1)));
        var y = (int)(bar.Y + (bar.Height / (1 + 1)));
        _ = fixture.Down(x, y);
        _ = fixture.Move(x + Pull, y + Pull);
        fixture.Paint();
        _ = fixture.Up(x + Pull, y + Pull);
        fixture.Paint();
    }
}
