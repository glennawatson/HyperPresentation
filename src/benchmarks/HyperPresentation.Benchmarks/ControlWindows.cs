// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Controls.Tests;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Core.Input;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Benchmarks;

/// <summary>Opens, draws, lays out and clicks the window of a controls benchmark.</summary>
public static class ControlWindows
{
    /// <summary>The frame width in pixels.</summary>
    private const int FrameWidth = 1280;

    /// <summary>The frame height in pixels.</summary>
    private const int FrameHeight = 800;

    /// <summary>Creates the backend and a window that shows a tree, laid out.</summary>
    /// <param name="form">The window's tree.</param>
    /// <returns>The window.</returns>
    public static ControlWindow Open(Column form)
    {
        var backend = new CpuRenderBackend(static (_, _, _) => { });
        backend.Resize(new(FrameWidth, FrameHeight));
        ShapeCache shapes = new(backend.Surfaces);
        ControlLook look = new(SoftPalettes.Light, ControlMetrics.Default, shapes, new BlockTextPainter());
        var host = ElementHost.Attach(form, look);
        host.Resize(new(0, 0, FrameWidth, FrameHeight));
        _ = ElementLayout.Update(host);
        return new(backend, shapes, look, form, host);
    }

    /// <summary>Releases the window, the shapes and the backend.</summary>
    /// <param name="window">The window.</param>
    public static void Close(ControlWindow window)
    {
        window.Host.Dispose();
        window.Form.Dispose();
        window.Shapes.Dispose();
        window.Backend.Dispose();
    }

    /// <summary>Draws the whole window, laid out already.</summary>
    /// <param name="window">The window.</param>
    public static void Draw(ControlWindow window)
    {
        using var pass = window.Backend.BeginFrame();
        pass.Clear(SoftPalettes.Light.Window.Background);
        ElementPainter.Paint(pass, window.Host);
    }

    /// <summary>Measures and places the window, as after a resize or a change of text size.</summary>
    /// <param name="window">The window.</param>
    public static void Arrange(ControlWindow window)
    {
        _ = ElementLayout.Measure(window.Look, window.Form);
        ElementLayout.Arrange(window.Look, window.Form, new(0, 0, FrameWidth, FrameHeight));
    }

    /// <summary>Presses and releases the left button at a point of the window.</summary>
    /// <param name="window">The window.</param>
    /// <param name="x">The x.</param>
    /// <param name="y">The y.</param>
    /// <returns>Whether the window used the click.</returns>
    public static bool Click(ControlWindow window, int x, int y)
    {
        var down = ElementInput.Handle(window.Host, new(WindowEventKind.PointerDown, x, y, (uint)PointerButtons.Left, 0));
        var up = ElementInput.Handle(window.Host, new(WindowEventKind.PointerUp, x, y, (uint)PointerButtons.Left, 0));
        return down && up;
    }
}
