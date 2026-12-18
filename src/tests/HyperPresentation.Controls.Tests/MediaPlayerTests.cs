// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks <see cref="MediaPlayer"/> opens, plays, pauses, seeks, signals and closes media in a window.</summary>
public sealed class MediaPlayerTests
{
    /// <summary>The number of times a media that is played again ends.</summary>
    private const int Twice = 2;

    /// <summary>The time each picture of the test video is shown.</summary>
    private static readonly TimeSpan Frame = TimeSpan.FromMilliseconds(20);

    /// <summary>A length no test plays through, so the media stays open and unfinished.</summary>
    private static readonly TimeSpan Long = TimeSpan.FromMinutes(1);

    /// <summary>A second place in the long media.</summary>
    private static readonly TimeSpan Short = TimeSpan.FromSeconds(1);

    /// <summary>The greys of the pictures of the test video.</summary>
    private static readonly byte[] Shades = [0, 40, 80, 120, 160, 200];

    /// <summary>Verifies that a source set before the player is drawn is opened by the first draw, which shows the first picture and waits.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Source_BeforeFirstDraw_OpensOnFirstDraw(CancellationToken cancellationToken)
    {
        using var file = await MediaFiles.WriteVideoAsync(Shades, Frame, cancellationToken);
        var player = new MediaPlayer { Source = file.Path };
        var openedBeforeDraw = player.Session is not null;
        await using var harness = new MediaPlayerHarness(new FakeMediaPlatform(false, null), player);

        harness.Driver.Paint();
        await harness.UntilAsync(() => !harness.Player.IsBuffering && !harness.Player.VideoSize.IsEmpty, cancellationToken);

        await Assert.That(openedBeforeDraw).IsFalse();
        await Assert.That(harness.Player.IsPlaying).IsFalse();
        await Assert.That(harness.Player.Duration).IsGreaterThan(TimeSpan.Zero);
        await Assert.That(harness.Player.VideoSize.Width).IsEqualTo(MediaFiles.VideoSide);
        await Assert.That(harness.Player.StateText).IsEqualTo(harness.Player.PausedText);
    }

    /// <summary>Verifies that a picture is drawn smaller to fit an area narrower than it, and the player keeps the picture's own size.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Paint_AreaNarrowerThanThePicture_DrawsItSmaller(CancellationToken cancellationToken)
    {
        using var file = await MediaFiles.WriteVideoAsync(Shades, Frame, cancellationToken);
        var player = new MediaPlayer { Source = file.Path };
        await using var harness = new MediaPlayerHarness(new FakeMediaPlatform(false, null), player);
        harness.Driver.Paint();
        await harness.UntilAsync(() => !harness.Player.VideoSize.IsEmpty, cancellationToken);

        harness.Driver.Resize(MediaFiles.VideoSide / Twice, MediaFiles.VideoSide * Twice);
        harness.Driver.Paint();

        await Assert.That(harness.Player.VideoSize.Width).IsEqualTo(MediaFiles.VideoSide);
    }

    /// <summary>Verifies that a source set while the player is in a window is opened at once.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Source_WhileInAWindow_OpensAtOnce(CancellationToken cancellationToken)
    {
        using var file = await MediaFiles.WriteVideoAsync(Shades, Frame, cancellationToken);
        await using var harness = new MediaPlayerHarness(null);

        harness.Player.Source = file.Path;

        await Assert.That(harness.Player.Session).IsNotNull();
        await harness.UntilAsync(() => harness.Player.Duration > TimeSpan.Zero, cancellationToken);
    }

    /// <summary>Verifies that auto play plays to the end, signals the end once, and leaves the place at the end.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AutoPlay_PlaysToTheEnd(CancellationToken cancellationToken)
    {
        using var file = await MediaFiles.WriteVideoAsync(Shades, Frame, cancellationToken);
        await using var harness = new MediaPlayerHarness(new FakeMediaPlatform(false, null));
        harness.Driver.Host.Look = harness.Driver.Host.Look with { ReduceMotion = false };
        harness.Player.AutoPlay = true;

        harness.Player.Source = file.Path;
        await harness.UntilAsync(() => harness.EndedCount > 0, cancellationToken);

        await Assert.That(harness.EndedCount).IsEqualTo(1);
        await Assert.That(harness.Player.IsPlaying).IsFalse();
        await Assert.That(harness.Player.Position).IsEqualTo(harness.Player.Duration);
        await Assert.That(harness.Player.StateText).IsEqualTo(harness.Player.EndedText);
    }

    /// <summary>Verifies that auto play with reduced motion only shows the first picture.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AutoPlay_WithReducedMotion_WaitsForTheUser(CancellationToken cancellationToken)
    {
        using var file = await MediaFiles.WriteVideoAsync(Shades, Frame, cancellationToken);
        await using var harness = new MediaPlayerHarness(null);
        harness.Driver.Host.Look = harness.Driver.Host.Look with { ReduceMotion = true };
        harness.Player.AutoPlay = true;

        harness.Player.Source = file.Path;
        await harness.UntilAsync(() => !harness.Player.VideoSize.IsEmpty, cancellationToken);

        await Assert.That(harness.Player.IsPlaying).IsFalse();
        await Assert.That(harness.EndedCount).IsEqualTo(0);
    }

    /// <summary>Verifies that play then pause from code start and stop the media, and signal nothing as the user did not ask.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PlayAndPause_FromCode_ChangeTheStateWithoutSignalling(CancellationToken cancellationToken)
    {
        using var file = await MediaFiles.WriteVideoAsync(Shades, TimeSpan.FromMinutes(1), cancellationToken);
        await using var harness = new MediaPlayerHarness(null);
        harness.Player.Source = file.Path;
        await harness.UntilAsync(() => !harness.Player.VideoSize.IsEmpty, cancellationToken);

        harness.Player.Play();
        var playing = harness.Player.IsPlaying;
        var words = harness.Player.StateText;
        harness.Player.Pause();

        await Assert.That(playing).IsTrue();
        await Assert.That(words).IsEqualTo(harness.Player.PlayingText);
        await Assert.That(harness.Player.IsPlaying).IsFalse();
        await Assert.That(harness.Player.Bar.IsPlaying).IsFalse();
        await Assert.That(harness.Toggles).IsEmpty();
    }

    /// <summary>Verifies that the bar's button and seek bar drive the player and the user's changes are signalled.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TheBar_DrivesThePlayerAndSignals(CancellationToken cancellationToken)
    {
        using var file = await MediaFiles.WriteVideoAsync(Shades, Long, cancellationToken);
        await using var harness = new MediaPlayerHarness(null);
        harness.Player.Source = file.Path;
        await harness.UntilAsync(() => harness.Player.Duration > TimeSpan.Zero, cancellationToken);

        harness.Player.Bar.Toggle();
        harness.Player.Bar.Seek(Short);
        harness.Player.Bar.Toggle();

        await Assert.That(harness.Toggles).IsEquivalentTo([true, false]);
        await Assert.That(harness.Seeks).IsEquivalentTo([Short]);
        await Assert.That(harness.Player.Position).IsEqualTo(Short);
        await Assert.That(harness.Player.IsPlaying).IsFalse();
    }

    /// <summary>Verifies that a seek is kept within the media, previews the picture there, and takes a media that has ended back to play.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Seek_IsKeptWithinTheMediaAndPlayAfterTheEndRestarts(CancellationToken cancellationToken)
    {
        using var file = await MediaFiles.WriteVideoAsync(Shades, Frame, cancellationToken);
        await using var harness = new MediaPlayerHarness(new FakeMediaPlatform(false, null));
        harness.Driver.Host.Look = harness.Driver.Host.Look with { ReduceMotion = false };
        harness.Player.Source = file.Path;
        await harness.UntilAsync(() => harness.Player.Duration > TimeSpan.Zero, cancellationToken);

        harness.Player.Seek(TimeSpan.FromDays(1));
        var atEnd = harness.Player.Position;
        harness.Player.Position = TimeSpan.FromDays(-1);
        var atStart = harness.Player.Position;
        harness.Player.Play();
        await harness.UntilAsync(() => harness.EndedCount > 0, cancellationToken);
        harness.Player.Play();
        await harness.UntilAsync(() => harness.EndedCount > 1, cancellationToken);

        await Assert.That(atEnd).IsEqualTo(harness.Player.Duration);
        await Assert.That(atStart).IsEqualTo(TimeSpan.Zero);
        await Assert.That(harness.EndedCount).IsEqualTo(Twice);
    }

    /// <summary>Verifies that a loop plays on past the end without signalling it, and ends once looping is turned off.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Loop_PlaysOnPastTheEnd(CancellationToken cancellationToken)
    {
        using var file = await MediaFiles.WriteVideoAsync(Shades, Frame, cancellationToken);
        await using var harness = new MediaPlayerHarness(new FakeMediaPlatform(false, null));
        harness.Driver.Host.Look = harness.Driver.Host.Look with { ReduceMotion = false };
        harness.Player.Loop = true;
        harness.Player.AutoPlay = true;

        harness.Player.Source = file.Path;
        await Task.Delay(harness.Player.Duration + (Frame * Shades.Length * Twice), cancellationToken);
        _ = harness.Context.Drain();
        var endedWhileLooping = harness.EndedCount;
        harness.Player.Loop = false;
        await harness.UntilAsync(() => harness.EndedCount > 0, cancellationToken);

        await Assert.That(endedWhileLooping).IsEqualTo(0);
        await Assert.That(harness.EndedCount).IsEqualTo(1);
    }

    /// <summary>Verifies that the volume is kept between 0 and 1, and that muting keeps the volume.</summary>
    /// <param name="volume">The volume set.</param>
    /// <param name="expected">The volume kept.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0.5, 0.5)]
    [Arguments(-3.0, 0.0)]
    [Arguments(7.0, 1.0)]
    [Arguments(double.NaN, 1.0)]
    public async Task Volume_IsKeptBetweenZeroAndOne(double volume, double expected)
    {
        using var player = new MediaPlayer { Volume = volume, Muted = true };

        await Assert.That(player.Volume).IsEqualTo(expected);
        await Assert.That(player.Muted).IsTrue();
    }

    /// <summary>Verifies that media that cannot be played is reported as a failure, which stops the player and says why.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Source_NotMedia_Fails(CancellationToken cancellationToken)
    {
        using var file = await MediaFiles.WriteAsync("notes.txt", "not media"u8.ToArray(), cancellationToken);
        await using var harness = new MediaPlayerHarness(null);

        harness.Player.Source = file.Path;
        await harness.UntilAsync(() => harness.Failures.Count > 0, cancellationToken);

        await Assert.That(harness.Player.Error).IsNotEmpty();
        await Assert.That(harness.Player.StateText).IsEqualTo(harness.Player.Error);
        await Assert.That(harness.Player.IsPlaying).IsFalse();
        await Assert.That(harness.Player.IsBuffering).IsFalse();
    }

    /// <summary>Verifies that media can be loaded from a stream the player then owns.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Load_FromAStream_Opens(CancellationToken cancellationToken)
    {
        using var file = await MediaFiles.WriteVideoAsync(Shades, Frame, cancellationToken);
        var stream = new MemoryStream(await File.ReadAllBytesAsync(file.Path, cancellationToken));
        await using var harness = new MediaPlayerHarness(null);

        harness.Player.Load(stream);
        await harness.UntilAsync(() => harness.Player.Duration > TimeSpan.Zero, cancellationToken);
        var other = new MemoryStream();
        harness.Player.Load(other);

        await Assert.That(stream.CanRead).IsFalse();
        await Assert.That(other.CanRead).IsTrue();
        await Assert.That(harness.Player.Duration).IsEqualTo(TimeSpan.Zero);
        await Assert.That(() => harness.Player.Load(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that a stream loaded and then replaced by a path before the player is in a window is closed without being opened.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Load_ThenAnotherSource_ClosesTheFirstStream(CancellationToken cancellationToken)
    {
        using var file = await MediaFiles.WriteVideoAsync(Shades, Frame, cancellationToken);
        var stream = new MemoryStream();
        using var player = new MediaPlayer();

        player.Load(stream);
        player.Source = file.Path;

        await Assert.That(stream.CanRead).IsFalse();
    }

    /// <summary>Verifies that each acceleration ends in the mode the system and the window allow, and says why when it is not the one asked for.</summary>
    /// <param name="acceleration">The acceleration asked for.</param>
    /// <param name="hardware">Whether the system has a hardware decoder.</param>
    /// <param name="reasonGiven">Whether a reason is expected.</param>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(Acceleration.Auto, true, false)]
    [Arguments(Acceleration.Gpu, true, true)]
    [Arguments(Acceleration.Gpu, false, true)]
    [Arguments(Acceleration.Cpu, true, false)]
    public async Task Acceleration_OnAWindowThatDrawsOnTheCpu_PlaysInCpuMode(Acceleration acceleration, bool hardware, bool reasonGiven, CancellationToken cancellationToken)
    {
        using var file = await MediaFiles.WriteVideoAsync(Shades, Frame, cancellationToken);
        await using var harness = new MediaPlayerHarness(new FakeMediaPlatform(hardware, null));
        harness.Player.Acceleration = acceleration;

        harness.Player.Source = file.Path;
        await harness.UntilAsync(() => harness.Player.Duration > TimeSpan.Zero, cancellationToken);

        await Assert.That(harness.Player.ActiveAcceleration).IsEqualTo(Acceleration.Cpu);
        await Assert.That(harness.Player.AccelerationReason.Length > 0).IsEqualTo(reasonGiven);
        await Assert.That(harness.Accelerations).IsEmpty();
    }

    /// <summary>Verifies that a window on a GPU backend with a hardware decoder plays in GPU mode, and tells the owner of the change once.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Acceleration_OnAGpuWindowWithHardware_PlaysInGpuMode(CancellationToken cancellationToken)
    {
        using var file = await MediaFiles.WriteVideoAsync(Shades, Frame, cancellationToken);
        await using var harness = new MediaPlayerHarness(new FakeMediaPlatform(true, null));
        harness.Window.ReportedKind = RenderBackendKind.Vulkan;

        harness.Player.Source = file.Path;
        await harness.UntilAsync(() => harness.Player.Duration > TimeSpan.Zero, cancellationToken);

        await Assert.That(harness.Player.ActiveAcceleration).IsEqualTo(Acceleration.Gpu);
        await Assert.That(harness.Player.AccelerationReason).IsEmpty();
        await Assert.That(harness.Accelerations).IsEquivalentTo([Acceleration.Gpu]);
    }

    /// <summary>Verifies that a host with no window plays in CPU mode.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Acceleration_WithoutAWindow_PlaysInCpuMode(CancellationToken cancellationToken)
    {
        using var file = await MediaFiles.WriteVideoAsync(Shades, Frame, cancellationToken);
        await using var harness = new MediaPlayerHarness(new FakeMediaPlatform(true, null));
        harness.Driver.Host.Platform = null;

        harness.Player.Source = file.Path;
        await harness.UntilAsync(() => harness.Player.Duration > TimeSpan.Zero, cancellationToken);

        await Assert.That(harness.Player.ActiveAcceleration).IsEqualTo(Acceleration.Cpu);
    }

    /// <summary>Verifies that changing the source while media plays starts the new media and ignores the news of the old.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Source_Changed_ForgetsTheOldMedia(CancellationToken cancellationToken)
    {
        using var first = await MediaFiles.WriteVideoAsync(Shades, Long, cancellationToken);
        using var second = await MediaFiles.WriteVideoAsync(Shades[..Twice], Frame, cancellationToken);
        await using var harness = new MediaPlayerHarness(null);
        harness.Player.Source = first.Path;
        await harness.UntilAsync(() => harness.Player.Duration > Long, cancellationToken);

        harness.Player.Source = second.Path;
        await harness.UntilAsync(() => harness.Player.Duration > TimeSpan.Zero && harness.Player.Duration < Long, cancellationToken);

        await Assert.That(harness.Player.Position).IsEqualTo(TimeSpan.Zero);
        await Assert.That(harness.Player.IsPlaying).IsFalse();
    }
}
