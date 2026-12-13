// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks pictures an app decodes itself and hands to an image view.</summary>
public sealed partial class UiWindowTests
{
    /// <summary>The side of the source's pictures.</summary>
    private const int FrameSide = 4;

    /// <summary>The opaque black of one pixel, in blue, green, red and alpha order.</summary>
    private static readonly byte[] OpaqueBlack = [0, 0, 0, byte.MaxValue];

    /// <summary>Verifies that the view shows the source's picture, copies the next one when the version changes, and keeps the last on a failed copy.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Frames_ShowTheSourceAndFollowItsVersion()
    {
        using var window = new FakeWindow(VideoWindowSide, VideoWindowSide);
        using var view = new ImageView { Description = "Video" };
        using var ui = UiWindow.Attach(window, view, new(MediaTitle, 0, 0));
        var source = new PaintedFrames(FrameSide, FrameSide) { Fill = byte.MaxValue };

        view.Frames = source;
        ui.Draw();
        var white = CentrePixel(window);
        source.Fill = 0;
        view.FrameVersion = 1;
        ui.Draw();
        var black = CentrePixel(window);
        source.Fill = byte.MaxValue;
        source.Copies = false;
        view.FrameVersion = 1 + 1;
        ui.Draw();
        var kept = CentrePixel(window);

        await Assert.That(view.VideoSize.Width).IsEqualTo(FrameSide);
        await Assert.That(white.AsSpan().IndexOfAnyExcept(byte.MaxValue)).IsEqualTo(-1);
        await Assert.That(black).IsEquivalentTo(OpaqueBlack);
        await Assert.That(kept).IsEquivalentTo(OpaqueBlack);
    }

    /// <summary>Verifies that a source with no picture shows nothing, and that taking the source away lets the picture go.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Frames_EmptyOrRemoved_ShowNothing()
    {
        using var window = new FakeWindow(VideoWindowSide, VideoWindowSide);
        using var view = new ImageView();
        using var ui = UiWindow.Attach(window, view, new(MediaTitle, 0, 0));
        var empty = new PaintedFrames(0, FrameSide);

        view.Frames = empty;
        view.FrameVersion = 1;
        var emptyVideo = view.VideoSize;
        view.Frames = new PaintedFrames(FrameSide, FrameSide);
        var shown = view.VideoSize;
        view.Frames = null;
        view.FrameVersion = 1 + 1;
        ui.Draw();

        await Assert.That(emptyVideo.IsEmpty).IsTrue();
        await Assert.That(shown.Width).IsEqualTo(FrameSide);
        await Assert.That(view.Video).IsNull();
        await Assert.That(view.VideoSize.IsEmpty).IsTrue();
        await Assert.That(static () => new VideoPresentation(static () => { }).Publish(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Reads the pixel at the middle of the window's last frame.</summary>
    /// <param name="window">The window.</param>
    /// <returns>The pixel's four bytes.</returns>
    private static byte[] CentrePixel(FakeWindow window)
    {
        var centre = (VideoWindowSide / (1 + 1) * window.Cpu.Stride) + (VideoWindowSide / (1 + 1) * sizeof(uint));
        return window.Cpu.FramePixels.Slice(centre, sizeof(uint)).ToArray();
    }

    /// <summary>A source whose every picture is one shade, opaque.</summary>
    /// <param name="width">The pictures' width.</param>
    /// <param name="height">The pictures' height.</param>
    private sealed class PaintedFrames(int width, int height) : IFrameSource
    {
        /// <summary>Gets or sets the shade of the colour channels.</summary>
        public byte Fill { get; set; }

        /// <summary>Gets or sets a value indicating whether a copy succeeds.</summary>
        public bool Copies { get; set; } = true;

        /// <inheritdoc/>
        public int FrameWidth => width;

        /// <inheritdoc/>
        public int FrameHeight => height;

        /// <inheritdoc/>
        public bool TryCopyFrame(Span<byte> destination)
        {
            if (!Copies)
            {
                return false;
            }

            destination.Fill(Fill);
            for (var alpha = sizeof(uint) - 1; alpha < destination.Length; alpha += sizeof(uint))
            {
                destination[alpha] = byte.MaxValue;
            }

            return true;
        }
    }
}
