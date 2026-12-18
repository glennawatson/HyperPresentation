// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks the seek bar of a media bar, shown in a window, under any run of pointer events: the position stays inside the media and a release ends the seek.</summary>
public sealed class MediaSeekContentFuzzTests
{
    /// <summary>The width of the window.</summary>
    private const int WindowWidth = 400;

    /// <summary>The height of the window.</summary>
    private const int WindowHeight = 80;

    /// <summary>The farthest from the window a point is.</summary>
    private const int Far = 800;

    /// <summary>The most events in a run.</summary>
    private const int MostEvents = 10;

    /// <summary>The longest media in seconds.</summary>
    private const int MostSeconds = 7200;

    /// <summary>Gets one pointer event: a press, a move or a release of any button, at any point.</summary>
    private static Gen<WindowEvent> Events { get; } = Gen.Select(
        Gen.OneOf(WindowEventKind.PointerDown, WindowEventKind.PointerMoved, WindowEventKind.PointerUp),
        Gen.Int[-Far, Far],
        Gen.Int[-Far, Far],
        Gen.OneOf((uint)PointerButtons.Left, (uint)PointerButtons.Right, 0U),
        static (kind, x, y, buttons) => new WindowEvent(kind, x, y, buttons, 0));

    /// <summary>Verifies the content takes the look at its first paint, and any events after that keep the position between 0 and the length and end the seek at a release.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Handle_AnyEventsAndLength_KeepThePositionInsideTheMedia()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[0, MostSeconds], Gen.Bool, Events.Array[1, MostEvents]).Sample(
            (seconds, paintFirst, events) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var bar = new MediaBar { Duration = TimeSpan.FromSeconds(seconds) };
                using var driver = new ElementDriver(bar, WindowWidth, WindowHeight);
                var seek = SeekOf(bar);
                var content = seek.Content!;
                var looked = ((MediaSeekContent)content).Look is null;
                if (paintFirst)
                {
                    driver.Paint();
                    looked = ((MediaSeekContent)content).Look is not null;
                }

                foreach (var windowEvent in events)
                {
                    _ = content.Handle(windowEvent, seek.Bounds);
                    var inside = bar.Position >= TimeSpan.Zero && bar.Position <= bar.Duration;
                    var ended = windowEvent.Kind != WindowEventKind.PointerUp || !bar.IsSeeking;
                    if (!inside || !ended)
                    {
                        return false;
                    }
                }

                return looked;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Gets the seek canvas of a bar.</summary>
    /// <param name="bar">The bar.</param>
    /// <returns>The canvas.</returns>
    /// <exception cref="InvalidOperationException">The bar has no seek canvas.</exception>
    private static Canvas SeekOf(MediaBar bar)
    {
        foreach (var child in bar.Children)
        {
            if (child is Canvas canvas && bar.IsSeek(canvas))
            {
                return canvas;
            }
        }

        throw new InvalidOperationException("The bar has no seek canvas.");
    }
}
