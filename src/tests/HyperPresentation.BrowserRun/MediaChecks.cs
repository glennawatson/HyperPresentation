// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using System.Diagnostics;
using System.Globalization;
using HyperCodecs.Audio;
using HyperCodecs.Images.Jpeg;
using HyperCodecs.Matroska;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Platform;
using HyperPresentation.Platform.Browser;
using HyperPresentation.Rendering.Web;
using HyperPresentation.Testing;
using ReactiveUI.Primitives.Concurrency;

namespace HyperPresentation.BrowserRun;

/// <summary>
/// Checks that the media player's own session plays in a page: a video and a sound file made here are written to the page's
/// file system, read back by the managed decoders, shown, and handed to the browser's sound.
/// </summary>
internal static class MediaChecks
{
    /// <summary>The width and height of the video's pictures.</summary>
    private const int VideoSide = 16;

    /// <summary>The pictures of the video.</summary>
    private const int VideoFrames = 6;

    /// <summary>The milliseconds each picture is shown.</summary>
    private const int FrameMilliseconds = 40;

    /// <summary>The quality of the video's JPEG pictures.</summary>
    private const int JpegQuality = 90;

    /// <summary>The grey of the first picture, and the step to each next one.</summary>
    private const int GreyStep = 40;

    /// <summary>The samples a second of the sound.</summary>
    private const int SoundRate = 48_000;

    /// <summary>The channels of the sound.</summary>
    private const int SoundChannels = 2;

    /// <summary>The frames of the sound, which is over a second so that the page must hold the player back more than once.</summary>
    private const int SoundFrames = 57_600;

    /// <summary>The milliseconds to give a second check for sound after playback has already opened the device.</summary>
    private const int SoundRecheckMilliseconds = 500;

    /// <summary>The cycles a second of the sound's tone.</summary>
    private const double Tone = 440;

    /// <summary>How loud the tone is, of all a sample can hold.</summary>
    private const float Loudness = 0.1F;

    /// <summary>The seconds of sound the page may have waiting on the device: the room a full output leaves, a piece, and some slack.</summary>
    private const double MostAhead = 0.5;

    /// <summary>The seconds a play may end before the sound's own length, for a clock read just before its tick.</summary>
    private const double Early = 0.3;

    /// <summary>The numbers the page notes of the sound it schedules.</summary>
    private const int NotedNumbers = 5;

    /// <summary>The place of the scheduled frames among the noted numbers.</summary>
    private const int NotedFrames = 0;

    /// <summary>The place of the sample rate among the noted numbers.</summary>
    private const int NotedRate = 2;

    /// <summary>The place of the channels among the noted numbers.</summary>
    private const int NotedChannels = 3;

    /// <summary>The place of the most sound waiting on the device among the noted numbers.</summary>
    private const int NotedAhead = 4;

    /// <summary>Plays the video and the sound and reports what came of each.</summary>
    /// <param name="report">The report.</param>
    /// <returns>A task that completes when both were played.</returns>
    internal static async Task RunAllAsync(BrowserRunReport report)
    {
        await report.RunAsync(BrowserRunChecks.PagePlaysVideo, PlaysVideoAsync);
        await report.RunAsync(BrowserRunChecks.PageWaitsForSound, WaitsForSoundAsync);

        // Opening the system device for the first time can outlast the whole tone. Check it before measuring playback.
        var awake = await PageMethods.SoundAwakeAsync(Expect.Patience.TotalMilliseconds);
        PageMethods.WatchSound();
        await report.RunAsync(BrowserRunChecks.PagePlaysSoundInTime, PlaysSoundInTimeAsync);
        var noted = PageMethods.SoundSeen();
        if (awake || await PageMethods.SoundAwakeAsync(SoundRecheckMilliseconds))
        {
            await report.RunAsync(BrowserRunChecks.PageSchedulesSound, () => SchedulesSoundAsync(noted));
            return;
        }

        report.Missing(BrowserRunChecks.PageSchedulesSound, "This browser holds a page's sound back until a person uses the page.");
    }

    /// <summary>Checks the embedded sound module against a device that reports a state change before it can play.</summary>
    /// <returns>A task that completes when the device wakes.</returns>
    private static async Task WaitsForSoundAsync()
    {
        var source = EmbeddedModules.Read(typeof(PageSound).Assembly, "HyperPresentation.Platform.Browser.BrowserSound.js");
        var waited = await PageMethods.WaitsForRunningSoundAsync(EmbeddedModules.AddressOf(source));
        Expect.That(waited, "The first write must wait until the sound device is running.");
    }

    /// <summary>Plays a video of a few grey pictures to its end, and finds its pictures shown at their size.</summary>
    /// <returns>A task that completes when the video was played.</returns>
    private static async Task PlaysVideoAsync()
    {
        var bytes = new ArrayBufferWriter<byte>();
        var frameTime = TimeSpan.FromMilliseconds(FrameMilliseconds);
        var track = new MatroskaVideoTrack(MatroskaVideoCodec.MotionJpeg, VideoSide, VideoSide, default, frameTime);
        var frames = new MatroskaVideoFrame[VideoFrames];
        var pixels = new byte[VideoSide * VideoSide];
        for (var index = 0; index < frames.Length; index++)
        {
            var picture = new ArrayBufferWriter<byte>();
            pixels.AsSpan().Fill((byte)(GreyStep * (index + 1)));
            JpegEncoder.EncodeGray(pixels, new(VideoSide, VideoSide), JpegQuality, picture, CancellationToken.None);
            frames[index] = new(picture.WrittenMemory, frameTime * index, true);
        }

        MatroskaVideoEncoder.Encode(track, frames, bytes, CancellationToken.None);

        var played = await PlayAsync("sample.mkv", bytes.WrittenMemory);

        Expect.That(played.Error.Length == 0, $"The video should play, but failed: {played.Error}");
        Expect.That(played.Info is { HasVideo: true, HasSound: false, Mode: Acceleration.Cpu }, $"The video should open with pictures decoded on the CPU, but opened as {played.Info}.");
        Expect.That(played.Size == new Windowing.Rendering.SurfaceSize(VideoSide, VideoSide), $"The pictures should be shown at {VideoSide} pixels, but were {played.Size}.");
        Expect.That(played.FramesAsked > 0, "A shown picture should ask the window for a frame.");
        Expect.That((played.Told & MediaEvents.Resized) != 0, "The player should be told the size of the pictures.");
    }

    /// <summary>Plays a tone to its end, and finds it took the time the sound is long: the page held the player back, with no thread to wait on.</summary>
    /// <returns>A task that completes when the sound was played.</returns>
    private static async Task PlaysSoundInTimeAsync()
    {
        var samples = new float[SoundFrames * SoundChannels];
        for (var frame = 0; frame < SoundFrames; frame++)
        {
            var sample = Loudness * MathF.Sin((float)(Math.Tau * Tone * frame / SoundRate));
            samples.AsSpan(frame * SoundChannels, SoundChannels).Fill(sample);
        }

        var bytes = new ArrayBufferWriter<byte>();
        WaveEncoder.EncodePcm16(samples, SoundRate, SoundChannels, bytes, CancellationToken.None);
        const double seconds = (double)SoundFrames / SoundRate;

        var played = await PlayAsync("sample.wav", bytes.WrittenMemory);

        Expect.That(played.Error.Length == 0, $"The sound should play, but failed: {played.Error}");
        Expect.That(played.Info is { HasVideo: false, HasSound: true }, $"The sound should open with the page's sound output, but opened as {played.Info}.");
        Expect.That(played.Elapsed.TotalSeconds >= seconds - Early, $"{seconds} seconds of sound should take that long to play, but took {played.Elapsed.TotalSeconds}.");
    }

    /// <summary>Reads what the page noted of the sound it scheduled: every frame of the tone, at its rate and channels, and never far ahead of what is heard.</summary>
    /// <param name="noted">The numbers the page noted.</param>
    /// <returns>A completed task.</returns>
    private static Task SchedulesSoundAsync(string noted)
    {
        var numbers = noted.Split(' ');
        Expect.That(numbers.Length == NotedNumbers, $"The page should note {NotedNumbers} numbers of its sound, but noted: {noted}");
        var ahead = double.Parse(numbers[NotedAhead], CultureInfo.InvariantCulture);
        Expect.That(int.Parse(numbers[NotedFrames], CultureInfo.InvariantCulture) == SoundFrames, $"Every one of {SoundFrames} frames should be scheduled, but the page noted: {noted}");
        Expect.That(int.Parse(numbers[NotedRate], CultureInfo.InvariantCulture) == SoundRate, $"The sound should be scheduled at {SoundRate} samples a second, but the page noted: {noted}");
        Expect.That(int.Parse(numbers[NotedChannels], CultureInfo.InvariantCulture) == SoundChannels, $"The sound should be scheduled on {SoundChannels} channels, but the page noted: {noted}");
        Expect.That(ahead is > 0 and < MostAhead, $"No more than {MostAhead} seconds of sound should wait on the device, but the page noted: {noted}");
        return Task.CompletedTask;
    }

    /// <summary>Writes a media file to the page's file system and plays it to its end through the media player's session.</summary>
    /// <param name="name">The file's name.</param>
    /// <param name="file">The file's bytes.</param>
    /// <returns>What came of the play.</returns>
    private static async Task<PlayedMedia> PlayAsync(string name, ReadOnlyMemory<byte> file)
    {
        var folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N", CultureInfo.InvariantCulture));
        _ = Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, name);
        await File.WriteAllBytesAsync(path, file);

        var framesAsked = 0;
        var told = MediaEvents.None;
        using var presentation = new VideoPresentation(() => framesAsked++);
        var clock = new MediaClock(TimeProvider.System);
        var mailbox = new MediaMailbox(ImmediateSequencer.Instance, events => told |= events);
        var settings = new MediaSettings(PlatformHost.CreateMedia(), Acceleration.Auto, false, true, TimeProvider.System);
        var started = Stopwatch.GetTimestamp();
        try
        {
            using var session = new MediaSession(() => MediaStreams.Open(path, settings, presentation, clock), new(0, true, false), clock, new(), mailbox);
            await Expect.EventuallyAsync(() => (told & (MediaEvents.Ended | MediaEvents.Failed)) != 0, $"{name} should play to its end.");
            return new(told, mailbox.Info, mailbox.Error, presentation.Size, framesAsked, Stopwatch.GetElapsedTime(started));
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }
}
