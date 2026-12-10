// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks video playback in image views of a window.</summary>
public sealed partial class UiWindowTests
{
    /// <summary>The size of the window presenting the video.</summary>
    private const int VideoWindowSide = 32;

    /// <summary>The title of the video windows.</summary>
    private const string MediaTitle = "Media";

    /// <summary>The time between pictures in the test video.</summary>
    private static readonly TimeSpan VideoFrame = TimeSpan.FromMilliseconds(40);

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
}
