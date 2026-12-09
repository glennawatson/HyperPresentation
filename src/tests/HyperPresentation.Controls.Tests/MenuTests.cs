// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Layout;
using HyperPresentation.Text;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks menu bars, their menus and submenus, menus shown on their own, and shortcut keys.</summary>
public sealed class MenuTests
{
    /// <summary>The viewport's width.</summary>
    private const int Width = 640;

    /// <summary>The viewport's height.</summary>
    private const int Height = 400;

    /// <summary>Verifies that a click on a title opens its menu, and a click on an item closes it and signals the item.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Click_OpensAndChooses()
    {
        using var frame = new CpuFrame(Width, Height);
        var parts = Parts();
        using var host = Host(frame, parts.Window);
        var saves = 0;
        using var watch = parts.Save.Clicked.SubscribeSafe(_ => saves++);

        Click(host, parts.File.Bounds);
        var opened = host.IsMenuOpen;
        Click(host, ElementMenus.RowBounds(host.Look, host.Menus[0], 1));

        await Assert.That(opened).IsTrue();
        await Assert.That(host.IsMenuOpen).IsFalse();
        await Assert.That(saves).IsEqualTo(1);
    }

    /// <summary>Verifies the keyboard: F10 opens the first menu, Down and Right reach a submenu, Left closes it, Enter chooses.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Keyboard_WalksMenusAndSubmenus()
    {
        using var frame = new CpuFrame(Width, Height);
        var parts = Parts();
        using var host = Host(frame, parts.Window);
        var clicked = 0;
        using var watch = parts.Pdf.Clicked.SubscribeSafe(_ => clicked++);

        _ = Press(host, Key.F10, KeyModifiers.None);
        var first = host.MenuFocus;
        _ = Press(host, Key.Down, KeyModifiers.None);
        _ = Press(host, Key.Down, KeyModifiers.None);
        var onExport = host.MenuFocus;
        _ = Press(host, Key.Right, KeyModifiers.None);
        var depth = host.Menus.Count;
        _ = Press(host, Key.Left, KeyModifiers.None);
        var back = host.Menus.Count;
        _ = Press(host, Key.Right, KeyModifiers.None);
        _ = Press(host, Key.Enter, KeyModifiers.None);

        await Assert.That(first).IsEqualTo(parts.Open);
        await Assert.That(onExport).IsEqualTo(parts.Export);
        await Assert.That(depth).IsEqualTo(1 + 1);
        await Assert.That(back).IsEqualTo(1);
        await Assert.That(clicked).IsEqualTo(1);
        await Assert.That(host.IsMenuOpen).IsFalse();
    }

    /// <summary>Verifies that Right moves across the bar from an item without a submenu, and a checkable item turns over.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Right_MovesAcrossTheBarAndCheckableTurnsOver()
    {
        using var frame = new CpuFrame(Width, Height);
        var parts = Parts();
        using var host = Host(frame, parts.Window);

        _ = Press(host, Key.F10, KeyModifiers.None);
        _ = Press(host, Key.Right, KeyModifiers.None);
        var view = host.Menus[0].Source;
        _ = Press(host, Key.Enter, KeyModifiers.None);

        await Assert.That(view).IsEqualTo(parts.ViewMenu);
        await Assert.That(parts.Night.IsChecked).IsTrue();
    }

    /// <summary>Verifies that an item's shortcut chooses it with no menu open.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Shortcut_ChoosesTheItem()
    {
        using var frame = new CpuFrame(Width, Height);
        var parts = Parts();
        using var host = Host(frame, parts.Window);
        var saves = 0;
        using var watch = parts.Save.Clicked.SubscribeSafe(_ => saves++);

        _ = Press(host, Key.S, KeyModifiers.Control);

        await Assert.That(saves).IsEqualTo(1);
        await Assert.That(host.IsMenuOpen).IsFalse();
    }

    /// <summary>Verifies that a menu shown near the corner stays inside the viewport, and a click outside it closes it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ShownMenu_StaysInsideAndClosesOutside()
    {
        using var frame = new CpuFrame(Width, Height);
        var parts = Parts();
        using var host = Host(frame, parts.Window);
        var menu = new Menu();
        menu.Add(new MenuItem { Text = "Copy" });
        menu.Add(new MenuItem { Text = "Paste" });

        host.ShowMenu(menu, Width - 1, Height - 1);
        var bounds = host.Menus[0].Bounds;
        Click(host, new(1, Height >> 1, 1, 1));

        await Assert.That(bounds.Right).IsLessThanOrEqualTo(Width);
        await Assert.That(bounds.Bottom).IsLessThanOrEqualTo(Height);
        await Assert.That(host.IsMenuOpen).IsFalse();
    }

    /// <summary>Draws a menu bar with a menu and its submenu open, with real text, beside the test binaries.</summary>
    /// <param name="cancellationToken">Cancels saving the picture.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Menus_Draw(CancellationToken cancellationToken)
    {
        using var frame = new CpuFrame(Width, Height);
        using var text = new FontTextPainter(frame.Backend.Surfaces);
        var parts = Parts();
        using var host = ElementHost.Attach(parts.Window, TestLook.For(frame.Shapes) with { Text = text });
        host.Resize(new(0, 0, Width, Height));
        _ = ElementLayout.Update(host);
        _ = Press(host, Key.F10, KeyModifiers.None);
        _ = Press(host, Key.Down, KeyModifiers.None);
        _ = Press(host, Key.Down, KeyModifiers.None);
        _ = Press(host, Key.Right, KeyModifiers.None);
        using (var pass = frame.Backend.BeginFrame())
        {
            pass.Clear(Theming.SoftPalettes.Light.Window.Background);
            ElementPainter.Paint(pass, host);
        }

        await frame.SaveAsync("gallery-menus.png", cancellationToken);
        await Assert.That(host.Menus.Count).IsEqualTo(1 + 1);
    }

    /// <summary>Builds a window with a File and a View menu.</summary>
    /// <returns>The parts.</returns>
    private static MenuParts Parts()
    {
        var open = new MenuItem { Text = "Open…", Shortcut = "Ctrl+O" };
        var save = new MenuItem { Text = "Save", Shortcut = "Ctrl+S", ShortcutKey = Key.S, ShortcutModifiers = KeyModifiers.Control };
        var pdf = new MenuItem { Text = "As PDF" };
        var export = new MenuItem { Text = "Export" };
        export.Add(pdf);
        export.Add(new MenuItem { Text = "As text" });
        var file = new MenuItem { Text = "File" };
        file.Add(open);
        file.Add(save);
        file.Add(export);
        file.Add(new Separator());
        file.Add(new MenuItem { Text = "Quit", Shortcut = "Ctrl+Q" });
        var night = new MenuItem { Text = "Night mode", IsCheckable = true };
        var view = new MenuItem { Text = "View" };
        view.Add(night);
        var bar = new MenuBar();
        bar.Add(file);
        bar.Add(view);
        var window = new Column();
        window.Add(bar);
        window.Add(new Label { Text = "A document" });
        return new(window, file, open, save, export, pdf, view, night);
    }

    /// <summary>Makes a host over a tree and lays it out.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="content">The tree.</param>
    /// <returns>The host.</returns>
    private static ElementHost Host(CpuFrame frame, Element content)
    {
        var host = ElementHost.Attach(content, TestLook.For(frame.Shapes));
        host.Resize(new(0, 0, Width, Height));
        _ = ElementLayout.Update(host);
        return host;
    }

    /// <summary>Presses and releases the left button in the middle of a box.</summary>
    /// <param name="host">The host.</param>
    /// <param name="bounds">The box.</param>
    private static void Click(ElementHost host, in LayoutRect bounds)
    {
        var x = (int)(bounds.X + (bounds.Width / (1 + 1)));
        var y = (int)(bounds.Y + (bounds.Height / (1 + 1)));
        _ = ElementInput.Handle(host, new(WindowEventKind.PointerDown, x, y, (uint)PointerButtons.Left, 0));
        _ = ElementInput.Handle(host, new(WindowEventKind.PointerUp, x, y, (uint)PointerButtons.Left, 0));
    }

    /// <summary>Presses a key.</summary>
    /// <param name="host">The host.</param>
    /// <param name="key">The key.</param>
    /// <param name="held">The modifiers.</param>
    /// <returns>Whether it was used.</returns>
    private static bool Press(ElementHost host, Key key, KeyModifiers held) =>
        ElementInput.Handle(host, new(WindowEventKind.KeyDown, 0, 0, (uint)key, (uint)held));
}
