// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperCodecs;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Platform.Media.Tests;

/// <summary>
/// Checks that the media platform answers for any track on the package under test with a decoder or none, never calls a managed decoder hardware, and
/// gives a reason whenever it gives no hardware decoder. Which one a machine gives is not asserted.
/// </summary>
public sealed class SystemMediaPlatformFuzzTests
{
    /// <summary>The largest side of a generated picture.</summary>
    private const int MostSide = 96;

    /// <summary>Gets the codecs the machine's hardware is not asked about: those the managed decoders and nothing else make, or none make.</summary>
    private static Gen<MediaCodec> Codecs { get; } = Gen.OneOf(MediaCodec.MotionJpeg, MediaCodec.Unknown);

    /// <summary>Fuzzes decoder creation: any track on the package under test gives a decoder or none, and a decoder called hardware is a system one.</summary>
    [Test]
    [Category("Fuzz")]
    public void CreateDecoder_AnyTrack_GivesADecoderOrNoneAndNeverCallsAManagedOneHardware() =>
        Gen.Select(Codecs, Gen.Int[1, MostSide], Gen.Int[1, MostSide]).Sample(
            static (codec, width, height) =>
            {
                var platform = MediaPlatformUnderTest.Create();

                using var decoder = platform.CreateDecoder(Track(codec, width, height), out var hardware);

                if (hardware && (decoder is null || !SystemMediaPlatform.IsSystemDecoder(decoder)))
                {
                    throw new InvalidOperationException("A decoder was called hardware that is not a system one.");
                }
            },
            iter: FuzzCounts.CostlyIterations);

    /// <summary>Fuzzes hardware decoder creation: any track gives a decoder that is a system one or a reason, and never both.</summary>
    [Test]
    [Category("Fuzz")]
    public void CreateHardwareDecoder_AnyTrack_GivesASystemDecoderOrAReasonButNeverBoth() =>
        Gen.Select(Codecs, Gen.Int[1, MostSide], Gen.Int[1, MostSide]).Sample(
            static (codec, width, height) =>
            {
                var platform = MediaPlatformUnderTest.Create();

                using var decoder = platform.CreateHardwareDecoder(Track(codec, width, height), out var reason);

                var hasReason = !string.IsNullOrEmpty(reason);
                if ((decoder is null) != hasReason || (decoder is not null && !SystemMediaPlatform.IsSystemDecoder(decoder)))
                {
                    throw new InvalidOperationException("The answer is both a decoder and a reason, or neither, or the decoder is not a system one.");
                }
            },
            iter: FuzzCounts.CostlyIterations);

    /// <summary>Fuzzes the kept decoder: of a managed decoder, a system one and none, only the system one is kept, and the others give a reason.</summary>
    [Test]
    [Category("Fuzz")]
    public void OnlyHardware_AnyDecoder_KeepsOnlyASystemOne() =>
        Gen.Select(Gen.Int[0, 2], Gen.Int[1, MostSide], Gen.Int[1, MostSide]).Sample(
            static (kind, width, height) =>
            {
                using var system = new StandInSystemDecoder(width, height);
                var chosen = kind switch
                {
                    0 => system,
                    1 => VideoDecoders.Create(Track(MediaCodec.MotionJpeg, width, height)),
                    _ => null,
                };

                var kept = SystemMediaPlatform.OnlyHardware(chosen, out var reason);

                if ((kept is not null) != (kind == 0) || (kept is null) != !string.IsNullOrEmpty(reason) || (kept is not null && !ReferenceEquals(kept, system)))
                {
                    throw new InvalidOperationException("A decoder that is not a system one was kept, or the reason does not match.");
                }
            },
            iter: FuzzCounts.CostlyIterations);

    /// <summary>Fuzzes the test for a system decoder: a managed decoder of any size is not one, a decoder made outside HyperCodecs is, and none is refused.</summary>
    [Test]
    [Category("Fuzz")]
    public void IsSystemDecoder_AnyDecoder_IsTrueExactlyWhenItIsNotManaged() =>
        Gen.Select(Gen.Int[1, MostSide], Gen.Int[1, MostSide]).Sample(
            static (width, height) =>
            {
                using var managed = VideoDecoders.Create(Track(MediaCodec.MotionJpeg, width, height))!;
                using var system = new StandInSystemDecoder(width, height);
                var refused = false;
                try
                {
                    _ = SystemMediaPlatform.IsSystemDecoder(null!);
                }
                catch (ArgumentNullException)
                {
                    refused = true;
                }

                if (SystemMediaPlatform.IsSystemDecoder(managed) || !SystemMediaPlatform.IsSystemDecoder(system) || !refused)
                {
                    throw new InvalidOperationException("The test for a system decoder is wrong.");
                }
            },
            iter: FuzzCounts.CostlyIterations);

    /// <summary>Makes a picture track.</summary>
    /// <param name="codec">The codec.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <returns>The track.</returns>
    private static MediaTrack Track(MediaCodec codec, int width, int height) => new(0, MediaTrackKind.Video, codec, 0, 0, 0, width, height, default);

    /// <summary>A decoder made outside the HyperCodecs assembly, as a system decoder is. It decodes nothing.</summary>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    private sealed class StandInSystemDecoder(int width, int height) : VideoDecoder(width, height)
    {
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
