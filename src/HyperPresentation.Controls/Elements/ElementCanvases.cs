// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Elements;

/// <summary>Measures, draws and routes input to canvases, the boxes apps draw in themselves.</summary>
internal static class ElementCanvases
{
    /// <summary>The rows of text a canvas asks room for when it is given no size.</summary>
    private const int AskedRows = 8;

    /// <summary>Measures a canvas: its asked size, or a modest box that grows with its share of a panel.</summary>
    /// <param name="look">The look.</param>
    /// <returns>The size.</returns>
    internal static ControlSize Measure(ControlLook look) =>
        new(look.Metrics.ButtonMinWidth * (AskedRows >> 1), look.Metrics.RowHeight * AskedRows);

    /// <summary>Draws a canvas's content clipped to it, then the focus ring around it while it has the keyboard where shown.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="host">The host.</param>
    /// <param name="canvas">The canvas.</param>
    /// <param name="state">Its state.</param>
    internal static void Draw(IFramePass pass, ElementHost host, Canvas canvas, ControlState state)
    {
        var bounds = ElementCanvasScrolling.VisibleBox(canvas);
        var outer = host.Clip;
        var clip = outer.Width > 0 ? bounds.Intersect(outer) : bounds;
        if (canvas.Content is { } content && clip.Width > 0 && clip.Height > 0)
        {
            pass.SetClip(clip);
            host.IsAnimating |= content.Paint(pass, new(bounds, clip, host.Look, host.Clock, host.Focused == canvas));
            ListPainter.Restore(pass, in outer);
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

    /// <summary>
    /// Offers an input event to the canvas it is aimed at before the tree sees it: the pointer to the canvas held or under it, the
    /// wheel to the canvas under it, and keys and text to the canvas with the keyboard. A press the content takes holds the pointer.
    /// </summary>
    /// <param name="host">The host.</param>
    /// <param name="windowEvent">The event.</param>
    /// <returns><see langword="true"/> when the canvas's content used it.</returns>
    internal static bool Offer(ElementHost host, in WindowEvent windowEvent)
    {
        if (host.IsMenuOpen || host.OpenList is not null || Target(host, windowEvent) is not { } canvas)
        {
            return false;
        }

        var usable = ElementInput.IsUsable(canvas);
        if (canvas.HasScrollExtent && ElementCanvasScrolling.OfferPointer(host, canvas, windowEvent, usable))
        {
            if ((windowEvent.Buttons & PointerButtons.Left) != 0)
            {
                Follow(host, canvas, windowEvent.Kind);
            }

            // Keep pointer position and tool tips up to date without forwarding bar movements to the app.
            return windowEvent.Kind != WindowEventKind.PointerMoved;
        }

        return usable && OfferContent(host, canvas, windowEvent);
    }

    /// <summary>Lets the app handle the event first, then tries the default scroll commands.</summary>
    /// <param name="host">The host.</param>
    /// <param name="canvas">The canvas.</param>
    /// <param name="windowEvent">The event.</param>
    /// <returns>Whether the event was used.</returns>
    private static bool OfferContent(ElementHost host, Canvas canvas, in WindowEvent windowEvent)
    {
        if (canvas.Content?.Handle(windowEvent, ElementCanvasScrolling.VisibleBox(canvas)) != true)
        {
            return canvas.HasScrollExtent && ElementCanvasScrolling.Navigate(host, canvas, windowEvent);
        }

        Follow(host, canvas, windowEvent.Kind);

        // A move the content takes still reaches the tree, which keeps what is under the pointer and its tool tip.
        return windowEvent.Kind != WindowEventKind.PointerMoved;
    }

    /// <summary>Finds the canvas an event is aimed at.</summary>
    /// <param name="host">The host.</param>
    /// <param name="windowEvent">The event.</param>
    /// <returns>The canvas, or <see langword="null"/>.</returns>
    private static Canvas? Target(ElementHost host, in WindowEvent windowEvent) => windowEvent.Kind switch
    {
        WindowEventKind.KeyDown or WindowEventKind.KeyUp or WindowEventKind.TextInput => host.Focused as Canvas,
        WindowEventKind.PointerMoved or WindowEventKind.PointerUp => host.Pressed as Canvas ?? ElementInput.HitTest(host, windowEvent.X, windowEvent.Y) as Canvas,
        WindowEventKind.PointerDown => ElementInput.HitTest(host, windowEvent.X, windowEvent.Y) as Canvas,
        WindowEventKind.Scrolled => ElementInput.HitTest(host, host.PointerAt.X, host.PointerAt.Y) as Canvas,
        _ => null,
    };

    /// <summary>Keeps the tree in step with what the content took: a press holds the pointer and takes the keyboard, a release lets go.</summary>
    /// <param name="host">The host.</param>
    /// <param name="canvas">The canvas.</param>
    /// <param name="kind">The event's kind.</param>
    private static void Follow(ElementHost host, Canvas canvas, WindowEventKind kind)
    {
        if (kind == WindowEventKind.PointerDown)
        {
            host.Pressed = canvas;
            if (canvas.IsFocusable && host.Focused != canvas)
            {
                host.Focus(canvas);
                host.FocusVisible = false;
            }
        }
        else if (kind == WindowEventKind.PointerUp && host.Pressed == canvas)
        {
            host.Pressed = null;
        }
    }
}
