// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks the opened streams of a small synthetic video, with or without sound, on a platform with or without hardware and sound output, for every choice of acceleration.</summary>
public sealed class MediaStreamsFuzzTests
{
    /// <summary>The most frames in the video.</summary>
    private const int MostFrames = 4;

    /// <summary>The seconds each frame lasts.</summary>
    private const double FrameSeconds = 0.02;

    /// <summary>The bit that says the platform has a hardware decoder.</summary>
    private const int HardwareBit = 1;

    /// <summary>The bit that says the sound output is available.</summary>
    private const int AudioBit = 2;

    /// <summary>The bit that says the platform has no reason to give when it has no hardware.</summary>
    private const int SilentBit = 4;

    /// <summary>The largest number of the bits together.</summary>
    private const int AllPlatforms = 7;

    /// <summary>Verifies the streams tell what was opened: the duration, whether there is a picture and sound, and a mode that follows the choice of acceleration.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Open_AnyPlatformAndAcceleration_TellsWhatWasOpened(CancellationToken cancellationToken)
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[1, MostFrames], Gen.Bool, Gen.Int[0, AllPlatforms], Gen.Enum<Acceleration>(), Gen.Bool).Sample(
            (frames, sound, platformBits, acceleration, gpuWindow) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var hardware = (platformBits & HardwareBit) != 0;
                var audioAvailable = (platformBits & AudioBit) != 0;
                var silent = (platformBits & SilentBit) != 0;
                var audio = new FakeAudioOutput { IsAvailable = audioAvailable };
                var platform = new FakeMediaPlatform(hardware, audio) { IsSilent = silent };
                var container = FakeMediaContainer.Build(frames, FrameSeconds, sound, cancellationToken);
                using var presentation = new VideoPresentation(static () => { });
                var clock = new MediaClock(TimeProvider.System);
                var streams = MediaStreams.Open(container, new(platform, acceleration, gpuWindow, true, TimeProvider.System), presentation, clock);
                var info = streams.Info;
                var sound1 = !sound || streams.Sound is not null || !audioAvailable;
                var told = info.Duration == container.Duration && info.HasVideo == (streams.Video is not null) && info.HasSound == (streams.Output is not null);
                var cpuHonoured = acceleration != Acceleration.Cpu || streams.Mode == Acceleration.Cpu;
                var settled = Enum.IsDefined(streams.Mode) && streams.Video is not null && sound1 && ReferenceEquals(streams.Container, container) && ReferenceEquals(streams.Clock, clock);
                streams.Dispose();
                streams.Dispose();
                return told && cpuHonoured && settled;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies opening a path that is not a media file is refused.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Open_PathThatIsNotMedia_IsRefused(CancellationToken cancellationToken)
    {
        using var file = await MediaFiles.WriteAsync("notes.txt", "not a video"u8.ToArray(), cancellationToken);
        using var presentation = new VideoPresentation(static () => { });
        var settings = new MediaSettings(new FakeMediaPlatform(false, null), Acceleration.Auto, false, true, TimeProvider.System);

        await Assert.That(() => MediaStreams.Open(file.Path, settings, presentation, new(TimeProvider.System))).Throws<NotSupportedException>();
    }
}
