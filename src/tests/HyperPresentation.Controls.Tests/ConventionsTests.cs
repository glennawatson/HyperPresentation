// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Conventions;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;
using static HyperPresentation.Controls.Tests.WindowInput;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that the controls follow each platform's habits: shortcut labels, word moves, Command with the arrows and dialog button order.</summary>
public sealed class ConventionsTests
{
    /// <summary>The viewport's width.</summary>
    private const int Width = 640;

    /// <summary>The viewport's height.</summary>
    private const int Height = 400;

    /// <summary>A line of words to move through.</summary>
    private const string Words = "calm clear text";

    /// <summary>Verifies that shortcuts are written with symbols on macOS and words elsewhere.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Labels_FollowThePlatform()
    {
        const KeyModifiers save = KeyModifiers.Control | KeyModifiers.Shift;

        await Assert.That(ShortcutLabels.Label(InputConventions.MacOS, Key.S, save)).IsEqualTo("⇧⌘S");
        await Assert.That(ShortcutLabels.Label(InputConventions.Windows, Key.S, save)).IsEqualTo("Ctrl+Shift+S");
        await Assert.That(ShortcutLabels.Label(InputConventions.Gnome, Key.Digit1, KeyModifiers.Alt)).IsEqualTo("Alt+1");
        await Assert.That(ShortcutLabels.Label(InputConventions.MacOS, Key.Back, KeyModifiers.Control)).IsEqualTo("⌘⌫");
    }

    /// <summary>Verifies that a menu item with a key and no label of its own shows one written the platform's way, kept until the key changes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MenuItem_WritesItsShortcut()
    {
        using var window = new FakeWindow(Width, Height);
        var item = new MenuItem { Text = "Save", ShortcutKey = Key.S, ShortcutModifiers = KeyModifiers.Control };
        using var ui = Open(window, new Label { Text = "Menus" });
        ui.Host.Conventions = InputConventions.MacOS;

        var first = ElementMenus.ShortcutOf(ui.Host, item);
        var again = ElementMenus.ShortcutOf(ui.Host, item);
        ui.Host.Conventions = InputConventions.Kde;
        var kde = ElementMenus.ShortcutOf(ui.Host, item);

        await Assert.That(first).IsEqualTo("⌘S");
        await Assert.That(again).IsSameReferenceAs(first);
        await Assert.That(kde).IsEqualTo("Ctrl+S");
    }

    /// <summary>Verifies that Option moves by word and Command goes to the end on macOS, and Control moves by word elsewhere.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Words_MoveThePlatformsWay()
    {
        var field = new TextField { Text = Words };
        var mac = InputConventions.MacOS;
        var windows = InputConventions.Windows;

        field.MoveCaret(0);
        _ = ElementTextInput.Key(field, Key.Right, KeyModifiers.Alt, null, mac);
        var macWord = field.Caret;
        _ = ElementTextInput.Key(field, Key.Right, KeyModifiers.Control, null, mac);
        var macEnd = field.Caret;
        field.MoveCaret(0);
        _ = ElementTextInput.Key(field, Key.Right, KeyModifiers.Control, null, windows);
        var windowsWord = field.Caret;

        await Assert.That(macWord).IsEqualTo("calm".Length);
        await Assert.That(macEnd).IsEqualTo(Words.Length);
        await Assert.That(windowsWord).IsEqualTo("calm".Length);
    }

    /// <summary>
    /// Verifies that a field's keys follow its host's conventions when it has a host, whatever platform the tests run on, and the
    /// running platform's when it has none.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Key_FollowsTheHostsConventions()
    {
        using var window = new FakeWindow(Width, Height);
        var hosted = new TextField { Text = Words };
        var loose = new TextField { Text = Words };
        using var ui = Open(window, hosted);
        ui.Host.Conventions = InputConventions.MacOS;

        hosted.MoveCaret(0);
        _ = ElementTextInput.Key(hosted, Key.Right, KeyModifiers.Control, null);
        loose.MoveCaret(0);
        _ = ElementTextInput.Key(loose, Key.Right, InputConventions.Gnome.Word, null);

        using (Assert.Multiple())
        {
            await Assert.That(hosted.Caret).IsEqualTo(Words.Length);
            await Assert.That(loose.Caret).IsEqualTo("calm".Length);
            await Assert.That(static () => ElementTextInput.Key(null!, Key.Right, KeyModifiers.None, null)).Throws<ArgumentNullException>();
        }
    }

    /// <summary>Verifies that dialog buttons share one width, sit at the right, and put the default button where the platform does.</summary>
    /// <param name="order">The platform's order.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(DialogButtonOrder.AffirmativeFirst)]
    [Arguments(DialogButtonOrder.AffirmativeLast)]
    public async Task DialogButtons_FollowThePlatform(DialogButtonOrder order)
    {
        using var window = new FakeWindow(Width, Height);
        var buttons = new DialogButtons { Order = order };
        var cancel = new Button { Text = "Cancel" };
        var apply = new Button { Text = "Apply changes", IsDefault = true };
        buttons.Add(cancel);
        buttons.Add(apply);
        using var ui = Open(window, buttons);

        var defaultFirst = apply.Bounds.X < cancel.Bounds.X;
        var rightmost = Math.Max(apply.Bounds.Right, cancel.Bounds.Right);

        await Assert.That(defaultFirst).IsEqualTo(order == DialogButtonOrder.AffirmativeFirst);
        await Assert.That(cancel.Bounds.Width).IsEqualTo(apply.Bounds.Width);
        await Assert.That(rightmost).IsEqualTo(buttons.Bounds.Right);
        await Assert.That(buttons.Children[0]).IsEqualTo(defaultFirst ? apply : cancel);
    }

    /// <summary>Verifies that dialog buttons with no order of their own follow the conventions of the window they are in.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DialogButtons_WithoutAnOrder_FollowTheirWindow()
    {
        using var window = new FakeWindow(Width, Height) { Traits = new(InputConventions.Windows, RenderBackendKind.Direct3D12) };
        var buttons = new DialogButtons();

        await Assert.That(buttons.Order).IsEqualTo(InputConventions.Gnome.ButtonOrder);
        using var ui = Open(window, buttons);

        using (Assert.Multiple())
        {
            await Assert.That(ui.Host.Conventions).IsEqualTo(InputConventions.Windows);
            await Assert.That(buttons.Order).IsEqualTo(DialogButtonOrder.AffirmativeFirst);
        }
    }
}
