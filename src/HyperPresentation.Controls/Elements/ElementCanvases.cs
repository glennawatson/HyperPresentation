// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Measures, draws and gives input to canvases, the boxes apps draw in themselves. The canvas hears input before the tree: the pointer
/// goes to the canvas held or under it, the wheel to the canvas under it, and keys and text to the canvas with the keyboard.
/// </summary>
public static class ElementCanvases
{
    /// <summary>The rows of text a canvas asks room for when it is given no size.</summary>
    private const int AskedRows = 8;

    /// <summary>Measures a canvas: its asked size, or a modest box that grows with its share of a panel.</summary>
    /// <param name="look">The look.</param>
    /// <returns>The size.</returns>
    public static ControlSize Measure(ControlLook look) =>
        new(look.Metrics.ButtonMinWidth * (AskedRows >> 1), look.Metrics.RowHeight * AskedRows);

    /// <summary>Draws a canvas's content clipped to it, then the focus ring around it while it has the keyboard where shown.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="host">The host.</param>
    /// <param name="canvas">The canvas.</param>
    /// <param name="state">Its state.</param>
    public static void Draw(IFramePass pass, ElementHost host, Canvas canvas, ControlState state)
    {
        var bounds = ElementCanvasScrolling.VisibleBox(canvas);
        var outer = host.Clip;
        var clip = Clipping.Within(bounds, outer);
        if (canvas.Content is { } content && clip.Width > 0 && clip.Height > 0)
        {
            pass.SetClip(clip);
            host.IsAnimating |= content.Paint(pass, new(bounds, clip, host.Look, host.Clock, host.Focused == canvas));
            Clipping.Restore(pass, in outer);
        }

        if (canvas.HasScrollExtent)
        {
            ElementCanvasScrolling.Draw(pass, host, canvas);
        }

        if (!Shades.Has(state, ControlState.Focused) || !host.FocusVisible)
        {
            return;
        }

        var look = host.Look;
        ShapePainter.Box(pass, look.Shapes, canvas.Bounds, look.Metrics.Radius, 0, look.Palette.View.FocusDecoration, look.Metrics.FocusLine);
    }

    /// <summary>Gives a key going down to the content, then to the canvas's own scrolling.</summary>
    /// <param name="host">The host.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when the canvas used it.</returns>
    public static bool KeyDown(ElementHost host, in KeyInput key) =>
        WithKeyboard(host) is { } canvas
        && (canvas.Content?.KeyDown(in key, ElementCanvasScrolling.VisibleBox(canvas)) == true
            || (canvas.HasScrollExtent && ElementCanvasScrolling.KeyDown(host, canvas, in key)));

    /// <summary>Gives a key coming up to the content.</summary>
    /// <param name="host">The host.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when the content used it.</returns>
    public static bool KeyUp(ElementHost host, in KeyInput key) =>
        WithKeyboard(host) is { } canvas && canvas.Content?.KeyUp(in key, ElementCanvasScrolling.VisibleBox(canvas)) == true;

    /// <summary>Gives a typed character to the content.</summary>
    /// <param name="host">The host.</param>
    /// <param name="typed">The character.</param>
    /// <returns><see langword="true"/> when the content used it.</returns>
    public static bool TextInput(ElementHost host, in TypedCharacter typed) =>
        WithKeyboard(host) is { } canvas && canvas.Content?.TextInput(in typed, ElementCanvasScrolling.VisibleBox(canvas)) == true;

    /// <summary>Gives a press to the canvas's bars, then to the content. One that is used holds the pointer and takes the keyboard.</summary>
    /// <param name="host">The host.</param>
    /// <param name="pointer">The pointer.</param>
    /// <returns><see langword="true"/> when the canvas used it.</returns>
    public static bool PointerDown(ElementHost host, in PointerInput pointer)
    {
        if (IsCovered(host) || ElementInput.HitTest(host, pointer.X, pointer.Y) is not Canvas canvas || !ElementInput.IsUsable(canvas))
        {
            return false;
        }

        var onBar = canvas.HasScrollExtent && ElementCanvasScrolling.PointerDown(host, canvas, in pointer);
        if (!onBar && canvas.Content?.PointerDown(in pointer, ElementCanvasScrolling.VisibleBox(canvas)) != true)
        {
            return false;
        }

        host.Pressed = canvas;
        if (canvas.IsFocusable && host.Focused != canvas)
        {
            host.Focus(canvas);
            host.FocusVisible = false;
        }

        return true;
    }

    /// <summary>Gives a move to the canvas's bars, or else to the content. The tree hears it too, as it keeps what is under the pointer and its tool tip.</summary>
    /// <param name="host">The host.</param>
    /// <param name="pointer">The pointer.</param>
    public static void PointerMoved(ElementHost host, in PointerInput pointer)
    {
        if (HeldOrUnder(host, in pointer) is not { } canvas)
        {
            return;
        }

        var usable = ElementInput.IsUsable(canvas);
        if ((canvas.HasScrollExtent && ElementCanvasScrolling.PointerMoved(host, canvas, in pointer, usable)) || !usable)
        {
            return;
        }

        _ = canvas.Content?.PointerMoved(in pointer, ElementCanvasScrolling.VisibleBox(canvas));
    }

    /// <summary>Gives a release to the canvas's bars, then to the content. One that is used lets the pointer go.</summary>
    /// <param name="host">The host.</param>
    /// <param name="pointer">The pointer.</param>
    /// <returns><see langword="true"/> when the canvas used it.</returns>
    public static bool PointerUp(ElementHost host, in PointerInput pointer)
    {
        if (HeldOrUnder(host, in pointer) is not { } canvas)
        {
            return false;
        }

        // Only the button that took hold of a bar lets it go.
        var usable = ElementInput.IsUsable(canvas);
        return canvas.HasScrollExtent && ElementCanvasScrolling.PointerUp(host, canvas, in pointer, usable)
            ? LetGo(host, canvas, (pointer.Buttons & PointerButtons.Left) != 0)
            : usable && canvas.Content?.PointerUp(in pointer, ElementCanvasScrolling.VisibleBox(canvas)) == true && LetGo(host, canvas, true);
    }

    /// <summary>Gives a scroll to the content of the canvas under the pointer, then to the canvas's own scrolling.</summary>
    /// <param name="host">The host.</param>
    /// <param name="scroll">How far it scrolled.</param>
    /// <returns><see langword="true"/> when the canvas used it.</returns>
    public static bool Scrolled(ElementHost host, in ScrollInput scroll)
    {
        if (IsCovered(host) || ElementInput.HitTest(host, host.PointerAt.X, host.PointerAt.Y) is not Canvas canvas || !ElementInput.IsUsable(canvas))
        {
            return false;
        }

        return canvas.Content?.Scrolled(in scroll, ElementCanvasScrolling.VisibleBox(canvas)) == true
            || (canvas.HasScrollExtent && ElementCanvasScrolling.Scrolled(host, canvas, in scroll));
    }

    /// <summary>Lets a held canvas go once a release is used.</summary>
    /// <param name="host">The host.</param>
    /// <param name="canvas">The canvas.</param>
    /// <param name="isHolder">Whether the button that came up is the one that holds it.</param>
    /// <returns><see langword="true"/>, as the release was used.</returns>
    private static bool LetGo(ElementHost host, Canvas canvas, bool isHolder)
    {
        if (isHolder && host.Pressed == canvas)
        {
            host.Pressed = null;
        }

        return true;
    }

    /// <summary>Gets whether an open menu or list has the input.</summary>
    /// <param name="host">The host.</param>
    /// <returns><see langword="true"/> when one has.</returns>
    private static bool IsCovered(ElementHost host) => host.IsMenuOpen || host.OpenList is not null;

    /// <summary>Gets the usable canvas the keyboard is on.</summary>
    /// <param name="host">The host.</param>
    /// <returns>The canvas, or <see langword="null"/>.</returns>
    private static Canvas? WithKeyboard(ElementHost host) =>
        !IsCovered(host) && host.Focused is Canvas canvas && ElementInput.IsUsable(canvas) ? canvas : null;

    /// <summary>Gets the canvas that holds the pointer, or else the one under it.</summary>
    /// <param name="host">The host.</param>
    /// <param name="pointer">The pointer.</param>
    /// <returns>The canvas, or <see langword="null"/>.</returns>
    private static Canvas? HeldOrUnder(ElementHost host, in PointerInput pointer) =>
        IsCovered(host) ? null : host.Pressed as Canvas ?? ElementInput.HitTest(host, pointer.X, pointer.Y) as Canvas;
}
