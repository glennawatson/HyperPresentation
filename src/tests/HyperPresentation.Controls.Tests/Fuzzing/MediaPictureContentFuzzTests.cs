// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks the picture area of a media player that has no media, shown in a window of any size, under any run of events: nothing fails and only a left press or a key is ever taken.</summary>
public sealed class MediaPictureContentFuzzTests
{
    /// <summary>The widest window.</summary>
    private const int MostSide = 300;

    /// <summary>The farthest from the window a point is.</summary>
    private const int Far = 600;

    /// <summary>The most events in a run.</summary>
    private const int MostEvents = 10;

    /// <summary>Gets one event: a press, a move, a release or a key, at any point.</summary>
    private static Gen<WindowEvent> Events { get; } = Gen.Select(
        Gen.OneOf(WindowEventKind.PointerDown, WindowEventKind.PointerMoved, WindowEventKind.PointerUp, WindowEventKind.KeyDown),
        Gen.Int[-Far, Far],
        Gen.Int[-Far, Far],
        Gen.OneOf((uint)PointerButtons.Left, (uint)PointerButtons.Right, 0U),
        static (kind, x, y, buttons) => new WindowEvent(kind, x, y, buttons, 0));

    /// <summary>Verifies the picture area draws in any window size and takes no pointer event other than a left press, and a disabled player takes nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Paint_AnySizeAndEvents_NeverFailsAndTakesOnlyWhatItShould()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[1, MostSide], Gen.Int[1, MostSide], Gen.Bool, Events.Array[1, MostEvents]).Sample(
            (width, height, enabled, events) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var player = new MediaPlayer { IsEnabled = enabled };
                using var driver = new ElementDriver(player, width, height);
                driver.Paint();
                var picture = PictureOf(player);
                var content = picture.Content!;
                foreach (var windowEvent in events)
                {
                    var taken = content.Handle(windowEvent, picture.Bounds);
                    var pointer = windowEvent.Kind is WindowEventKind.PointerMoved or WindowEventKind.PointerUp;
                    var left = (windowEvent.Buttons & PointerButtons.Left) != 0;
                    var pressRule = windowEvent.Kind != WindowEventKind.PointerDown || left || !taken;
                    if ((pointer && taken) || !pressRule || (!enabled && taken))
                    {
                        return false;
                    }
                }

                driver.Paint();
                return true;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Gets the picture canvas of a player.</summary>
    /// <param name="player">The player.</param>
    /// <returns>The canvas.</returns>
    /// <exception cref="InvalidOperationException">The player has no picture canvas.</exception>
    private static Canvas PictureOf(MediaPlayer player)
    {
        foreach (var child in player.Children)
        {
            if (child is Canvas canvas && player.IsPicture(canvas))
            {
                return canvas;
            }
        }

        throw new InvalidOperationException("The player has no picture canvas.");
    }
}
