// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Sheets;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that a press whose release will never come lets the held control go without it acting.</summary>
public sealed class ElementCancellationTests
{
    /// <summary>The column a table is resizing.</summary>
    private const int Column = 1;

    /// <summary>The side of the frame the look is made from.</summary>
    private const int Side = 64;

    /// <summary>The pointer of the press that is cancelled.</summary>
    private static readonly PointerInput Cancelled = new(1, 1, PointerButtons.None, KeyModifiers.None);

    /// <summary>A held button lets go without being clicked, and a second cancel, or one with nothing held, does nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Button_LetsGoWithoutClicking()
    {
        var button = new Button { Text = "Delete" };
        using var frame = new CpuFrame(Side, Side);
        using var host = ElementHost.Attach(button, TestLook.For(frame.Shapes));
        var clicks = 0;
        using var watch = button.Clicked.SubscribeSafe(_ => clicks++, static _ => { });
        host.Pressed = button;

        var first = ElementInput.PointerCancelled(host, Cancelled);
        var second = ElementInput.PointerCancelled(host, Cancelled);

        await Assert.That(first).IsTrue();
        await Assert.That(second).IsFalse();
        await Assert.That(host.Pressed).IsNull();
        await Assert.That(clicks).IsEqualTo(0);
    }

    /// <summary>A cancelled press leaves an open menu open, and what is under it alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OpenMenu_StaysOpen()
    {
        var export = new MenuButton { Text = "Export" };
        export.Add(new MenuItem { Text = "As PDF" });
        using var driver = new ElementDriver(export, Side, Side);
        driver.Layout();
        ElementPanels.OpenMenu(driver.Host, export);
        driver.Host.Pressed = export;

        var used = ElementInput.PointerCancelled(driver.Host, Cancelled);

        await Assert.That(used).IsTrue();
        await Assert.That(driver.Host.IsMenuOpen).IsTrue();
        await Assert.That(driver.Host.Pressed).IsSameReferenceAs(export);
    }

    /// <summary>Each kind of drag ends where it is.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Drags_End()
    {
        var table = new Table { Resizing = Column };
        var bar = new MediaBar { IsSeeking = true };
        var content = new RecordingCanvasContent();
        var canvas = new Canvas { Content = content };
        var sheets = new SheetView { Dragging = SheetDrag.Sheets };
        var pad = new InkPad();
        var tabs = new TabView();
        var blank = new Canvas();
        var overlay = new RecordingOverlay();
        var bare = new SheetView { Dragging = SheetDrag.Sheets, Overlay = overlay };
        var column = new Column();
        IElement[] dragged = [table, bar, canvas, sheets, pad, tabs, blank, bare];
        foreach (var element in dragged)
        {
            column.Add(element);
        }

        using var frame = new CpuFrame(Side, Side);
        using var host = ElementHost.Attach(column, TestLook.For(frame.Shapes));
        foreach (var element in dragged)
        {
            host.Pressed = element;
            await Assert.That(ElementInput.PointerCancelled(host, Cancelled)).IsTrue();
        }

        await Assert.That(table.Resizing).IsEqualTo(-1);
        await Assert.That(bar.IsSeeking).IsFalse();
        await Assert.That(sheets.Dragging).IsEqualTo(SheetDrag.None);
        await Assert.That(bare.Dragging).IsEqualTo(SheetDrag.None);
        await Assert.That(content.IsCancelled).IsTrue();
        await Assert.That(host.Pressed).IsNull();
    }
}
