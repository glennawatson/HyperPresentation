// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a canvas keeps its scroll offset inside its content, rejects extents that cannot be scrolled, and reports each change of scroll once.</summary>
public sealed class CanvasMemberTests
{
    /// <summary>The most steps in one fuzz case.</summary>
    private const int MostSteps = 20;

    /// <summary>The largest extent the fuzz test uses.</summary>
    private const double LargestExtent = 5_000;

    /// <summary>The width of the example extent.</summary>
    private const double ExtentWidth = 400;

    /// <summary>The height of the example extent.</summary>
    private const double ExtentHeight = 900;

    /// <summary>An offset inside the example extent.</summary>
    private const double InsideOffset = 120;

    /// <summary>The changes of scroll the example reports: one to the inside offset and one to the far edge.</summary>
    private const int ChangesReported = 2;

    /// <summary>What a step does.</summary>
    private enum Target
    {
        /// <summary>Sets the extent of the content.</summary>
        SetExtent = 0,

        /// <summary>Scrolls to an offset.</summary>
        ScrollTo = 1,
    }

    /// <summary>Verifies that a new canvas has no extent, is a focusable document and shows an arrow.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_HasNoExtentAndIsAFocusableDocument()
    {
        using var canvas = new Canvas();

        using (Assert.Multiple())
        {
            await Assert.That(canvas.HasScrollExtent).IsFalse();
            await Assert.That(canvas.IsFocusable).IsTrue();
            await Assert.That(canvas.Role).IsEqualTo(AccessibleRole.Document);
            await Assert.That(canvas.Label).IsEmpty();
        }
    }

    /// <summary>Verifies that an extent with a negative or non-finite side is refused.</summary>
    /// <param name="width">The width of the extent.</param>
    /// <param name="height">The height of the extent.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(-1.0, 0.0)]
    [Arguments(0.0, -1.0)]
    [Arguments(double.NaN, 0.0)]
    [Arguments(0.0, double.PositiveInfinity)]
    public async Task SetScrollExtent_WithABadSide_IsRefused(double width, double height)
    {
        using var canvas = new Canvas();

        await Assert.That(() => canvas.SetScrollExtent(new(width, height))).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Verifies that an offset that is not a number is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ScrollTo_WithNaN_IsRefused()
    {
        using var canvas = new Canvas();

        await Assert.That(() => canvas.ScrollTo(double.NaN, 0)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Verifies that scrolling is held inside the content and each change is reported once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ScrollTo_IsHeldInsideTheContent_AndReportedOnce()
    {
        using var canvas = new Canvas();
        canvas.SetScrollExtent(new(ExtentWidth, ExtentHeight));
        var seen = new List<CanvasScrollState>();
        using var watch = canvas.ScrollChanged.SubscribeSafe(seen.Add);

        canvas.ScrollTo(InsideOffset, InsideOffset);
        canvas.ScrollTo(InsideOffset, InsideOffset);
        canvas.ScrollTo(-InsideOffset, double.PositiveInfinity);

        using (Assert.Multiple())
        {
            await Assert.That(seen.Count).IsEqualTo(ChangesReported);
            await Assert.That(canvas.Scroll.X).IsEqualTo(0.0);
            await Assert.That(canvas.Scroll.Y).IsEqualTo(ExtentHeight);
        }
    }

    /// <summary>Verifies that a smaller extent pulls the offset back inside it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SetScrollExtent_Smaller_PullsTheOffsetBack()
    {
        using var canvas = new Canvas();
        canvas.SetScrollExtent(new(ExtentWidth, ExtentHeight));
        canvas.ScrollTo(ExtentWidth, ExtentHeight);

        canvas.SetScrollExtent(new(InsideOffset, InsideOffset));

        using (Assert.Multiple())
        {
            await Assert.That(canvas.Scroll.X).IsEqualTo(InsideOffset);
            await Assert.That(canvas.Scroll.Y).IsEqualTo(InsideOffset);
        }
    }

    /// <summary>Verifies that after any extents and scrolls, the offset is from 0 to what the content has beyond the viewport.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySteps_KeepTheOffsetInsideTheContent()
    {
        var step = Gen.Select(
            Gen.Enum<Target>(),
            Gen.Double[0, LargestExtent],
            Gen.Double[0, LargestExtent],
            PropertyValues.Double.Where(static value => !double.IsNaN(value)),
            PropertyValues.Double.Where(static value => !double.IsNaN(value)),
            static (which, width, height, x, y) => new Step(which, width, height, x, y));
        var cases = 0;
        step.Array[0, MostSteps].Sample(
            steps =>
            {
                _ = Interlocked.Increment(ref cases);
                using var canvas = new Canvas();
                foreach (var step in steps)
                {
                    if (step.Which == Target.SetExtent)
                    {
                        canvas.SetScrollExtent(new(step.Width, step.Height));
                    }
                    else
                    {
                        canvas.ScrollTo(step.X, step.Y);
                    }

                    if (!IsInside(canvas))
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that wheel turns, keys and drags keep the offset inside the content.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_KeepsTheOffsetInsideTheContent() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () =>
            {
                var canvas = new Canvas();
                canvas.SetScrollExtent(new(ExtentWidth, ExtentHeight));
                return canvas;
            },
            IsInside)).IsTrue();

    /// <summary>Checks the offset is not negative and not beyond what the content has past the viewport.</summary>
    /// <param name="canvas">The canvas.</param>
    /// <returns>Whether it is inside.</returns>
    private static bool IsInside(Canvas canvas)
    {
        var scroll = canvas.Scroll;
        return scroll.X >= 0 && scroll.Y >= 0 && scroll.X <= Math.Max(0, scroll.Extent.Width - scroll.Viewport.Width) && scroll.Y <= Math.Max(0, scroll.Extent.Height - scroll.Viewport.Height);
    }

    /// <summary>One step: what it does, and the extent or offset it uses.</summary>
    /// <param name="Which">What it does.</param>
    /// <param name="Width">The extent's width.</param>
    /// <param name="Height">The extent's height.</param>
    /// <param name="X">The horizontal offset.</param>
    /// <param name="Y">The vertical offset.</param>
    private sealed record Step(Target Which, double Width, double Height, double X, double Y);
}
