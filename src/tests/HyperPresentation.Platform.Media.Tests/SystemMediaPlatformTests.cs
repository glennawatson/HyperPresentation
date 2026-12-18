// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperCodecs;

namespace HyperPresentation.Platform.Media.Tests;

/// <summary>
/// Checks <see cref="SystemMediaPlatform"/> against what this machine has. Hardware and sound are asked for and the answer is checked for what it
/// must hold on any machine: a decoder or a reason, an output or none. Which of the two a machine gives is not asserted.
/// </summary>
public sealed class SystemMediaPlatformTests
{
    /// <summary>The side of the test picture.</summary>
    private const int Side = 64;

    /// <summary>The samples each second of the stream the sound test opens.</summary>
    private const int SampleRate = 48_000;

    /// <summary>The channels of the stream the sound test opens.</summary>
    private const int Channels = 2;

    /// <summary>Verifies that a picture the system cannot decode is still decoded by the managed decoder, and is not called hardware.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]

    public async Task CreateDecoder_SmallPicture_IsManaged()
    {
        var platform = MediaPlatformUnderTest.Create();

        using var decoder = platform.CreateDecoder(Track(MediaCodec.MotionJpeg), out var hardware);

        await Assert.That(decoder).IsNotNull();
        await Assert.That(hardware).IsFalse();
    }

    /// <summary>Verifies that a codec nothing decodes gives no decoder.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]

    public async Task CreateDecoder_UnknownCodec_GivesNone()
    {
        var platform = MediaPlatformUnderTest.Create();

        var decoder = platform.CreateDecoder(Track(MediaCodec.Unknown), out var hardware);

        await Assert.That(decoder).IsNull();
        await Assert.That(hardware).IsFalse();
    }

    /// <summary>Verifies that a picture no hardware decodes gives no hardware decoder and a reason.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]

    public async Task CreateHardwareDecoder_PictureNoHardwareDecodes_GivesAReason()
    {
        var platform = MediaPlatformUnderTest.Create();

        var decoder = platform.CreateHardwareDecoder(Track(MediaCodec.MotionJpeg), out var reason);

        await Assert.That(decoder).IsNull();
        await Assert.That(reason).IsNotEmpty();
    }

    /// <summary>Verifies that H.264 gives a hardware decoder or the reason it did not, whatever this machine has.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]

    public async Task CreateHardwareDecoder_H264_GivesADecoderOrAReason()
    {
        var platform = MediaPlatformUnderTest.Create();

        using var decoder = platform.CreateHardwareDecoder(Track(MediaCodec.H264), out var reason);

        await Assert.That(decoder is not null || !string.IsNullOrEmpty(reason)).IsTrue();
        await Assert.That(decoder is null || SystemMediaPlatform.IsSystemDecoder(decoder)).IsTrue();
    }

    /// <summary>Verifies that the sound output is a system output or none, and a system output starts or says it cannot.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]

    public async Task CreateAudioOutput_GivesAnOutputOrNone()
    {
        using var output = MediaPlatformUnderTest.Create().CreateAudioOutput();

        if (output is null)
        {
            Skip.Test("This machine gives no sound output to this package.");
        }

        if (output!.IsAvailable)
        {
            // Opening a stream and closing it again plays nothing.
            _ = output.Start(SampleRate, Channels);
            output.Close();
        }

        await Assert.That(output.Latency).IsGreaterThanOrEqualTo(TimeSpan.Zero);
    }

    /// <summary>Verifies that the public constructor makes a platform for the running system.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Constructor_ForTheRunningSystem_DecodesASmallPicture()
    {
        var platform = new SystemMediaPlatform();

        using var decoder = platform.CreateDecoder(Track(MediaCodec.MotionJpeg), out var hardware);

        await Assert.That(decoder).IsNotNull();
        await Assert.That(hardware).IsFalse();
    }

    /// <summary>Verifies that only a decoder that does not come from HyperCodecs is kept as hardware, and the managed one is disposed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OnlyHardware_KeepsASystemDecoderAndRefusesTheManagedOneAndNone()
    {
        using var system = new StandInSystemDecoder();
        var managed = VideoDecoders.Create(Track(MediaCodec.MotionJpeg))!;

        var kept = SystemMediaPlatform.OnlyHardware(system, out var keptReason);
        var refused = SystemMediaPlatform.OnlyHardware(managed, out var refusedReason);
        var none = SystemMediaPlatform.OnlyHardware(null, out var noneReason);

        await Assert.That(kept).IsSameReferenceAs(system);
        await Assert.That(keptReason).IsNull();
        await Assert.That(refused).IsNull();
        await Assert.That(refusedReason).IsNotEmpty();
        await Assert.That(none).IsNull();
        await Assert.That(noneReason).IsNotEmpty();
    }

    /// <summary>Verifies that a decoder is a system one when it does not come from the HyperCodecs assembly, and that none is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IsSystemDecoder_ManagedDecoder_IsNot()
    {
        using var decoder = VideoDecoders.Create(Track(MediaCodec.MotionJpeg))!;

        await Assert.That(SystemMediaPlatform.IsSystemDecoder(decoder)).IsFalse();
        await Assert.That(static () => SystemMediaPlatform.IsSystemDecoder(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Makes a picture track.</summary>
    /// <param name="codec">The codec.</param>
    /// <returns>The track.</returns>
    private static MediaTrack Track(MediaCodec codec) => new(0, MediaTrackKind.Video, codec, 0, 0, 0, Side, Side, default);

    /// <summary>A decoder made outside the HyperCodecs assembly, as a system decoder is. It decodes nothing.</summary>
    private sealed class StandInSystemDecoder : VideoDecoder
    {
        /// <summary>Initializes a new instance of the <see cref="StandInSystemDecoder"/> class.</summary>
        internal StandInSystemDecoder()
            : base(Side, Side)
        {
        }

        /// <inheritdoc/>
        public override void Decode(MediaPacket packet, List<VideoFrame> output)
        {
        }

        /// <inheritdoc/>
        public override void Flush(List<VideoFrame> output)
        {
        }

        /// <inheritdoc/>
        public override void Reset()
        {
        }

        /// <inheritdoc/>
        protected override void Dispose(bool disposing)
        {
        }
    }
}
