// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperCodecs;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Plays generated videos, damaged ones too, and shows generated pictures.</summary>
public sealed class VideoFuzzTests
{
    /// <summary>The most frames of a video.</summary>
    private const int MostFrames = 4;

    /// <summary>The longest frame, in milliseconds, so a video plays quickly.</summary>
    private const int LongestFrame = 3;

    /// <summary>The bytes a damaged file is changed within.</summary>
    private const int Reach = 4096;

    /// <summary>The largest side of a picture from a source.</summary>
    private const int MostSide = 8;

    /// <summary>The most steps of a presentation.</summary>
    private const int MostSteps = 12;

    /// <summary>The kinds of step.</summary>
    private const int Kinds = 6;

    /// <summary>The most tracks of a video.</summary>
    private const int MostTracks = 3;

    /// <summary>Gets one step: what happens and two numbers it uses.</summary>
    private static Gen<Step> Steps { get; } = Gen.Select(Gen.Int[0, Kinds - 1], Gen.Int[-1, MostSide], Gen.Int[-1, MostSide], static (kind, width, height) => new Step(kind, width, height));

    /// <summary>Verifies any video file, whole or damaged, plays to its end, is refused, or stops when the presentation goes.</summary>
    /// <param name="cancellationToken">The token.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyVideoFile_PlaysOrIsRefused(CancellationToken cancellationToken)
    {
        var checkedCases = 0;
        var damage = Gen.Frequency((FuzzCounts.Common, Gen.Const(-1)), (FuzzCounts.Common, Gen.Int[0, Reach]));
        await Gen.Select(Gen.Byte.Array[1, MostFrames], Gen.Int[1, LongestFrame], damage, Gen.Bool, Gen.Bool)
            .SampleAsync(
                async (shades, milliseconds, at, cut, disposed) =>
                {
                    _ = Interlocked.Increment(ref checkedCases);
                    var written = await MediaFiles.WriteVideoAsync(shades, TimeSpan.FromMilliseconds(milliseconds), cancellationToken);
                    using var file = written;
                    await Damage(written.Path, at, cut, cancellationToken);
                    using var presentation = new VideoPresentation(static () => { });
                    var played = await Play(presentation, written.Path, disposed, cancellationToken);
                    return at >= 0 || disposed || (played && presentation.Size == new SurfaceSize(MediaFiles.VideoSide, MediaFiles.VideoSide));
                },
                iter: FuzzCounts.CostlyIterations,
                threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies any run of pictures, surfaces and disposal keeps the presentation usable.</summary>
    /// <param name="cancellationToken">The token.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRunOfPictures_IsShownOrIgnored(CancellationToken cancellationToken)
    {
        var checkedCases = 0;
        var jpeg = MediaFiles.Jpeg(byte.MaxValue, cancellationToken).ToArray();
        await Steps.Array[1, MostSteps].SampleAsync(
            async steps =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var presentation = new VideoPresentation(static () => { });
                return await Show(presentation, steps, jpeg, cancellationToken);
            },
            iter: FuzzCounts.Iterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies the decoder chosen is for the first video track that has one, over any tracks.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyTracks_GiveTheFirstDecodableVideo()
    {
        var checkedCases = 0;
        var track = Gen.Select(Gen.Bool, Gen.Int[0, MostTracks], static (video, index) => video ? MediaFiles.MotionJpegTrack(index) : MediaFiles.AudioTrack(index));
        Gen.Select(track.Array[0, MostTracks], Gen.Enum<MediaCodec>(), Gen.Int).Sample(
            (tracks, codec, height) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var first = Array.FindIndex(tracks, static one => one.Kind == MediaTrackKind.Video);
                var full = VideoPresentation.MatrixFor(codec, height) == VideoPresentation.MatrixFor(codec, height);
                try
                {
                    using var decoder = VideoPlayback.CreateDecoder(tracks, out var chosen);
                    return full && chosen == first;
                }
                catch (NotSupportedException)
                {
                    return full && first < 0;
                }
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Changes one byte of a file, or cuts it short.</summary>
    /// <param name="path">The file.</param>
    /// <param name="at">Where, or less than nothing to leave the file whole.</param>
    /// <param name="cut">Whether to cut rather than change.</param>
    /// <param name="cancellationToken">The token.</param>
    /// <returns>A task for the change.</returns>
    private static async Task Damage(string path, int at, bool cut, CancellationToken cancellationToken)
    {
        if (at < 0)
        {
            return;
        }

        var bytes = await File.ReadAllBytesAsync(path, cancellationToken);
        var place = at % bytes.Length;
        bytes[place] = (byte)~bytes[place];
        await File.WriteAllBytesAsync(path, cut ? bytes[..place] : bytes, cancellationToken);
    }

    /// <summary>Plays a file, or starts it and disposes the presentation under it.</summary>
    /// <param name="presentation">The presentation.</param>
    /// <param name="path">The file.</param>
    /// <param name="disposed">Whether to dispose while it plays.</param>
    /// <param name="cancellationToken">The token.</param>
    /// <returns><see langword="true"/> when the file played to its end.</returns>
    private static async Task<bool> Play(VideoPresentation presentation, string path, bool disposed, CancellationToken cancellationToken)
    {
        try
        {
            var playing = presentation.StartAsync(path, cancellationToken);
            if (disposed)
            {
                presentation.Dispose();
            }

            await playing;
            return true;
        }
        catch (Exception error) when (error is OperationCanceledException or NotSupportedException or InvalidDataException or EndOfStreamException or ArgumentException)
        {
            return false;
        }
    }

    /// <summary>Takes steps against a presentation.</summary>
    /// <param name="presentation">The presentation.</param>
    /// <param name="steps">The steps.</param>
    /// <param name="jpeg">A coded picture.</param>
    /// <param name="cancellationToken">The token.</param>
    /// <returns><see langword="true"/> when every step was answered as documented.</returns>
    private static async Task<bool> Show(VideoPresentation presentation, Step[] steps, byte[] jpeg, CancellationToken cancellationToken)
    {
        using var cpu = new CpuRenderBackend(static (_, _, _) => { });
        var fake = new FakeSurfaceFactory(static (_, _) => new FakeSurface(1));
        using var decoder = VideoPlayback.CreateDecoder([MediaFiles.MotionJpegTrack(0)], out var track);
        var session = new VideoSession(decoder, track, presentation, new(MediaCodec.MotionJpeg));
        var packet = new MediaPacket();
        var answered = true;
        var gone = false;
        foreach (var step in steps)
        {
            switch (step.Kind)
            {
                case 0:
                {
                    answered &= Publishes(presentation, step, gone);
                    break;
                }

                case 1:
                {
                    var surface = presentation.GetSurface(step.Width > 0 ? cpu.Surfaces : fake);
                    answered &= surface is null || surface.Width > 0;
                    break;
                }

                case 1 + 1:
                {
                    Fill(packet, track, step, jpeg);
                    await VideoPlayback.DecodeAsync(session, packet, cancellationToken);
                    break;
                }

                case 1 + 1 + 1:
                {
                    await VideoPlayback.FlushAsync(session, cancellationToken);
                    break;
                }

                case 1 + 1 + 1 + 1:
                {
                    answered &= TakesAlpha(step, cancellationToken);
                    break;
                }

                default:
                {
                    gone = true;
                    presentation.Dispose();
                    break;
                }
            }
        }

        return answered;
    }

    /// <summary>Shows a picture from a source.</summary>
    /// <param name="presentation">The presentation.</param>
    /// <param name="step">The step, whose sides are the picture's.</param>
    /// <param name="gone">Whether the presentation is disposed.</param>
    /// <returns><see langword="true"/> when it was shown exactly when it could be.</returns>
    private static bool Publishes(VideoPresentation presentation, Step step, bool gone)
    {
        var source = new FuzzSource(step.Width, step.Height, step.Width != step.Height);
        return presentation.Publish(source) == (!gone && step.Width > 0 && step.Height > 0 && source.Copies);
    }

    /// <summary>Puts a coded picture in a packet, for the video track or another, with a time or none.</summary>
    /// <param name="packet">The packet.</param>
    /// <param name="track">The video track.</param>
    /// <param name="step">The step, whose sides choose.</param>
    /// <param name="jpeg">The coded picture.</param>
    private static void Fill(MediaPacket packet, int track, Step step, byte[] jpeg) =>
        MediaFiles.Fill(packet, step.Width > 0 ? track : track + 1, step.Height > 0 ? double.NaN : 0, jpeg);

    /// <summary>Applies an opacity to white pixels.</summary>
    /// <param name="step">The step, whose sides are the number of pixels and the opacity.</param>
    /// <param name="cancellationToken">The token.</param>
    /// <returns><see langword="true"/> when the pixels took the opacity.</returns>
    private static bool TakesAlpha(Step step, CancellationToken cancellationToken)
    {
        var pixels = new byte[Math.Max(step.Width, 0) * sizeof(uint)];
        Array.Fill(pixels, byte.MaxValue);
        var alpha = new byte[Math.Max(step.Width, 0)];
        alpha.AsSpan().Fill((byte)step.Height);
        VideoPresentation.ApplyAlpha(pixels, alpha, cancellationToken);
        return pixels.Length == 0 || pixels[^1] == (byte)step.Height;
    }

    /// <summary>A source of pictures of any size that may have none to copy.</summary>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <param name="copies">Whether it has a picture.</param>
    private sealed class FuzzSource(int width, int height, bool copies) : IFrameSource
    {
        /// <inheritdoc/>
        public int FrameWidth => width;

        /// <inheritdoc/>
        public int FrameHeight => height;

        /// <summary>Gets a value indicating whether it has a picture.</summary>
        internal bool Copies => copies;

        /// <inheritdoc/>
        public bool TryCopyFrame(Span<byte> destination) => copies;
    }

    /// <summary>One step.</summary>
    /// <param name="Kind">What happens.</param>
    /// <param name="Width">A width, or a choice.</param>
    /// <param name="Height">A height, or a choice.</param>
    private sealed record Step(int Kind, int Width, int Height);
}
