// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperCodecs;
using HyperCodecs.Video;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the picture handoff, surface reuse and lifetime of <see cref="VideoPresentation"/>.</summary>
public sealed class VideoPresentationTests
{
    /// <summary>A smaller picture size than the test video's.</summary>
    private const int SmallSide = 8;

    /// <summary>The size of the CPU frames used as surface factories.</summary>
    private const int FrameSide = 32;

    /// <summary>A long gap between frames, so playback is still waiting when the test stops it.</summary>
    private static readonly TimeSpan LongFrame = TimeSpan.FromMinutes(1);

    /// <summary>Verifies that disposing twice, and disposing before playback, are harmless.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_Twice_IsHarmless()
    {
        var presentation = new VideoPresentation(static () => { });
        presentation.Dispose();
        presentation.Dispose();

        await Assert.That(presentation.Size.IsEmpty).IsTrue();
    }

    /// <summary>Verifies that a picture handed over after disposal is refused without requesting a frame.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Exchange_AfterDispose_IsRefused()
    {
        var requests = 0;
        var presentation = new VideoPresentation(() => requests++);
        presentation.Dispose();

        var handed = MediaFiles.Show(presentation, MediaFiles.VideoSide, MediaFiles.VideoSide);

        await Assert.That(presentation.Size.IsEmpty).IsTrue();
        await Assert.That(requests).IsEqualTo(0);
        await Assert.That(handed).IsFalse();
    }

    /// <summary>Verifies that there is no surface before the first picture.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetSurface_BeforeFirstPicture_IsNull()
    {
        using var frame = new CpuFrame(FrameSide, FrameSide);
        using var presentation = new VideoPresentation(static () => { });

        await Assert.That(presentation.GetSurface(frame.Backend.Surfaces)).IsNull();
    }

    /// <summary>Verifies that the surface is kept while nothing changes and replaced for a new backend or picture size.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetSurface_ReplacesSurfaceOnlyWhenBackendOrSizeChanges()
    {
        using var first = new CpuFrame(FrameSide, FrameSide);
        using var second = new CpuFrame(FrameSide, FrameSide);
        var presentation = new VideoPresentation(static () => { });
        _ = MediaFiles.Show(presentation, MediaFiles.VideoSide, MediaFiles.VideoSide);

        var made = presentation.GetSurface(first.Backend.Surfaces);
        var kept = presentation.GetSurface(first.Backend.Surfaces);
        var moved = presentation.GetSurface(second.Backend.Surfaces);
        _ = MediaFiles.Show(presentation, SmallSide, SmallSide);
        var resized = presentation.GetSurface(second.Backend.Surfaces);
        presentation.Dispose();

        await Assert.That(kept).IsSameReferenceAs(made);
        await Assert.That(moved).IsNotSameReferenceAs(made);
        await Assert.That(resized!.Width).IsEqualTo(SmallSide);
        await Assert.That(presentation.Size.Width).IsEqualTo(SmallSide);
    }

    /// <summary>Verifies that JPEG-style codecs use full-range BT.601 and other codecs use the matrix for the picture height.</summary>
    /// <param name="codec">The codec of the video track.</param>
    /// <param name="fullRange">Whether full-range BT.601 is expected.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(MediaCodec.MotionJpeg, true)]
    [Arguments(MediaCodec.MotionJpeg2000, true)]
    [Arguments(MediaCodec.ScreenVideo, true)]
    [Arguments(MediaCodec.ScreenVideo2, true)]
    [Arguments(MediaCodec.H264, false)]
    public async Task MatrixFor_SelectsTheCodecRange(MediaCodec codec, bool fullRange)
    {
        var expected = fullRange ? ColorMatrix.Bt601Full : ColorMatrix.For(MediaFiles.VideoSide);

        await Assert.That(VideoPresentation.MatrixFor(codec, MediaFiles.VideoSide)).IsEqualTo(expected);
    }

    /// <summary>Verifies that the opacity plane premultiplies each colour and sets the alpha byte.</summary>
    /// <param name="cancellationToken">Cancels conversion.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ApplyAlpha_PremultipliesColours(CancellationToken cancellationToken)
    {
        byte[] pixels = [0xFF, 0x80, 0x40, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF];
        byte[] alpha = [0x80, 0x00];

        VideoPresentation.ApplyAlpha(pixels, alpha, cancellationToken);

        byte[] expected = [0x80, 0x40, 0x20, 0x80, 0x00, 0x00, 0x00, 0x00];
        await Assert.That(pixels).IsEquivalentTo(expected);
    }

    /// <summary>Verifies that disposing during playback cancels the worker and releases its cancellation source.</summary>
    /// <param name="cancellationToken">Cancels file writes and playback.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_DuringPlayback_CancelsTheWorker(CancellationToken cancellationToken)
    {
        using var file = await MediaFiles.WriteVideoAsync([0, byte.MaxValue], LongFrame, cancellationToken);
        var presentation = new VideoPresentation(static () => { });
        var playback = presentation.StartAsync(file.Path, cancellationToken);

        presentation.Dispose();

        await Assert.That(async () => await playback).Throws<OperationCanceledException>();
    }

    /// <summary>Verifies that a frame source that fails while it copies a picture gives its error to the caller and shows nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Publish_SourceThatFails_ThrowsAndShowsNothing()
    {
        using var presentation = new VideoPresentation(static () => { });

        await Assert.That(() => presentation.Publish(new FailingFrames())).Throws<InvalidOperationException>();
        await Assert.That(presentation.Size.Width).IsEqualTo(0);
    }

    /// <summary>A frame source with a picture size whose copy always fails.</summary>
    private sealed class FailingFrames : IFrameSource
    {
        /// <inheritdoc/>
        public int FrameWidth => 1;

        /// <inheritdoc/>
        public int FrameHeight => 1;

        /// <inheritdoc/>
        public bool TryCopyFrame(Span<byte> destination) => throw new InvalidOperationException("The picture cannot be copied.");
    }
}
