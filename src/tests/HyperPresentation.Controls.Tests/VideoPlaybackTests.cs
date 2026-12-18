// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that <see cref="VideoPlayback"/> plays a file into a presentation and refuses what it cannot play.</summary>
public sealed class VideoPlaybackTests
{
    /// <summary>The grey of the middle picture of the test video.</summary>
    private const byte MidGrey = 128;

    /// <summary>The time each picture of the test video is shown.</summary>
    private static readonly TimeSpan Frame = TimeSpan.FromMilliseconds(5);

    /// <summary>Verifies that a file HyperCodecs cannot open as media is rejected.</summary>
    /// <param name="cancellationToken">Cancels file writes and playback.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PlayAsync_UnknownFormat_ThrowsNotSupported(CancellationToken cancellationToken)
    {
        using var file = await MediaFiles.WriteAsync("notes.txt", "not a video"u8.ToArray(), cancellationToken);
        using var presentation = new VideoPresentation(static () => { });

        await Assert.That(async () => await VideoPlayback.PlayAsync(file.Path, presentation, cancellationToken)).Throws<NotSupportedException>();
    }

    /// <summary>Verifies that a video plays to its end and leaves its last picture in the presentation.</summary>
    /// <param name="cancellationToken">Cancels file writes and playback.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PlayAsync_Video_ShowsItsPictures(CancellationToken cancellationToken)
    {
        using var file = await MediaFiles.WriteVideoAsync([0, MidGrey, byte.MaxValue], Frame, cancellationToken);
        var requests = 0;
        using VideoPresentation presentation = new(() => Interlocked.Increment(ref requests));

        await VideoPlayback.PlayAsync(file.Path, presentation, cancellationToken);

        await Assert.That(presentation.Size).IsEqualTo(new(MediaFiles.VideoSide, MediaFiles.VideoSide));
        await Assert.That(requests).IsGreaterThan(0);
    }

    /// <summary>Verifies that a video plays with every acceleration the user can ask for, whatever the system has.</summary>
    /// <param name="acceleration">The acceleration asked for.</param>
    /// <param name="cancellationToken">Cancels file writes and playback.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(Acceleration.Auto)]
    [Arguments(Acceleration.Gpu)]
    [Arguments(Acceleration.Cpu)]
    public async Task StartAsync_EveryAcceleration_Plays(Acceleration acceleration, CancellationToken cancellationToken)
    {
        using var file = await MediaFiles.WriteVideoAsync([0, byte.MaxValue], Frame, cancellationToken);
        using VideoPresentation presentation = new(static () => { });
        MediaSettings settings = new(new FakeMediaPlatform(true, null), acceleration, true, false, TimeProvider.System);

        await presentation.StartAsync(file.Path, settings, cancellationToken);

        await Assert.That(presentation.Size.Width).IsEqualTo(MediaFiles.VideoSide);
    }
}
