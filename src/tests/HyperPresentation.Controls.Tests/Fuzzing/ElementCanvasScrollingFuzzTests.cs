// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks the scrolling of a canvas: its extent, position, wheel, keys, scroll bars and drawing, after any run of calls.</summary>
public sealed class ElementCanvasScrollingFuzzTests
{
    /// <summary>The side of the window.</summary>
    private const int Side = 120;

    /// <summary>The largest extent given.</summary>
    private const double MostExtent = 1000;

    /// <summary>The most steps in a session.</summary>
    private const int MostSteps = 14;

    /// <summary>A position or extent far past any content; sessions use no missing or infinite numbers, which have a test of their own.</summary>
    private const double FarAway = 1e9;

    /// <summary>The kinds of step in a session.</summary>
    private enum ScrollAction
    {
        /// <summary>The extent changes.</summary>
        Resize = 0,

        /// <summary>The position is set.</summary>
        MoveTo = 1,

        /// <summary>A wheel or key event is offered for scrolling.</summary>
        Navigate = 2,

        /// <summary>A pointer event is offered to the scroll bars.</summary>
        Pointer = 3,

        /// <summary>The scroll bars are drawn.</summary>
        Draw = 4,
    }

    /// <summary>Gets one step with numbers that are inside the window, far outside it and not numbers.</summary>
    private static Gen<ScrollStep> Steps { get; } = Gen.Select(
        Gen.Enum<ScrollAction>(),
        Gen.Frequency((FuzzCounts.Common, Gen.Double[0, MostExtent]), (FuzzCounts.Rare, Gen.Double[-FarAway, FarAway])),
        Gen.Frequency((FuzzCounts.Common, Gen.Double[0, MostExtent]), (FuzzCounts.Rare, Gen.Double[-FarAway, FarAway])),
        Gen.Enum<WindowEventKind>(),
        Gen.Int[0, Side],
        Gen.Int[0, Side],
        Gen.Select(FuzzInputs.Key, FuzzInputs.Modifiers, Gen.Int[-3, 3], Gen.Bool, static (key, held, notches, usable) => new Pointing(key, held, notches, usable)),
        static (action, first, second, kind, x, y, point) => new ScrollStep(action, first, second, new(kind, x, y, (uint)point.Key, (uint)point.Held), point));

    /// <summary>Verifies that after any run of calls the position is inside what the extent leaves to scroll, and each call answers as its own rule says.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySession_KeepsThePositionInsideTheExtent()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Double[0, MostExtent], Gen.Double[0, MostExtent], Steps.Array[1, MostSteps]).Sample(
            (width, height, steps) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var canvas = new Canvas();
                using var driver = new ElementDriver(canvas, Side, Side);
                canvas.SetScrollExtent(new(width, height));
                foreach (var step in steps)
                {
                    if (!Act(driver, canvas, step) || !Inside(canvas))
                    {
                        return false;
                    }
                }

                var box = ElementCanvasScrolling.VisibleBox(canvas);
                return FuzzNumbers.Near(box.X, canvas.Bounds.X) && FuzzNumbers.Near(box.Y, canvas.Bounds.Y) && box.Width <= canvas.Bounds.Width && box.Height <= canvas.Bounds.Height;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies missing and infinite extents and positions never leave a number that is not finite, or a position outside the extent.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task NonFiniteNumbers_AreTakenWithoutAFailure()
    {
        var checkedCases = 0;
        Gen.Select(FuzzValues.Double, FuzzValues.Double, FuzzValues.Double, FuzzValues.Double).Sample(
            (width, height, x, y) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var canvas = new Canvas();
                using var driver = new ElementDriver(canvas, Side, Side);
                _ = ElementCanvasScrolling.Resize(canvas, new(width, height));
                _ = ElementCanvasScrolling.MoveTo(canvas, x, y);
                using var pass = driver.Frame.Backend.BeginFrame();
                ElementCanvasScrolling.Draw(pass, driver.Host, canvas);
                var extent = canvas.Scroll.Extent;
                return double.IsFinite(extent.Width) && double.IsFinite(extent.Height) && Inside(canvas);
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies a canvas that was never given an extent shows all of its bounds.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task VisibleBox_ACanvasWithNoExtent_IsItsBounds()
    {
        var checkedCases = 0;
        Gen.Int[1, Side].Sample(
            side =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var canvas = new Canvas();
                using var driver = new ElementDriver(canvas, side, side);
                return ElementCanvasScrolling.VisibleBox(canvas) == canvas.Bounds;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Does one step and checks its own rule.</summary>
    /// <param name="driver">The driver of the window.</param>
    /// <param name="canvas">The canvas.</param>
    /// <param name="step">The step.</param>
    /// <returns><see langword="false"/> when a rule of the step broke.</returns>
    private static bool Act(ElementDriver driver, Canvas canvas, ScrollStep step)
    {
        switch (step.Action)
        {
            case ScrollAction.Resize:
            {
                var changed = ElementCanvasScrolling.Resize(canvas, new(Math.Abs(step.First), Math.Abs(step.Second)));
                return changed || !ElementCanvasScrolling.Resize(canvas, new(Math.Abs(step.First), Math.Abs(step.Second)));
            }

            case ScrollAction.MoveTo:
            {
                _ = ElementCanvasScrolling.MoveTo(canvas, step.First, step.Second);
                return !ElementCanvasScrolling.MoveTo(canvas, canvas.Scroll.X, canvas.Scroll.Y);
            }

            case ScrollAction.Navigate:
            {
                _ = ElementCanvasScrolling.Navigate(driver.Host, canvas, step.Event);
                return true;
            }

            case ScrollAction.Pointer:
            {
                _ = ElementCanvasScrolling.OfferPointer(driver.Host, canvas, step.Event, step.Point.Usable);
                return true;
            }

            default:
            {
                using var pass = driver.Frame.Backend.BeginFrame();
                ElementCanvasScrolling.Draw(pass, driver.Host, canvas);
                return true;
            }
        }
    }

    /// <summary>Checks the position is a number between nothing and what the extent leaves past the viewport.</summary>
    /// <param name="canvas">The canvas.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    private static bool Inside(Canvas canvas)
    {
        var scroll = canvas.Scroll;
        var across = Math.Max(0, scroll.Extent.Width - scroll.Viewport.Width);
        var down = Math.Max(0, scroll.Extent.Height - scroll.Viewport.Height);
        return scroll.X >= 0 && scroll.X <= across && scroll.Y >= 0 && scroll.Y <= down;
    }

    /// <summary>The key, modifiers, wheel notches and usability of a pointing or key step.</summary>
    /// <param name="Key">The key.</param>
    /// <param name="Held">The modifiers.</param>
    /// <param name="Notches">The wheel notches.</param>
    /// <param name="Usable">Whether the canvas can be used.</param>
    private sealed record Pointing(Core.Input.Key Key, Core.Input.KeyModifiers Held, int Notches, bool Usable);

    /// <summary>One step of a session.</summary>
    /// <param name="Action">What happens.</param>
    /// <param name="First">A number, for steps that take one.</param>
    /// <param name="Second">A second number.</param>
    /// <param name="Event">The event, for the steps that offer one.</param>
    /// <param name="Point">The rest of the step's input.</param>
    private sealed record ScrollStep(ScrollAction Action, double First, double Second, WindowEvent Event, Pointing Point);
}
