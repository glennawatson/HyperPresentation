// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks how a canvas draws its content and offers it input, whether or not it scrolls, is switched on, or takes what it is given.</summary>
public sealed class ElementCanvasesFuzzTests
{
    /// <summary>The largest side of the window.</summary>
    private const int MostSide = 160;

    /// <summary>The largest extent of a scrolling canvas.</summary>
    private const double MostExtent = 600;

    /// <summary>The most events in a run.</summary>
    private const int MostEvents = 12;

    /// <summary>Gets any state of a control.</summary>
    private static Gen<ControlState> States { get; } = Gen.Int.Select(static bits => (ControlState)bits);

    /// <summary>Gets a place inside, outside or near the window.</summary>
    private static Gen<int> Places { get; } = Gen.Int[-MostSide, MostSide << 1];

    /// <summary>Gets an input with a place inside, outside or near the window.</summary>
    private static Gen<InputStep<ElementHost>> Events { get; } = Gen.OneOf(
        InputSteps.Key<ElementHost>(nameof(ElementCanvases.KeyDown), static (host, key) => ElementCanvases.KeyDown(host, in key)),
        InputSteps.Key<ElementHost>(nameof(ElementCanvases.KeyUp), static (host, key) => ElementCanvases.KeyUp(host, in key)),
        InputSteps.Text<ElementHost>(nameof(ElementCanvases.TextInput), static (host, typed) => ElementCanvases.TextInput(host, in typed)),
        InputSteps.Scroll<ElementHost>(nameof(ElementCanvases.Scrolled), static (host, scroll) => ElementCanvases.Scrolled(host, in scroll)),
        InputSteps.Pointer<ElementHost>(nameof(ElementCanvases.PointerDown), Places, Places, static (host, pointer) => ElementCanvases.PointerDown(host, in pointer)),
        InputSteps.Pointer<ElementHost>(nameof(ElementCanvases.PointerUp), Places, Places, static (host, pointer) => ElementCanvases.PointerUp(host, in pointer)),
        InputSteps.Pointer<ElementHost>(
            nameof(ElementCanvases.PointerMoved),
            Places,
            Places,
            static (host, pointer) =>
            {
                ElementCanvases.PointerMoved(host, in pointer);
                return false;
            }));

    /// <summary>Verifies content is painted once inside the canvas and the window when there is room, and that the host animates exactly when content that animates was painted.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Draw_AnyCanvasAndSize_PaintsContentInsideTheCanvas()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[0, MostSide], Gen.Int[0, MostSide], Gen.Bool, Gen.Bool, Gen.Bool, States).Sample(
            (width, height, animates, scrolls, enabled, state) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var content = new RecordingCanvasContent { Animates = animates };
                using var canvas = new Canvas { Content = content, IsEnabled = enabled };
                using var driver = new ElementDriver(canvas, Math.Max(1, width), Math.Max(1, height));
                if (scrolls)
                {
                    canvas.SetScrollExtent(new(MostExtent, MostExtent));
                }

                var host = driver.Host;
                host.IsAnimating = false;
                var before = content.Painted;
                using var pass = driver.Frame.Backend.BeginFrame();
                ElementCanvases.Draw(pass, host, canvas, state);
                var painted = content.Painted - before;
                var box = ElementCanvasScrolling.VisibleBox(canvas);
                var inside = painted == 0 || (content.PaintedBounds == box && content.PaintedClip.Width <= box.Width && content.PaintedClip.Height <= box.Height);
                return painted <= 1 && inside && host.IsAnimating == (painted == 1 && animates);
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies a canvas that is off gives its content nothing, and a canvas that is on gives it at most one event for each one offered.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Offer_AnyEvents_ReachesContentOnlyWhileTheCanvasIsUsable()
    {
        var checkedCases = 0;
        Gen.Select(Events.Array[1, MostEvents], Gen.Bool, Gen.Bool, Gen.Bool).Sample(
            (events, enabled, takes, focusable) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var content = new RecordingCanvasContent { Takes = takes };
                using var canvas = new Canvas { Content = content, IsEnabled = enabled, IsFocusable = focusable };
                using var driver = new ElementDriver(canvas, MostSide, MostSide);
                driver.Host.Focused = canvas;
                foreach (var step in events)
                {
                    var before = content.Handled;
                    var taken = step.Send(driver.Host);
                    var given = content.Handled - before;
                    if (given > 1 || (!enabled && (given != 0 || taken)) || (!takes && taken))
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies the size a canvas asks for is positive.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Measure_AnyLook_IsPositive()
    {
        using var driver = new ElementDriver(new Canvas(), MostSide, MostSide);

        await Assert.That(ElementCanvases.Measure(driver.Host.Look)).Member(static size => size.Width, static width => width.IsGreaterThan(0));
    }
}
