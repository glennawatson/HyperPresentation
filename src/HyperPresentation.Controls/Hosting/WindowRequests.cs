// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;

namespace HyperPresentation.Controls.Hosting;

/// <summary>Finishes what a window is asked, and finds a canvas's pointer.</summary>
internal static class WindowRequests
{
    /// <summary>Releases this window's video without disturbing newer playback started in another window.</summary>
    /// <param name="view">The video view.</param>
    /// <param name="video">The playback this window owns.</param>
    internal static void ReleaseVideo(ImageView view, VideoPresentation video)
    {
        if (ReferenceEquals(view.Video, video))
        {
            view.ReleaseVideo();
        }
        else
        {
            video.Dispose();
        }
    }

    /// <summary>Keeps the app's cursor over its content or during its drag, and uses the arrow over the bars.</summary>
    /// <param name="host">The element host.</param>
    /// <param name="canvas">The canvas under the pointer or held.</param>
    /// <returns>The pointer shape.</returns>
    internal static PointerCursor CanvasCursor(ElementHost host, Canvas canvas)
    {
        if (!canvas.HasScrollExtent)
        {
            return canvas.Cursor;
        }

        var content = host.Pressed == canvas
            ? canvas.BarPress is null
            : ElementCanvasScrolling.VisibleBox(canvas).Contains(host.PointerAt.X, host.PointerAt.Y);
        return content ? canvas.Cursor : PointerCursor.Arrow;
    }
}
