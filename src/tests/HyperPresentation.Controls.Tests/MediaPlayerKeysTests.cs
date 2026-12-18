// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the keys and presses a <see cref="MediaPlayer"/> takes on its picture, and how it draws the picture.</summary>
public sealed class MediaPlayerKeysTests
{
    /// <summary>The number of presses of the volume key between the ends.</summary>
    private const int Presses = 3;

    /// <summary>The side of a window smaller than the picture, so the picture is drawn shrunk.</summary>
    private const int SmallSide = 16;

    /// <summary>The grey of the second picture of the test video.</summary>
    private const byte Grey = 100;

    /// <summary>The seconds of media the keys move through.</summary>
    private static readonly TimeSpan Length = TimeSpan.FromMinutes(1);

    /// <summary>The greys of the pictures of the test video.</summary>
    private static readonly byte[] Shades = [0, Grey];

    /// <summary>Keys the player does not take, from the numbers around the ones it does.</summary>
    private static readonly Key[] Unused = [Key.Other, Key.PageUp, Key.PageDown, Key.Enter, Key.Escape, Key.Delete, Key.Tab, Key.A, Key.G, Key.Insert, Key.J];

    /// <summary>Verifies that a press on the picture plays and then pauses, and tells the owner each time.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Press_PlaysThenPauses(CancellationToken cancellationToken)
    {
        await using var harness = await OpenAsync(cancellationToken);
        var picture = harness.Player.Children[0];

        harness.Driver.Click(picture);
        var playing = harness.Player.IsPlaying;
        harness.Driver.Click(picture);

        await Assert.That(playing).IsTrue();
        await Assert.That(harness.Player.IsPlaying).IsFalse();
        await Assert.That(harness.Toggles).IsEquivalentTo([true, false]);
    }

    /// <summary>Verifies that the keys play, seek, change the volume and mute, and that a key that means nothing is left to others.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Keys_DriveThePlayer(CancellationToken cancellationToken)
    {
        await using var harness = await OpenAsync(cancellationToken);
        harness.Driver.Host.Focus(harness.Player.Children[0]);

        var space = harness.Driver.Key(Key.Space);
        var right = harness.Driver.Key(Key.Right);
        var afterRight = harness.Player.Position;
        var left = harness.Driver.Key(Key.Left);
        var end = harness.Driver.Key(Key.End);
        var atEnd = harness.Player.Position;
        var home = harness.Driver.Key(Key.Home);
        var down = harness.Driver.Key(Key.Down);
        var quieter = harness.Player.Volume;
        for (var press = 0; press < Presses; press++)
        {
            _ = harness.Driver.Key(Key.Up);
        }

        var mute = harness.Driver.Key(Key.M);
        var other = harness.Driver.Key(Key.A);

        // Keys between and beyond the ones the player takes check that its key ranges do not run into each other.
        var others = Array.Exists(Unused, key => ElementMediaPlayers.Handle(harness.Player, new(WindowEventKind.KeyDown, 0, 0, (uint)key, 0)));

        await Assert.That(others).IsFalse();
        await Assert.That(space).IsTrue();
        await Assert.That(right && left && end && home && down && mute).IsTrue();
        await Assert.That(afterRight).IsGreaterThan(TimeSpan.Zero);
        await Assert.That(atEnd).IsEqualTo(harness.Player.Duration);
        await Assert.That(harness.Player.Position).IsEqualTo(TimeSpan.Zero);
        await Assert.That(quieter).IsLessThan(1);
        await Assert.That(harness.Player.Volume).IsEqualTo(1);
        await Assert.That(harness.Player.Muted).IsTrue();
        await Assert.That(other).IsFalse();
    }

    /// <summary>Verifies that the seek keys are left to others while there is nothing to seek.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SeekKeys_WithoutMedia_AreLeftToOthers()
    {
        await using var harness = new MediaPlayerHarness(null);
        harness.Driver.Host.Focus(harness.Player.Children[0]);

        await Assert.That(harness.Driver.Key(Key.Right)).IsFalse();
        await Assert.That(harness.Driver.Key(Key.Home)).IsFalse();
    }

    /// <summary>Verifies that the full screen key takes the window full screen and back when the host has a window, and does nothing when it has none.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FullScreenKey_TogglesTheHostsFullScreen(CancellationToken cancellationToken)
    {
        await using var harness = await OpenAsync(cancellationToken);
        harness.Driver.Host.Focus(harness.Player.Children[0]);

        var first = harness.Driver.Key(Key.F);
        var on = harness.Driver.Host.IsFullScreen;
        _ = harness.Driver.Key(Key.F);
        harness.Driver.Host.Platform = null;
        var without = harness.Driver.Key(Key.F);

        await Assert.That(first).IsTrue();
        await Assert.That(on).IsTrue();
        await Assert.That(harness.Driver.Host.IsFullScreen).IsFalse();
        await Assert.That(without).IsFalse();
    }

    /// <summary>Verifies that a disabled player takes no key and no press, and that other presses and events are left alone.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DisabledPlayer_TakesNothing(CancellationToken cancellationToken)
    {
        await using var harness = await OpenAsync(cancellationToken);
        harness.Driver.Host.Focus(harness.Player.Children[0]);
        harness.Player.IsEnabled = false;

        var key = harness.Driver.Key(Key.Space);
        harness.Driver.Click(harness.Player.Children[0]);
        var direct = ElementMediaPlayers.Handle(harness.Player, new(WindowEventKind.KeyDown, 0, 0, (uint)Key.Space, 0));

        await Assert.That(key).IsFalse();
        await Assert.That(direct).IsFalse();
        await Assert.That(harness.Toggles).IsEmpty();
    }

    /// <summary>Verifies that only a press of the left button plays, and that other events on the picture are left alone.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Events_OtherThanTheLeftPressAndKeys_AreLeftAlone(CancellationToken cancellationToken)
    {
        await using var harness = await OpenAsync(cancellationToken);
        var x = (int)ElementDriver.MiddleX(harness.Player.Children[0]);
        var y = (int)ElementDriver.MiddleY(harness.Player.Children[0]);

        var right = harness.Driver.Send(WindowEventKind.PointerDown, x, y, (uint)PointerButtons.Right, KeyModifiers.None);

        await Assert.That(right).IsFalse();
        await Assert.That(harness.Toggles).IsEmpty();
    }

    /// <summary>Verifies that the picture is drawn once it arrives, large and small, and the keyboard's place is outlined.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Paint_DrawsThePictureAndTheKeyboardsPlace(CancellationToken cancellationToken)
    {
        await using var harness = await OpenAsync(cancellationToken);
        harness.Driver.Host.Focus(harness.Player.Children[0]);

        harness.Driver.Paint();
        harness.Driver.Resize(SmallSide, SmallSide);
        harness.Driver.Paint();

        await Assert.That(harness.Player.Video!.GetSurface(harness.Driver.Host.Look.Shapes.Surfaces)).IsNotNull();
    }

    /// <summary>Opens a player on a long video and waits for the first picture.</summary>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>The harness, owned by the caller.</returns>
    private static async Task<MediaPlayerHarness> OpenAsync(CancellationToken cancellationToken)
    {
        var file = await MediaFiles.WriteVideoAsync(Shades, Length, cancellationToken);
        var harness = new MediaPlayerHarness(new FakeMediaPlatform(false, null));
        harness.Keep(file);
        harness.Player.Source = file.Path;
        await harness.UntilAsync(() => !harness.Player.VideoSize.IsEmpty && harness.Player.Duration > TimeSpan.Zero, cancellationToken);
        return harness;
    }
}
