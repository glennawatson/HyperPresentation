// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that a window of controls draws, takes input, follows its tree and publishes it to screen readers.</summary>
public sealed class UiWindowTests
{
    /// <summary>The window's width.</summary>
    private const int Width = 400;

    /// <summary>The window's height.</summary>
    private const int Height = 300;

    /// <summary>The bytes of one pixel.</summary>
    private const int PixelBytes = 4;

    /// <summary>The side of the source's pictures.</summary>
    private const int FrameSide = 4;

    /// <summary>The size of the window presenting the video.</summary>
    private const int VideoWindowSide = 32;

    /// <summary>The title of the video windows.</summary>
    private const string MediaTitle = "Media";

    /// <summary>The opaque black of one pixel, in blue, green, red and alpha order.</summary>
    private static readonly byte[] OpaqueBlack = [0, 0, 0, byte.MaxValue];

    /// <summary>The time between pictures in the test video.</summary>
    private static readonly TimeSpan VideoFrame = TimeSpan.FromMilliseconds(40);

    /// <summary>Verifies that attaching shows the window with its title, asks for a frame and publishes the tree.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Attach_ShowsAndPublishes()
    {
        using var window = new FakeWindow(Width, Height);
        using var ui = UiWindow.Attach(window, Form(), new("Settings", 0, 0));

        await Assert.That(window.Title).IsEqualTo("Settings");
        await Assert.That(window.Shown).IsTrue();
        await Assert.That(window.FramesAsked).IsGreaterThanOrEqualTo(1);
        await Assert.That(window.Tree).IsNotNull();
    }

    /// <summary>Verifies that an exposed window draws its background and controls.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Exposed_DrawsTheTree()
    {
        using var window = new FakeWindow(Width, Height);
        using var ui = UiWindow.Attach(window, Form(), new("Form", 0, 0));

        window.Raise(new(WindowEventKind.Exposed, 0, 0, 0, 0));
        var pixels = window.Cpu.FramePixels;
        var background = SoftPalettes.Light.Window.Background;

        await Assert.That(Pixel(pixels, Width - 1, Height - 1)).IsEqualTo(background);
        await Assert.That(ui.Host.Content.Bounds.Width).IsEqualTo(Width);
    }

    /// <summary>Verifies that a window rebuilt on a new connection is drawn with its new backend at once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Reconnected_DrawsWithTheNewBackend()
    {
        using var window = new FakeWindow(Width, Height);
        using var ui = UiWindow.Attach(window, Form(), new("Form", 0, 0));
        window.Raise(new(WindowEventKind.Exposed, 0, 0, 0, 0));

        window.SwapBackend();
        window.Raise(new(WindowEventKind.Reconnected, Width, Height, 0, 0));

        await Assert.That(Pixel(window.Cpu.FramePixels, Width - 1, Height - 1)).IsEqualTo(SoftPalettes.Light.Window.Background);
    }

    /// <summary>Verifies that a change to the tree asks the window for a frame, and that clicks reach controls.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Input_ReachesTheTreeAndAsksForFrames()
    {
        using var window = new FakeWindow(Width, Height);
        var check = new CheckBox { Text = "Dark" };
        var column = new Column();
        column.Add(check);
        using var ui = UiWindow.Attach(window, column, new("Form", 0, 0));
        window.Raise(new(WindowEventKind.Exposed, 0, 0, 0, 0));
        var before = window.FramesAsked;
        var x = (int)(check.Bounds.X + 1 + 1);
        var y = (int)(check.Bounds.Y + (check.Bounds.Height / (1 + 1)));

        window.Raise(new(WindowEventKind.PointerDown, x, y, (uint)PointerButtons.Left, 0));
        window.Raise(new(WindowEventKind.PointerUp, x, y, (uint)PointerButtons.Left, 0));

        await Assert.That(check.IsChecked).IsTrue();
        await Assert.That(window.FramesAsked).IsGreaterThan(before);
    }

    /// <summary>Verifies that the text cursor shows over a field and the window stops when asked to close.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Cursor_FollowsFieldsAndCloseStops()
    {
        using var window = new FakeWindow(Width, Height);
        var field = new TextField();
        var column = new Column();
        column.Add(field);
        using var ui = UiWindow.Attach(window, column, new("Form", 0, 0));
        window.Raise(new(WindowEventKind.Exposed, 0, 0, 0, 0));

        window.Raise(new(WindowEventKind.PointerMoved, (int)field.Bounds.X + 1 + 1, (int)field.Bounds.Y + 1 + 1, 0, 0));
        var cursor = window.Cursor;
        window.Close();

        await Assert.That(cursor).IsEqualTo(PointerCursor.Text);
        await Assert.That(ui.IsOpen).IsFalse();
    }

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

    /// <summary>Plays a real Matroska video and draws the last picture through an image view.</summary>
    /// <param name="cancellationToken">Cancels media playback and test file writes.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PlayVideoAsync_DecodesAndPresentsTheLastPicture(CancellationToken cancellationToken)
    {
        using var file = await MediaFiles.WriteVideoAsync([0, byte.MaxValue], VideoFrame, cancellationToken);
        using var window = new FakeWindow(VideoWindowSide, VideoWindowSide);
        using var view = new ImageView { Description = "Video" };
        using var ui = UiWindow.Attach(window, view, new(MediaTitle, 0, 0));

        await ui.PlayVideoAsync(view, file.Path, cancellationToken);
        ui.Draw();
        var frames = window.FramesAsked;
        ui.Draw();

        var center = (VideoWindowSide / (1 + 1) * window.Cpu.Stride) + (VideoWindowSide / (1 + 1) * sizeof(uint));
        await Assert.That(view.VideoSize.Width).IsEqualTo(MediaFiles.VideoSide);
        await Assert.That(window.Cpu.FramePixels.Slice(center, sizeof(uint)).IndexOfAnyExcept(byte.MaxValue)).IsEqualTo(-1);
        await Assert.That(window.FramesAsked).IsEqualTo(frames);
    }

    /// <summary>Verifies that playback needs an open window and a view in its tree.</summary>
    /// <param name="cancellationToken">Cancels playback.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PlayVideoAsync_ClosedWindowOrForeignView_Throws(CancellationToken cancellationToken)
    {
        using var window = new FakeWindow(VideoWindowSide, VideoWindowSide);
        using var view = new ImageView();
        using var other = new ImageView();
        using var ui = UiWindow.Attach(window, view, new(MediaTitle, 0, 0));

        await Assert.That(() => ui.PlayVideoAsync(other, "video.mkv", cancellationToken)).Throws<InvalidOperationException>();
        ui.Close();
        await Assert.That(() => ui.PlayVideoAsync(view, "video.mkv", cancellationToken)).Throws<InvalidOperationException>();
    }

    /// <summary>Verifies that giving the view a still picture stops its video, and the window then lets that playback go.</summary>
    /// <param name="cancellationToken">Cancels media playback and test file writes.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Image_ReplacesVideo_AndTheWindowReleasesIt(CancellationToken cancellationToken)
    {
        using var file = await MediaFiles.WriteVideoAsync([byte.MaxValue], VideoFrame, cancellationToken);
        using var window = new FakeWindow(VideoWindowSide, VideoWindowSide);
        using var view = new ImageView();
        using var ui = UiWindow.Attach(window, view, new(MediaTitle, 0, 0));
        await ui.PlayVideoAsync(view, file.Path, cancellationToken);

        view.Image = new(1, 1, new byte[sizeof(uint)]);
        ui.Draw();

        await Assert.That(view.Video).IsNull();
        await Assert.That(view.VideoSize.IsEmpty).IsTrue();
    }

    /// <summary>Verifies that closing the window releases a video the view no longer shows.</summary>
    /// <param name="cancellationToken">Cancels media playback and test file writes.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Close_ReleasesAReplacedVideo(CancellationToken cancellationToken)
    {
        using var file = await MediaFiles.WriteVideoAsync([byte.MaxValue], VideoFrame, cancellationToken);
        using var window = new FakeWindow(VideoWindowSide, VideoWindowSide);
        using var view = new ImageView();
        using var ui = UiWindow.Attach(window, view, new(MediaTitle, 0, 0));
        await ui.PlayVideoAsync(view, file.Path, cancellationToken);

        view.Image = new(1, 1, new byte[sizeof(uint)]);
        ui.Close();

        await Assert.That(view.Video).IsNull();
    }

    /// <summary>Verifies that a view removed from the tree has its video released on the next frame.</summary>
    /// <param name="cancellationToken">Cancels media playback and test file writes.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Draw_ReleasesVideoOfARemovedView(CancellationToken cancellationToken)
    {
        using var file = await MediaFiles.WriteVideoAsync([byte.MaxValue], VideoFrame, cancellationToken);
        using var window = new FakeWindow(VideoWindowSide, VideoWindowSide);
        using var view = new ImageView();
        using var column = new Column();
        column.Add(view);
        using var ui = UiWindow.Attach(window, column, new(MediaTitle, 0, 0));
        await ui.PlayVideoAsync(view, file.Path, cancellationToken);

        _ = column.Remove(view);
        ui.Draw();

        await Assert.That(view.Video).IsNull();
    }

    /// <summary>Builds a small form.</summary>
    /// <returns>The form.</returns>
    private static Column Form()
    {
        var column = new Column { Padding = 1 + 1 + 1 + 1 + 1 + 1 + 1 + 1 };
        column.Add(new Label { Text = "Reading" });
        column.Add(new Button { Text = "Save", IsDefault = true });
        return column;
    }

    /// <summary>Reads a pixel of a frame.</summary>
    /// <param name="pixels">The frame's BGRA pixels.</param>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns>The pixel as 0xAARRGGBB.</returns>
    private static uint Pixel(ReadOnlySpan<byte> pixels, int x, int y) =>
        BitConverter.ToUInt32(pixels.Slice(((y * Width) + x) * PixelBytes, PixelBytes));

    /// <summary>Reads the pixel at the middle of the window's last frame.</summary>
    /// <param name="window">The window.</param>
    /// <returns>The pixel's four bytes.</returns>
    private static byte[] CentrePixel(FakeWindow window)
    {
        var centre = (VideoWindowSide / (1 + 1) * window.Cpu.Stride) + (VideoWindowSide / (1 + 1) * sizeof(uint));
        return [.. window.Cpu.FramePixels.Slice(centre, sizeof(uint))];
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
