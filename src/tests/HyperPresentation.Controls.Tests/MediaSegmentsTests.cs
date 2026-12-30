// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperCodecs;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks one stretch of playback: reading, showing, dropping late pictures, playing sound and stopping.</summary>
public sealed class MediaSegmentsTests
{
    /// <summary>The pictures of the test video.</summary>
    private const int Frames = 6;

    /// <summary>The seconds each picture of the test video is shown.</summary>
    private const double FrameSeconds = 0.02;

    /// <summary>The picture a preview or a seek goes to.</summary>
    private const int PreviewFrame = 2;

    /// <summary>The picture a seek goes to, near the end.</summary>
    private const int SeekFrame = 4;

    /// <summary>The gain the sound is played at.</summary>
    private const float Half = 0.5F;

    /// <summary>A frame time so short that every picture is due at once.</summary>
    private const double Instant = 0.0001;

    /// <summary>The length of the sound-only file, in seconds.</summary>
    private const double SoundOnlySeconds = 0.1;

    /// <summary>Verifies that a silent video plays to its end, shows its pictures and reports its size and place.</summary>
    /// <param name="cancellationToken">Stops the playback.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RunAsync_SilentVideo_ShowsEveryPicture(CancellationToken cancellationToken)
    {
        using var rig = Rig(Frames, FrameSeconds, false, null, Acceleration.Cpu, cancellationToken);

        var ended = await rig.RunAsync(new(0, true, false), cancellationToken);

        await Assert.That(ended).IsTrue();
        await Assert.That(rig.Presentation.Size).IsEqualTo(new(MediaFiles.VideoSide, MediaFiles.VideoSide));
        await Assert.That(rig.Requests).IsGreaterThan(0);
        await Assert.That(rig.AllTold & MediaEvents.Resized).IsEqualTo(MediaEvents.Resized);
        await Assert.That(rig.Mailbox.IsBuffering).IsFalse();
        await Assert.That(rig.Clock.Position).IsGreaterThanOrEqualTo((Frames - 1) * FrameSeconds);
    }

    /// <summary>Verifies that a video with sound plays every sample of its sound and keeps the clock with what is heard.</summary>
    /// <param name="cancellationToken">Stops the playback.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RunAsync_VideoWithSound_PlaysTheSound(CancellationToken cancellationToken)
    {
        var audio = new FakeAudioOutput();
        using var rig = Rig(Frames, FrameSeconds, true, audio, Acceleration.Auto, cancellationToken);
        rig.Controls.SetGain(Half);

        var ended = await rig.RunAsync(new(0, true, false), cancellationToken);

        await Assert.That(ended).IsTrue();
        await Assert.That(audio.Samples).IsEqualTo(rig.Container.CountSamples());
        await Assert.That(rig.Streams.Info.HasSound).IsTrue();
    }

    /// <summary>Verifies that the player asks the output for room before every write, which is what holds it back on a host where a write may not wait.</summary>
    /// <param name="cancellationToken">Stops the playback.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RunAsync_VideoWithSound_WaitsForRoomBeforeEachWrite(CancellationToken cancellationToken)
    {
        var audio = new FakeAudioOutput();
        using var rig = Rig(Frames, FrameSeconds, true, audio, Acceleration.Auto, cancellationToken);

        _ = await rig.RunAsync(new(0, true, false), cancellationToken);

        await Assert.That(audio.Writes).IsGreaterThan(0);
        await Assert.That(audio.RoomWaits).IsEqualTo(audio.Writes);
    }

    /// <summary>Verifies that a sound output that is not available, or does not start, leaves the video silent.</summary>
    /// <param name="available">Whether the output says it is available.</param>
    /// <param name="starts">Whether the output starts.</param>
    /// <param name="cancellationToken">Stops the playback.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false, true)]
    [Arguments(true, false)]
    public async Task Open_UnusableSoundOutput_PlaysSilently(bool available, bool starts, CancellationToken cancellationToken)
    {
        var audio = new FakeAudioOutput { IsAvailable = available, StartsOk = starts };
        using var rig = Rig(Frames, FrameSeconds, true, audio, Acceleration.Auto, cancellationToken);

        var ended = await rig.RunAsync(new(0, true, false), cancellationToken);

        await Assert.That(ended).IsTrue();
        await Assert.That(rig.Streams.Info.HasSound).IsFalse();
        await Assert.That(audio.Samples).IsEqualTo(0L);
    }

    /// <summary>Verifies that a sound output that refuses its samples does not stop the video.</summary>
    /// <param name="cancellationToken">Stops the playback.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RunAsync_RefusedSound_StillPlaysThePictures(CancellationToken cancellationToken)
    {
        var audio = new FakeAudioOutput { AcceptsOk = false };
        using var rig = Rig(Frames, FrameSeconds, true, audio, Acceleration.Auto, cancellationToken);

        var ended = await rig.RunAsync(new(0, true, false), cancellationToken);

        await Assert.That(ended).IsTrue();
        await Assert.That(rig.Presentation.Size.Width).IsEqualTo(MediaFiles.VideoSide);
    }

    /// <summary>Verifies that a preview shows the picture at the place at once, plays no sound and leaves the clock held.</summary>
    /// <param name="cancellationToken">Stops the playback.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RunAsync_Preview_ShowsOnePictureAndStops(CancellationToken cancellationToken)
    {
        var audio = new FakeAudioOutput();
        using var rig = Rig(Frames, FrameSeconds, true, audio, Acceleration.Auto, cancellationToken);

        var ended = await rig.RunAsync(new(FrameSeconds * PreviewFrame, false, true), cancellationToken);

        await Assert.That(ended).IsTrue();
        await Assert.That(rig.Requests).IsEqualTo(1);
        await Assert.That(audio.Samples).IsEqualTo(0L);
        await Assert.That(rig.Clock.IsRunning).IsFalse();
        await Assert.That(rig.Mailbox.Position).IsEqualTo(TimeSpan.FromSeconds(FrameSeconds * PreviewFrame));
    }

    /// <summary>Verifies that a preview shows only the first of two pictures a packet gives at once.</summary>
    /// <param name="cancellationToken">Stops the playback.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RunAsync_PreviewOfPicturesGivenTogether_ShowsOnlyTheFirst(CancellationToken cancellationToken)
    {
        var container = FakeMediaContainer.Build(Frames, FrameSeconds, false, cancellationToken);
        using var rig = new MediaRig(container, new FakeMediaPlatform(false, null) { Bursts = true }, Acceleration.Auto, false, TimeProvider.System);

        var ended = await rig.RunAsync(new(0, false, true), cancellationToken);

        await Assert.That(ended).IsTrue();
        await Assert.That(rig.Requests).IsEqualTo(1);
    }

    /// <summary>Verifies that a request to stop shows nothing, reads nothing and says so.</summary>
    /// <param name="cancellationToken">Stops the playback.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RunAsync_Stop_ShowsNothing(CancellationToken cancellationToken)
    {
        using var rig = Rig(Frames, FrameSeconds, false, null, Acceleration.Auto, cancellationToken);

        var ended = await rig.RunAsync(new(FrameSeconds, false, false), cancellationToken);

        await Assert.That(ended).IsFalse();
        await Assert.That(rig.Requests).IsEqualTo(0);
        await Assert.That(rig.Clock.Position).IsEqualTo(FrameSeconds);
    }

    /// <summary>Verifies that playing from a place seeks the file there and skips the pictures before it.</summary>
    /// <param name="cancellationToken">Stops the playback.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RunAsync_FromAPlace_SeeksTheFile(CancellationToken cancellationToken)
    {
        using var rig = Rig(Frames, FrameSeconds, false, null, Acceleration.Auto, cancellationToken);

        var ended = await rig.RunAsync(new(FrameSeconds * SeekFrame, true, false), cancellationToken);

        await Assert.That(ended).IsTrue();
        await Assert.That(rig.Container.Seeks).IsEqualTo(1);
        await Assert.That(rig.Requests).IsLessThanOrEqualTo(Frames - SeekFrame);
    }

    /// <summary>Verifies that a run that starts at the start of a file that has not been read does not seek, and one after it does.</summary>
    /// <param name="cancellationToken">Stops the playback.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RunAsync_FromTheStart_SeeksOnlyOnceTheFileWasRead(CancellationToken cancellationToken)
    {
        using var rig = Rig(PreviewFrame, FrameSeconds, false, null, Acceleration.Auto, cancellationToken);

        _ = await rig.RunAsync(new(0, true, false), cancellationToken);
        var first = rig.Container.Seeks;
        _ = await rig.RunAsync(new(0, true, false), cancellationToken);

        await Assert.That(first).IsEqualTo(0);
        await Assert.That(rig.Container.Seeks).IsEqualTo(1);
    }

    /// <summary>Verifies that pictures that are late, because the clock already passed the next one, are not all shown.</summary>
    /// <param name="cancellationToken">Stops the playback.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RunAsync_PicturesAllDue_DropsTheLateOnes(CancellationToken cancellationToken)
    {
        var clock = new HeldClock();
        var container = FakeMediaContainer.Build(Frames, Instant, false, cancellationToken);
        using var rig = new MediaRig(container, new FakeMediaPlatform(false, null), Acceleration.Auto, false, clock);

        // The clock stands at the first picture's time until it is moved, so that picture is shown and the run then waits for the
        // second while every other picture is decoded and queued behind it.
        var running = rig.RunAsync(new(0, true, false), cancellationToken);
        await clock.Waiting.WaitAsync(cancellationToken);
        await container.Drained.WaitAsync(cancellationToken);
        clock.Advance(TimeSpan.FromSeconds(MediaRig.PatienceSeconds));
        _ = await running;

        // The first and the last: every picture between them was already late when its turn came.
        await Assert.That(rig.Requests).IsEqualTo(1 + 1);
    }

    /// <summary>Verifies that cancelling stops a run that waits for a picture to be due.</summary>
    /// <param name="cancellationToken">Stops the playback.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RunAsync_Cancelled_Stops(CancellationToken cancellationToken)
    {
        using var rig = Rig(Frames, MediaRig.PatienceSeconds, true, new(), Acceleration.Auto, cancellationToken);
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var running = rig.RunAsync(new(0, true, false), stop.Token);

        await stop.CancelAsync();

        await Assert.That(async () => await running).Throws<OperationCanceledException>();
    }

    /// <summary>Verifies that a packet the decoder rejects ends the run with the decoder's error and stops the other tasks.</summary>
    /// <param name="cancellationToken">Stops the playback.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RunAsync_DamagedPicture_ThrowsAndStops(CancellationToken cancellationToken)
    {
        var container = FakeMediaContainer.Build(PreviewFrame, FrameSeconds, true, cancellationToken);
        container.Damage();
        using var rig = new MediaRig(container, new FakeMediaPlatform(false, new FakeAudioOutput()), Acceleration.Auto, false, TimeProvider.System);

        await Assert.That(async () => await rig.RunAsync(new(0, true, false), cancellationToken)).Throws<InvalidDataException>();
    }

    /// <summary>Verifies that a file that cannot be read part way ends the run with the read error and stops the picture and sound tasks.</summary>
    /// <param name="cancellationToken">Stops the playback.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RunAsync_ReadFails_ThrowsAndStops(CancellationToken cancellationToken)
    {
        var template = FakeMediaContainer.Build(Frames, FrameSeconds, true, cancellationToken);
        var container = template.Truncated(PreviewFrame);
        using var rig = new MediaRig(container, new FakeMediaPlatform(false, new FakeAudioOutput()), Acceleration.Auto, false, TimeProvider.System);

        await Assert.That(async () => await rig.RunAsync(new(0, true, false), cancellationToken)).Throws<IOException>();
    }

    /// <summary>Verifies that opening picks the hardware decoder when the system has one and the acceleration allows it, and says which mode is in use.</summary>
    /// <param name="acceleration">The acceleration asked for.</param>
    /// <param name="hardware">Whether the system has a hardware decoder.</param>
    /// <param name="gpuWindow">Whether the window draws on the GPU.</param>
    /// <param name="expected">The mode expected.</param>
    /// <param name="cancellationToken">Stops the playback.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(Acceleration.Auto, true, true, Acceleration.Gpu)]
    [Arguments(Acceleration.Auto, true, false, Acceleration.Cpu)]
    [Arguments(Acceleration.Auto, false, true, Acceleration.Cpu)]
    [Arguments(Acceleration.Gpu, true, true, Acceleration.Gpu)]
    [Arguments(Acceleration.Gpu, true, false, Acceleration.Cpu)]
    [Arguments(Acceleration.Gpu, false, true, Acceleration.Cpu)]
    [Arguments(Acceleration.Cpu, true, true, Acceleration.Cpu)]
    public async Task Open_PicksTheModeFromTheAccelerationTheSystemAndTheWindow(Acceleration acceleration, bool hardware, bool gpuWindow, Acceleration expected, CancellationToken cancellationToken)
    {
        using var rig = new MediaRig(FakeMediaContainer.Build(1, FrameSeconds, false, cancellationToken), new FakeMediaPlatform(hardware, null), acceleration, gpuWindow, TimeProvider.System);

        await Assert.That(rig.Streams.Mode).IsEqualTo(expected);
        await Assert.That(rig.Streams.Info.Mode).IsEqualTo(expected);
        await Assert.That(rig.Streams.Reason.Length > 0).IsEqualTo(acceleration == Acceleration.Gpu && expected == Acceleration.Cpu);
    }

    /// <summary>Verifies that a file no container reads, or that has no track HyperCodecs decodes, is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Open_NothingToPlay_ThrowsNotSupported()
    {
        var unknown = new FakeMediaContainer([new(0, MediaTrackKind.Video, MediaCodec.Unknown, 0, 0, 0, 1, 1, default)], [], TimeSpan.Zero);
        using var presentation = new VideoPresentation(static () => { });
        var settings = new MediaSettings(new FakeMediaPlatform(false, null), Acceleration.Auto, false, true, TimeProvider.System);

        await Assert.That(() => MediaStreams.Open((MediaContainer?)null, settings, presentation, new(TimeProvider.System))).Throws<NotSupportedException>();
        await Assert.That(() => MediaStreams.Open(unknown, settings, presentation, new(TimeProvider.System))).Throws<NotSupportedException>();
        await Assert.That(unknown.IsDisposed).IsTrue();
    }

    /// <summary>Verifies that a sound-only file plays its sound, runs the clock from it and shows no picture.</summary>
    /// <param name="cancellationToken">Stops the playback.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RunAsync_SoundOnly_PlaysAndMovesThePlace(CancellationToken cancellationToken)
    {
        var audio = new FakeAudioOutput();
        var packets = new List<FakePacket>();
        for (var at = 0.0; at < SoundOnlySeconds; at += FakeMediaContainer.SoundSeconds)
        {
            packets.Add(new(0, at, FakeMediaContainer.SoundSeconds, new byte[(int)(FakeMediaContainer.SoundSeconds * FakeMediaContainer.SoundRate) * FakeMediaContainer.SoundFrameBytes]));
        }

        var container = new FakeMediaContainer([MediaFiles.AudioTrack(0)], packets, TimeSpan.FromSeconds(SoundOnlySeconds));
        using var rig = new MediaRig(container, new FakeMediaPlatform(false, audio), Acceleration.Auto, false, TimeProvider.System);

        var ended = await rig.RunAsync(new(0, true, false), cancellationToken);

        await Assert.That(ended).IsTrue();
        await Assert.That(audio.Samples).IsGreaterThan(0L);
        await Assert.That(rig.Requests).IsEqualTo(0);
        await Assert.That(rig.Clock.Position).IsGreaterThan(0);
    }

    /// <summary>Verifies that a file with sound plays silently when the system gives no sound output.</summary>
    /// <param name="cancellationToken">Stops the playback.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Open_SoundButNoOutput_PlaysSilently(CancellationToken cancellationToken)
    {
        using var rig = Rig(Frames, FrameSeconds, true, null, Acceleration.Auto, cancellationToken);

        var ended = await rig.RunAsync(new(0, true, false), cancellationToken);

        await Assert.That(ended).IsTrue();
        await Assert.That(rig.Streams.Info.HasSound).IsFalse();
    }

    /// <summary>Verifies that a picture with no time is shown with the one before it, and that pictures a seek lands before the place are not shown.</summary>
    /// <param name="cancellationToken">Stops the playback.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RunAsync_KeyPictureBeforeThePlace_IsSkippedAndAPictureWithNoTimeFollowsTheLast(CancellationToken cancellationToken)
    {
        var packets = new List<FakePacket>
        {
            new(0, 0, FrameSeconds, MediaFiles.Jpeg(0, cancellationToken).ToArray()),
            new(0, double.NaN, FrameSeconds, MediaFiles.Jpeg(1, cancellationToken).ToArray()),
            new(0, FrameSeconds * PreviewFrame, FrameSeconds, MediaFiles.Jpeg(byte.MaxValue, cancellationToken).ToArray()),
        };
        var container = new FakeMediaContainer([MediaFiles.MotionJpegTrack(0)], packets, TimeSpan.FromSeconds(FrameSeconds * Frames)) { SeeksToStart = true };
        using var rig = new MediaRig(container, new FakeMediaPlatform(false, null), Acceleration.Auto, false, TimeProvider.System);

        var ended = await rig.RunAsync(new(FrameSeconds * PreviewFrame, true, false), cancellationToken);

        await Assert.That(ended).IsTrue();
        await Assert.That(rig.Requests).IsEqualTo(1);
    }

    /// <summary>Verifies that sound that ends before the place is skipped and sound with no length is kept.</summary>
    /// <param name="cancellationToken">Stops the playback.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RunAsync_SoundBeforeThePlace_IsSkippedAndSoundWithNoLengthIsKept(CancellationToken cancellationToken)
    {
        var audio = new FakeAudioOutput();
        var bytes = new byte[(int)(FakeMediaContainer.SoundSeconds * FakeMediaContainer.SoundRate) * FakeMediaContainer.SoundFrameBytes];
        var packets = new List<FakePacket> { new(0, 0, FakeMediaContainer.SoundSeconds, bytes), new(0, SoundOnlySeconds, 0, bytes) };
        var container = new FakeMediaContainer([MediaFiles.AudioTrack(0)], packets, TimeSpan.FromSeconds(SoundOnlySeconds)) { SeeksToStart = true };
        using var rig = new MediaRig(container, new FakeMediaPlatform(false, audio), Acceleration.Auto, false, TimeProvider.System);

        var ended = await rig.RunAsync(new(SoundOnlySeconds * Half, true, false), cancellationToken);

        await Assert.That(ended).IsTrue();
        await Assert.That(audio.Samples).IsEqualTo(bytes.Length / sizeof(short));
    }

    /// <summary>
    /// Verifies a decoder whose pictures arrive later is waited on before each packet and once at the end, and is asked for each
    /// picture as ready pixels, which the player converts itself when the decoder has none.
    /// </summary>
    /// <param name="givesPixels">Whether the decoder hands its pictures over as ready pixels.</param>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task RunAsync_WaitsOnADecoderWhosePicturesArriveLater(bool givesPixels, CancellationToken cancellationToken)
    {
        var container = FakeMediaContainer.Build(Frames, FrameSeconds, false, cancellationToken);
        var platform = new FakeMediaPlatform(false, null) { Defers = true, GivesPixels = givesPixels };
        using var rig = new MediaRig(container, platform, Acceleration.Auto, false, TimeProvider.System);

        var ended = await rig.RunAsync(new(0, true, false), cancellationToken);
        var decoder = platform.Deferred!;

        using (Assert.Multiple())
        {
            await Assert.That(ended).IsTrue();
            await Assert.That(decoder.ReadyWaits).IsEqualTo(Frames);
            await Assert.That(decoder.FinishedWaits).IsEqualTo(1);
            await Assert.That(decoder.Asked).IsEqualTo(Frames);
        }
    }

    /// <summary>Verifies a slot takes a picture as the pixels its decoder holds, and converts the picture when the decoder holds none.</summary>
    /// <param name="givesPixels">Whether the decoder hands its pictures over as ready pixels.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Slot_TakesReadyPixelsFromADecoderThatHoldsThem(bool givesPixels)
    {
        const int side = 2;
        using var inner = VideoDecoders.Create(new(0, MediaTrackKind.Video, MediaCodec.MotionJpeg, 0, 0, 0, side, side, default))!;
        using var decoder = new FakeDeferredVideoDecoder(inner, givesPixels);
        using var presentation = new VideoPresentation(static () => { });
        var slot = new MediaPictureSlot();

        slot.Fill(new(side, side, 0), MediaCodec.MotionJpeg, decoder, 0, CancellationToken.None);
        slot.Show(presentation);
        var shown = presentation.Exchange(new byte[side * side * sizeof(uint)], side, side)!;
        slot.Release();

        using (Assert.Multiple())
        {
            await Assert.That(decoder.Asked).IsEqualTo(1);
            await Assert.That(shown[0] == FakeDeferredVideoDecoder.PixelValue).IsEqualTo(givesPixels);
            await Assert.That(() => slot.Fill(null!, MediaCodec.MotionJpeg, decoder, 0, CancellationToken.None)).Throws<ArgumentNullException>();
        }
    }

    /// <summary>Opens a rig on a generated file.</summary>
    /// <param name="frames">The number of pictures.</param>
    /// <param name="frameSeconds">The time each picture is shown.</param>
    /// <param name="sound">Whether the file has sound.</param>
    /// <param name="audio">The sound output the system gives, or <see langword="null"/> for none.</param>
    /// <param name="acceleration">The acceleration asked for.</param>
    /// <param name="cancellationToken">Cancels encoding.</param>
    /// <returns>The rig.</returns>
    private static MediaRig Rig(int frames, double frameSeconds, bool sound, FakeAudioOutput? audio, Acceleration acceleration, CancellationToken cancellationToken) =>
        new(FakeMediaContainer.Build(frames, frameSeconds, sound, cancellationToken), new FakeMediaPlatform(false, audio), acceleration, false, TimeProvider.System);
}
