// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Testing;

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

    /// <summary>Gets a key or a turn of the wheel, which scroll a canvas.</summary>
    private static Gen<InputStep<CanvasInWindow>> Navigation { get; } = Gen.OneOf(
        InputSteps.Key<CanvasInWindow>(nameof(ElementCanvasScrolling.KeyDown), static (at, key) => ElementCanvasScrolling.KeyDown(at.Host, at.Canvas, in key)),
        InputSteps.Scroll<CanvasInWindow>(nameof(ElementCanvasScrolling.Scrolled), static (at, scroll) => ElementCanvasScrolling.Scrolled(at.Host, at.Canvas, in scroll)));

    /// <summary>Gets a press, a move or a release on the scroll bars.</summary>
    private static Gen<InputStep<CanvasInWindow>> Pointing { get; } = Gen.OneOf(
        InputSteps.Pointer<CanvasInWindow>(
            nameof(ElementCanvasScrolling.PointerDown),
            Gen.Int[0, Side],
            Gen.Int[0, Side],
            static (at, pointer) => ElementCanvasScrolling.PointerDown(at.Host, at.Canvas, in pointer)),
        InputSteps.Pointer<CanvasInWindow>(
            nameof(ElementCanvasScrolling.PointerMoved),
            Gen.Int[0, Side],
            Gen.Int[0, Side],
            static (at, pointer) => ElementCanvasScrolling.PointerMoved(at.Host, at.Canvas, in pointer, (pointer.X & 1) == 0)),
        InputSteps.Pointer<CanvasInWindow>(
            nameof(ElementCanvasScrolling.PointerUp),
            Gen.Int[0, Side],
            Gen.Int[0, Side],
            static (at, pointer) => ElementCanvasScrolling.PointerUp(at.Host, at.Canvas, in pointer, (pointer.X & 1) == 0)));

    /// <summary>Gets one step with numbers that are inside the window, far outside it and not numbers.</summary>
    private static Gen<ScrollStep> Steps { get; } = Gen.Select(
        Gen.Enum<ScrollAction>(),
        Gen.Frequency((FuzzCounts.Common, Gen.Double[0, MostExtent]), (FuzzCounts.Rare, Gen.Double[-FarAway, FarAway])),
        Gen.Frequency((FuzzCounts.Common, Gen.Double[0, MostExtent]), (FuzzCounts.Rare, Gen.Double[-FarAway, FarAway])),
        Navigation,
        Pointing,
        static (action, first, second, navigate, point) => new ScrollStep(action, first, second, navigate, point));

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
                _ = step.Navigate.Send(new(driver.Host, canvas));
                return true;
            }

            case ScrollAction.Pointer:
            {
                _ = step.Point.Send(new(driver.Host, canvas));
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

    /// <summary>A canvas and the tree it is in.</summary>
    /// <param name="Host">The tree.</param>
    /// <param name="Canvas">The canvas.</param>
    private sealed record CanvasInWindow(ElementHost Host, Canvas Canvas);

    /// <summary>One step of a session.</summary>
    /// <param name="Action">What happens.</param>
    /// <param name="First">A number, for steps that take one.</param>
    /// <param name="Second">A second number.</param>
    /// <param name="Navigate">The key or turn of the wheel, for a step that scrolls.</param>
    /// <param name="Point">The pointer input, for a step on the scroll bars.</param>
    private sealed record ScrollStep(ScrollAction Action, double First, double Second, InputStep<CanvasInWindow> Navigate, InputStep<CanvasInWindow> Point);
}
