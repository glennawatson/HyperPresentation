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

    /// <summary>Takes a button going down on the canvas. A press the content uses holds the pointer until the button comes up.</summary>
    /// <param name="pointer">The pointer, in the window's device pixels; subtract the bounds' corner for the canvas's own.</param>
    /// <param name="bounds">The canvas's viewport, excluding its scroll bars.</param>
    /// <returns><see langword="true"/> when the content used it; otherwise the tree handles it as usual.</returns>
    bool PointerDown(in PointerInput pointer, in LayoutRect bounds) => false;

    /// <summary>Takes a button coming up over the canvas, or anywhere when the canvas holds the pointer.</summary>
    /// <param name="pointer">The pointer, in the window's device pixels.</param>
    /// <param name="bounds">The canvas's viewport, excluding its scroll bars.</param>
    /// <returns><see langword="true"/> when the content used it; otherwise the tree handles it as usual.</returns>
    bool PointerUp(in PointerInput pointer, in LayoutRect bounds) => false;

    /// <summary>Takes the pointer moving over the canvas, or anywhere when the canvas holds it.</summary>
    /// <param name="pointer">The pointer, in the window's device pixels.</param>
    /// <param name="bounds">The canvas's viewport, excluding its scroll bars.</param>
    /// <returns><see langword="true"/> when the content used it.</returns>
    bool PointerMoved(in PointerInput pointer, in LayoutRect bounds) => false;

    /// <summary>Hears that a press it used ended without the button coming up, so it lets go without acting on the press.</summary>
    /// <param name="pointer">The pointer, in the window's device pixels.</param>
    /// <param name="bounds">The canvas's viewport, excluding its scroll bars.</param>
    void PointerCancelled(in PointerInput pointer, in LayoutRect bounds)
    {
        // Content that holds nothing has nothing to let go of.
    }

    /// <summary>Takes the wheel or a touchpad scrolling over the canvas.</summary>
    /// <param name="scroll">How far it scrolled.</param>
    /// <param name="bounds">The canvas's viewport, excluding its scroll bars.</param>
    /// <returns><see langword="true"/> when the content used it; otherwise the tree scrolls as usual.</returns>
    bool Scrolled(in ScrollInput scroll, in LayoutRect bounds) => false;

    /// <summary>Takes a key going down while the canvas has the keyboard.</summary>
    /// <param name="key">The key.</param>
    /// <param name="bounds">The canvas's viewport, excluding its scroll bars.</param>
    /// <returns><see langword="true"/> when the content used it; otherwise the tree handles it as usual.</returns>
    bool KeyDown(in KeyInput key, in LayoutRect bounds) => false;

    /// <summary>Takes a key coming up while the canvas has the keyboard.</summary>
    /// <param name="key">The key.</param>
    /// <param name="bounds">The canvas's viewport, excluding its scroll bars.</param>
    /// <returns><see langword="true"/> when the content used it; otherwise the tree handles it as usual.</returns>
    bool KeyUp(in KeyInput key, in LayoutRect bounds) => false;

    /// <summary>Takes a character typed while the canvas has the keyboard.</summary>
    /// <param name="typed">The character.</param>
    /// <param name="bounds">The canvas's viewport, excluding its scroll bars.</param>
    /// <returns><see langword="true"/> when the content used it; otherwise the tree handles it as usual.</returns>
    bool TextInput(in TypedCharacter typed, in LayoutRect bounds) => false;
}
