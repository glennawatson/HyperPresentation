// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;
using HyperPresentation.Text;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;
using static HyperPresentation.Controls.Tests.HostInput;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that a dialog takes the keyboard and the pointer while it is open and gives them back when it closes.</summary>
public sealed class DialogTests
{
    /// <summary>The viewport's width.</summary>
    private const int Width = 640;

    /// <summary>The viewport's height.</summary>
    private const int Height = 480;

    /// <summary>Verifies that showing a dialog moves the keyboard into it and Tab stays inside it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Show_KeepsTheKeyboardInside()
    {
        using var frame = new CpuFrame(Width, Height);
        var parts = Parts();
        using var host = Host(frame, parts.Window);

        host.ShowDialog(parts.Dialog);
        var first = host.Focused;
        _ = Press(host, Key.Tab);
        _ = Press(host, Key.Tab);
        _ = Press(host, Key.Tab);

        await Assert.That(first).IsEqualTo(parts.Name);
        await Assert.That(host.Focused!.Parent).IsNotEqualTo(parts.Window);
    }

    /// <summary>Verifies that Enter presses the dialog's default button, not the window's, and a click behind the dialog does nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Input_GoesOnlyToTheDialog()
    {
        using var frame = new CpuFrame(Width, Height);
        var parts = Parts();
        using var host = Host(frame, parts.Window);
        var windowClicks = 0;
        var dialogClicks = 0;
        using var windowWatch = parts.WindowSave.Clicked.SubscribeSafe(_ => windowClicks++);
        using var dialogWatch = parts.Rename.Clicked.SubscribeSafe(_ => dialogClicks++);
        var behind = parts.WindowSave.Bounds;

        host.ShowDialog(parts.Dialog);
        _ = ElementLayout.Update(host);
        _ = Press(host, Key.Enter);
        _ = ElementInput.Handle(host, new(WindowEventKind.PointerDown, (int)behind.X + 1 + 1, (int)behind.Y + 1 + 1, (uint)PointerButtons.Left, 0));
        _ = ElementInput.Handle(host, new(WindowEventKind.PointerUp, (int)behind.X + 1 + 1, (int)behind.Y + 1 + 1, (uint)PointerButtons.Left, 0));

        await Assert.That(dialogClicks).IsEqualTo(1);
        await Assert.That(windowClicks).IsEqualTo(0);
    }

    /// <summary>Verifies that Escape closes the dialog, signals it, and gives the keyboard back to where it was.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Escape_ClosesAndGivesTheKeyboardBack()
    {
        using var frame = new CpuFrame(Width, Height);
        var parts = Parts();
        using var host = Host(frame, parts.Window);
        var closed = 0;
        using var watch = parts.Dialog.Closed.SubscribeSafe(_ => closed++);
        host.Focus(parts.WindowSave);

        host.ShowDialog(parts.Dialog);
        _ = Press(host, Key.Escape);

        await Assert.That(host.Dialog).IsNull();
        await Assert.That(closed).IsEqualTo(1);
        await Assert.That(host.Focused).IsEqualTo(parts.WindowSave);
    }

    /// <summary>Verifies that a dialog taller than the window shrinks what can scroll and keeps its buttons in the window.</summary>
    /// <param name="grow">The grow weight of the dialog's content; 0 leaves it to the dialog.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    public async Task TallDialog_KeepsItsButtonsInTheWindow(double grow)
    {
        using var frame = new CpuFrame(Width, Height);
        using var host = Host(frame, Parts().Window);
        var pages = new TabView { Grow = 1 };
        var page = new TabPage { Header = "General" };
        for (var i = 0; i < Height; i++)
        {
            page.Add(new CheckBox { Text = "A setting" });
        }

        pages.Add(page);
        var close = new Button { Text = "Close" };
        var content = new Column { Grow = grow };
        content.Add(pages);
        content.Add(close);
        var dialog = new Dialog { Title = "Settings" };
        dialog.Add(content);

        host.ShowDialog(dialog);
        _ = ElementLayout.Update(host);

        await Assert.That(dialog.Bounds.Bottom).IsLessThanOrEqualTo(Height);
        await Assert.That(close.Bounds.Bottom).IsLessThanOrEqualTo(dialog.Bounds.Bottom);
        await Assert.That(pages.Bounds.Bottom).IsLessThanOrEqualTo(close.Bounds.Y);
    }

    /// <summary>Verifies that a form in a growing scroll view is shown whole when it fits, and scrolls down but never across when it does not.</summary>
    /// <param name="rows">The boxes in the form.</param>
    /// <param name="fits">Whether the window is tall enough for them.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(10, true)]
    [Arguments(40, false)]
    public async Task ScrolledForm_IsWholeWhenItFits(int rows, bool fits)
    {
        using var frame = new CpuFrame(Width, Height);
        using var host = Host(frame, Parts().Window);
        var form = new Column();
        for (var i = 0; i < rows; i++)
        {
            form.Add(new CheckBox { Text = "A setting with a name of some length" });
        }

        var scroll = new ScrollView { Grow = 1 };
        scroll.Add(form);
        var close = new Button { Text = "Close" };
        var content = new Column();
        content.Add(scroll);
        content.Add(close);
        var dialog = new Dialog();
        dialog.Add(content);

        host.ShowDialog(dialog);
        _ = ElementLayout.Update(host);
        var area = ElementLayout.ScrolledArea(host.Look, scroll, scroll.Bounds);

        await Assert.That(scroll.Bounds.Height >= scroll.Extent).IsEqualTo(fits);
        await Assert.That(scroll.ExtentAcross).IsLessThanOrEqualTo(area.Width);
        await Assert.That(close.Bounds.Bottom).IsLessThanOrEqualTo(dialog.Bounds.Bottom);
    }

    /// <summary>Verifies that every way the host takes a dialog down tells its subscribers once, as not accepted.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HostTakingTheDialogDown_RaisesClosedOnce()
    {
        using var frame = new CpuFrame(Width, Height);
        var byTop = Parts();
        var byName = Parts();
        var byDispose = Parts();
        var closed = 0;
        using var first = byTop.Dialog.Closed.SubscribeSafe(_ => closed++);
        using var second = byName.Dialog.Closed.SubscribeSafe(_ => closed++);
        using var third = byDispose.Dialog.Closed.SubscribeSafe(_ => closed++);
        var host = Host(frame, byTop.Window);

        host.ShowDialog(byTop.Dialog);
        host.CloseDialog();
        var afterTop = closed;
        host.ShowDialog(byName.Dialog);
        var found = host.CloseDialog(byName.Dialog);
        var missed = host.CloseDialog(byName.Dialog);
        var afterName = closed;
        host.ShowDialog(byDispose.Dialog);
        host.Dispose();

        using (Assert.Multiple())
        {
            await Assert.That(afterTop).IsEqualTo(1);
            await Assert.That(found).IsTrue();
            await Assert.That(missed).IsFalse();
            await Assert.That(afterName).IsEqualTo(1 + 1);
            await Assert.That(closed).IsEqualTo(1 + 1 + 1);
            await Assert.That(byTop.Dialog.IsAccepted).IsFalse();
        }
    }

    /// <summary>Draws a dialog over a window with real text and writes it out beside the test binaries.</summary>
    /// <param name="cancellationToken">Cancels saving the picture.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dialog_Draws(CancellationToken cancellationToken)
    {
        using var frame = new CpuFrame(Width, Height);
        using var text = new FontTextPainter(frame.Backend.Surfaces);
        var parts = Parts();
        using var host = ElementHost.Attach(parts.Window, TestLook.For(frame.Shapes) with { Text = text });
        host.Resize(new(0, 0, Width, Height));
        host.ShowDialog(parts.Dialog);
        using (var pass = frame.Backend.BeginFrame())
        {
            pass.Clear(Theming.SoftPalettes.Light.Window.Background);
            ElementPainter.Paint(pass, host);
        }

        await frame.SaveAsync("gallery-dialog.png", cancellationToken);
        await Assert.That(parts.Dialog.Bounds.Width).IsGreaterThan(0);
        await Assert.That(parts.Dialog.Bounds.X).IsGreaterThan(0);
    }

    /// <summary>Builds a window with a button, and a rename dialog.</summary>
    /// <returns>The parts.</returns>
    private static DialogParts Parts()
    {
        var window = new Column { Padding = 1 + 1 + 1 + 1 + 1 + 1 + 1 + 1 };
        var windowSave = new Button { Text = "Save", IsDefault = true };
        window.Add(new Label { Text = "Notes", Kind = Painting.LabelKind.Heading });
        window.Add(windowSave);
        var dialog = new Dialog { Title = "Rename the note" };
        var name = new TextField { Placeholder = "New name" };
        var rename = new Button { Text = "Rename", IsDefault = true };
        var buttons = new Row();
        buttons.Add(rename);
        buttons.Add(new Button { Text = "Cancel" });
        dialog.Add(new Label { Text = "The note keeps its pages and highlights.", Kind = Painting.LabelKind.Hint });
        dialog.Add(name);
        dialog.Add(buttons);
        return new(window, windowSave, dialog, name, rename);
    }

    /// <summary>Makes a host over a tree and lays it out.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="content">The tree.</param>
    /// <returns>The host.</returns>
    private static ElementHost Host(CpuFrame frame, IElement content) => HostInput.Laid(frame, content, Width, Height);
}
