// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Controls.Sheets;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks how a window of controls is opened, run, restyled, shown the right pointer and closed.</summary>
public sealed class UiWindowRunTests
{
    /// <summary>The window's width.</summary>
    private const int Width = 400;

    /// <summary>The window's height.</summary>
    private const int Height = 300;

    /// <summary>The height of a window with room for everything.</summary>
    private const int TallHeight = 1000;

    /// <summary>The height of a split view.</summary>
    private const int SplitSide = 60;

    /// <summary>A half.</summary>
    private const double Half = 0.5;

    /// <summary>A display scale of one and a half.</summary>
    private const double Scale = 1.5;

    /// <summary>Verifies that a window with no accessibility bridge publishes nothing, and a given size is asked for.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Attach_WithoutABridgeAndWithASize()
    {
        using var window = new FakeWindow(Width, Height) { HasBridge = false };
        using var ui = UiWindow.Attach(window, Column(new Label { Text = "x" }), new("Plain", Width, Height));

        await Assert.That(window.Tree).IsNull();
        await Assert.That(window.AskedSize.Width).IsEqualTo(Width);
        await Assert.That(ui.Platform).IsEqualTo(window);
        await Assert.That(static () => UiWindow.Attach(null!, new Column(), new("x", 0, 0))).Throws<ArgumentNullException>();
        await Assert.That(() => UiWindow.Attach(window, null!, new("x", 0, 0))).Throws<ArgumentNullException>();
        await Assert.That(() => UiWindow.Attach(window, new Column(), null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that Restyle changes the title and the look, and Close ends Run after the pumps being made.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Restyle_AndRun()
    {
        using var window = new FakeWindow(Width, Height);
        using var ui = UiWindow.Attach(window, Column(new Label { Text = "x" }), new("First", 0, 0));
        var before = ui.Host.Look;
        window.WhenPumped = ui.Close;

        ui.Restyle(new("Second", 0, 0) { Palette = SoftPalettes.Dark });
        ui.Run();

        await Assert.That(window.Title).IsEqualTo("Second");
        await Assert.That(ui.Host.Look).IsNotEqualTo(before);
        await Assert.That(window.Pumped).IsEqualTo(1);
        await Assert.That(ui.IsOpen).IsFalse();
        await Assert.That(() => ui.Restyle(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that a window whose click handler throws reports it and still closes when asked.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Events_AfterAHandlerFails_AreStillHandled()
    {
        using var window = new FakeWindow(Width, Height);
        var logger = new RecordingLogger();
        var button = new Button { Text = "Break" };
        using var breaking = button.Clicked.Subscribe(static _ => throw new InvalidOperationException("The view model failed."));
        using var ui = UiWindow.Attach(window, Column(button), new("Form", 0, 0) { Logger = logger });
        ui.Draw();
        var x = (int)ElementDriver.MiddleX(button);
        var y = (int)ElementDriver.MiddleY(button);

        window.Raise(new(WindowEventKind.PointerDown, x, y, (uint)PointerButtons.Left, 0));
        window.Raise(new(WindowEventKind.PointerUp, x, y, (uint)PointerButtons.Left, 0));
        window.Close();

        await Assert.That(ui.IsOpen).IsFalse();
        await Assert.That(logger.Entries).Contains(static entry => entry.Exception is InvalidOperationException);
    }

    /// <summary>Verifies that a pointer resting on a control with a tool tip shows it on the next pump.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Pump_ShowsAToolTipOnceThePointerRests()
    {
        using var window = new FakeWindow(Width, Height);
        var button = new Button { Text = "Tip", ToolTip = "A hint" };
        using var ui = UiWindow.Attach(window, Column(button), new("Form", 0, 0) { ToolTipDelay = 0 });
        window.Raise(new(WindowEventKind.Exposed, 0, 0, 0, 0));

        ui.Pump(0);
        var early = ui.Host.ToolTipShown;
        Move(window, button);
        ui.Pump(0);

        await Assert.That(early).IsFalse();
        await Assert.That(ui.Host.ToolTipShown).IsTrue();
    }

    /// <summary>Verifies that a frame with something moving asks for the next, and a changed scale or backend makes a new look.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Draw_AnimatesAndKeepsTheLook()
    {
        using var window = new FakeWindow(Width, Height);
        using var ui = UiWindow.Attach(window, Column(new ProgressBar { IsIndeterminate = true }), new("Form", 0, 0) { ReduceMotion = false });
        window.Raise(new(WindowEventKind.Exposed, 0, 0, 0, 0));
        var asked = window.FramesAsked;
        var look = ui.Host.Look;

        window.Raise(new(WindowEventKind.Resized, 0, 0, 0, 0));
        var animated = window.FramesAsked > asked;
        window.Scale = Scale;
        ui.Draw();
        var rescaled = ui.Host.Look;
        window.SwapBackend();
        ui.Draw();

        await Assert.That(animated).IsTrue();
        await Assert.That(rescaled).IsNotEqualTo(look);
        await Assert.That(ui.Host.Look).IsNotEqualTo(rescaled);
    }

    /// <summary>Verifies the pointer shape shown over each kind of element and while one is held.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Cursor_FitsTheElementUnderThePointer()
    {
        using var window = new FakeWindow(Width, TallHeight);
        var canvas = new Canvas { Cursor = PointerCursor.Hand };
        var stacked = new SplitView { IsStacked = true, Height = SplitSide };
        stacked.Add(new Label { Text = "A" });
        stacked.Add(new Label { Text = "B" });
        var side = new SplitView { Height = SplitSide };
        side.Add(new Label { Text = "A" });
        side.Add(new Label { Text = "B" });
        var sheets = new SheetView { Dragging = SheetDrag.Sheets };
        var off = new TextField { IsEnabled = false };
        var button = new Button { Text = "B" };
        var column = new Column();
        column.Add(canvas);
        column.Add(stacked);
        column.Add(side);
        column.Add(sheets);
        column.Add(off);
        column.Add(button);
        using var ui = UiWindow.Attach(window, column, new("Form", 0, 0));
        window.Raise(new(WindowEventKind.Exposed, 0, 0, 0, 0));

        Move(window, canvas);
        var hand = window.Cursor;
        MoveToDivider(window, stacked);
        var down = window.Cursor;
        MoveToDivider(window, side);
        var across = window.Cursor;
        ui.Host.Pressed = sheets;
        Move(window, button);
        var move = window.Cursor;
        ui.Host.Pressed = null;
        Move(window, off);
        var disabled = window.Cursor;
        Move(window, button);
        var arrow = window.Cursor;

        await Assert.That(hand).IsEqualTo(PointerCursor.Hand);
        await Assert.That(down).IsEqualTo(PointerCursor.ResizeDown);
        await Assert.That(across).IsEqualTo(PointerCursor.ResizeAcross);
        await Assert.That(move).IsEqualTo(PointerCursor.Move);
        await Assert.That(disabled).IsEqualTo(PointerCursor.Arrow);
        await Assert.That(arrow).IsEqualTo(PointerCursor.Arrow);
    }

    /// <summary>Checks that the canvas's custom cursor does not replace the default arrow on its scroll bars.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Cursor_VirtualCanvasBarShowsArrow()
    {
        using var window = new FakeWindow(Width, Height);
        var canvas = new Canvas { Cursor = PointerCursor.Hand };
        canvas.SetScrollExtent(new(0, Height + Height));
        using var ui = UiWindow.Attach(window, canvas, new("Form", 0, 0));
        window.Raise(new(WindowEventKind.Exposed, 0, 0, 0, 0));

        Move(window, canvas);
        var contentCursor = window.Cursor;
        window.Raise(new(WindowEventKind.PointerMoved, (int)canvas.Bounds.Right - 1, (int)ElementDriver.MiddleY(canvas), 0, 0));

        await Assert.That(contentCursor).IsEqualTo(PointerCursor.Hand);
        await Assert.That(window.Cursor).IsEqualTo(PointerCursor.Arrow);
    }

    /// <summary>Verifies the pointer shape chosen for every kind of element, held canvas and table edge.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CursorFor_CoversEveryKindOfElement()
    {
        using var window = new FakeWindow(Width, Height);
        var canvas = new Canvas { Cursor = PointerCursor.Hand };
        canvas.SetScrollExtent(new(0, Height + Height));
        using var ui = UiWindow.Attach(window, canvas, new("Form", 0, 0));
        window.Raise(new(WindowEventKind.Exposed, 0, 0, 0, 0));
        var host = ui.Host;

        host.Pressed = canvas;
        var heldContent = UiWindow.CursorFor(canvas, host);
        canvas.BarPress = new(Orientation.Vertical, null);
        var heldBar = UiWindow.CursorFor(canvas, host);
        host.Pressed = null;

        await Assert.That(heldContent).IsEqualTo(PointerCursor.Hand);
        await Assert.That(heldBar).IsEqualTo(PointerCursor.Arrow);
        await Assert.That(UiWindow.CursorFor(null, host)).IsEqualTo(PointerCursor.Arrow);
        await Assert.That(UiWindow.CursorFor(new TextField(), host)).IsEqualTo(PointerCursor.Text);
        await Assert.That(UiWindow.CursorFor(new Canvas { Cursor = PointerCursor.Move }, host)).IsEqualTo(PointerCursor.Move);
        await Assert.That(UiWindow.CursorFor(new SheetView(), host)).IsEqualTo(PointerCursor.Arrow);
        await Assert.That(UiWindow.CursorFor(new Table { Resizing = 0 }, host)).IsEqualTo(PointerCursor.ResizeAcross);
        await Assert.That(UiWindow.CursorFor(new Table { HoverEdge = 0 }, host)).IsEqualTo(PointerCursor.ResizeAcross);
        await Assert.That(UiWindow.CursorFor(new Table(), host)).IsEqualTo(PointerCursor.Arrow);
    }

    /// <summary>Verifies that disposing a window disposes what it owns, and that it can be disposed once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_ReleasesWhatItOwns()
    {
        using var window = new FakeWindow(Width, Height);
        var owned = new CountingDisposable();
        var ui = UiWindow.Attach(window, Column(new Label { Text = "x" }), new("Form", 0, 0), owned);
        window.Raise(new(WindowEventKind.Exposed, 0, 0, 0, 0));

        ui.Dispose();

        await Assert.That(owned.Disposals).IsEqualTo(1);
        await Assert.That(ui.IsOpen).IsFalse();
    }

    /// <summary>Makes a column of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The column.</returns>
    private static Column Column(IElement element)
    {
        var column = new Column();
        column.Add(element);
        return column;
    }

    /// <summary>Moves the pointer to the middle of an element.</summary>
    /// <param name="window">The window.</param>
    /// <param name="element">The element.</param>
    private static void Move(FakeWindow window, IElement element) =>
        window.Raise(new(WindowEventKind.PointerMoved, (int)ElementDriver.MiddleX(element), (int)ElementDriver.MiddleY(element), 0, 0));

    /// <summary>Moves the pointer onto a split view's divider.</summary>
    /// <param name="window">The window.</param>
    /// <param name="split">The split view.</param>
    private static void MoveToDivider(FakeWindow window, SplitView split) =>
        window.Raise(new(WindowEventKind.PointerMoved, (int)(split.Divider.X + (split.Divider.Width * Half)), (int)(split.Divider.Y + (split.Divider.Height * Half)), 0, 0));
}
