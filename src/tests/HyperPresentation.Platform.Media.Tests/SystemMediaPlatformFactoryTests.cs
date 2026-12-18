// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperCodecs;

namespace HyperPresentation.Platform.Media.Tests;

/// <summary>Checks <see cref="SystemMediaPlatform"/> over the factories a platform project gives it, with made-up ones, so no system is needed.</summary>
public sealed class SystemMediaPlatformFactoryTests
{
    /// <summary>The side of the test picture.</summary>
    private const int Side = 64;

    /// <summary>The times the decoder factory is asked: once for the decoder and once for the hardware decoder.</summary>
    private const int AskedTwice = 2;

    /// <summary>Verifies the sound output is the factory's, wrapped, and is none when the factory has none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CreateAudioOutput_IsTheFactorysOutputOrNone()
    {
        var made = new RecordingStreamingOutput();
        var with = new SystemMediaPlatform(VideoDecoders.Create, () => made);
        var without = new SystemMediaPlatform(VideoDecoders.Create, static () => null);

        using var output = with.CreateAudioOutput();
        _ = output!.Start(1, AskedTwice);

        await Assert.That(output).IsNotNull();
        await Assert.That(output.Latency).IsEqualTo(RecordingStreamingOutput.ReportedLatency);
        await Assert.That(made.Calls).Contains("Start 1 2");
        await Assert.That(without.CreateAudioOutput()).IsNull();
    }

    /// <summary>Verifies the decoders come from the factory, and only a decoder from outside HyperCodecs is called hardware.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Decoders_ComeFromTheFactory()
    {
        var asked = new List<MediaCodec>();
        var platform = new SystemMediaPlatform(
            track =>
            {
                asked.Add(track.Codec);
                return VideoDecoders.Create(track);
            },
            static () => null);
        var track = new MediaTrack(0, MediaTrackKind.Video, MediaCodec.MotionJpeg, 0, 0, 0, Side, Side, default);

        using var decoder = platform.CreateDecoder(track, out var hardware);
        var hardwareOnly = platform.CreateHardwareDecoder(track, out var reason);

        await Assert.That(decoder).IsNotNull();
        await Assert.That(hardware).IsFalse();
        await Assert.That(hardwareOnly).IsNull();
        await Assert.That(reason).IsNotEmpty();
        await Assert.That(asked).Count().IsEqualTo(AskedTwice);
    }

    /// <summary>Verifies missing factories are refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Constructor_RefusesMissingFactories()
    {
        await Assert.That(static () => new SystemMediaPlatform(null!, static () => null)).Throws<ArgumentNullException>();
        await Assert.That(static () => new SystemMediaPlatform(VideoDecoders.Create, null!)).Throws<ArgumentNullException>();
    }
}
