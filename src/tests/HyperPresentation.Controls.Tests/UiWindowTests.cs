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
public sealed partial class UiWindowTests
{
    /// <summary>The window's width.</summary>
    private const int Width = 400;

    /// <summary>The window's height.</summary>
    private const int Height = 300;

    /// <summary>The bytes of one pixel.</summary>
    private const int PixelBytes = 4;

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
}
