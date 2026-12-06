// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// What an app draws in a <see cref="Canvas"/>, such as a document's pages: drawn straight into the frame, and offered the
/// canvas's input before the tree, so the app keeps its own rendering, scrolling and zoom inside a layout.
/// </summary>
public interface ICanvasContent
{
    /// <summary>Draws the content. The frame is clipped to the canvas; nothing should be allocated, as this runs every frame.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="frame">Where and when the canvas is drawn.</param>
    /// <returns><see langword="true"/> to be drawn again on the next frame, as an animation is; <see langword="false"/> to rest until asked.</returns>
    bool Paint(IFramePass pass, in CanvasFrame frame);

    /// <summary>
    /// Takes an input event aimed at the canvas: the pointer over it or held from a press on it, the wheel over it, or a key or typed
    /// text while it has the keyboard. Positions are in the window's device pixels; subtract the bounds' corner for the canvas's own.
    /// </summary>
    /// <param name="windowEvent">The event.</param>
    /// <param name="bounds">The canvas's viewport, excluding its scroll bars.</param>
    /// <returns><see langword="true"/> when the content used it; otherwise the tree handles it as usual.</returns>
    bool Handle(in WindowEvent windowEvent, in LayoutRect bounds);
}
