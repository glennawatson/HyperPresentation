// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks the one-shot playback of a synthetic video file written by the test, for any run of shades and frame lengths, with every kind of platform and acceleration.</summary>
public sealed class VideoPlaybackFuzzTests
{
    /// <summary>The most frames in the file.</summary>
    private const int MostFrames = 4;

    /// <summary>The longest frame in milliseconds.</summary>
    private const int MostMilliseconds = 20;

    /// <summary>How many files each property tries; each is written and played, so there are few.</summary>
    private const int Runs = 15;

    /// <summary>Verifies a file of any shades plays to the end, shows a picture the size of the video, and asks the window to draw.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task PlayAsync_AnyVideo_ShowsItsPictures(CancellationToken cancellationToken)
    {
        var checkedCases = 0;
        await Gen.Select(Gen.Byte.Array[1, MostFrames], Gen.Int[1, MostMilliseconds], Gen.Enum<Acceleration>(), Gen.Bool).SampleAsync(
            async (shades, milliseconds, acceleration, hardware) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var file = await MediaFiles.WriteVideoAsync(shades, TimeSpan.FromMilliseconds(milliseconds), cancellationToken);
                var requests = 0;
                using var presentation = new VideoPresentation(() => Interlocked.Increment(ref requests));
                var settings = new MediaSettings(new FakeMediaPlatform(hardware, null), acceleration, false, false, TimeProvider.System);
                await VideoPlayback.PlayAsync(file.Path, presentation, settings, cancellationToken);
                return presentation.Size.Width == MediaFiles.VideoSide && presentation.Size.Height == MediaFiles.VideoSide && Volatile.Read(ref requests) > 0;
            },
            iter: Runs,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies a token that is already cancelled stops playback before anything opens.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PlayAsync_CancelledToken_StopsBeforeOpening()
    {
        using var presentation = new VideoPresentation(static () => { });
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        await Assert.That(async () => await VideoPlayback.PlayAsync("missing.mp4", presentation, cancelled.Token)).Throws<OperationCanceledException>();
    }
}
