// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Controls.KeyBindings;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;
using static HyperPresentation.Controls.Tests.KeyBindings.KeyBindingTestKit;

namespace HyperPresentation.Controls.Tests.KeyBindings;

/// <summary>Checks a window follows the registry its options name, and that keys reach host actions through the window as a person would press them.</summary>
public sealed class KeyBindingWindowTests
{
    /// <summary>The window's side.</summary>
    private const int Side = 300;

    /// <summary>The chord Control and S.</summary>
    private const string CtrlS = "Ctrl+S";

    /// <summary>How many times the action was invoked in all.</summary>
    private const int Twice = 2;

    /// <summary>Verifies the registry in the options is the one the window reads, at attach and at restyle, and a window with none keeps its own.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Window_FollowsTheRegistryOfItsOptions()
    {
        using FakeWindow window = new(Side, Side);
        using KeyBindingRegistry first = new();
        using KeyBindingRegistry second = new();
        using var ui = UiWindow.Attach(window, new Column(), new("Keys", 0, 0) { KeyBindings = first });
        var attached = ReferenceEquals(ui.Host.KeyBindings, first);

        ui.Restyle(new("Keys", 0, 0) { KeyBindings = second });
        var restyled = ReferenceEquals(ui.Host.KeyBindings, second);
        ui.Restyle(new("Keys", 0, 0));

        await Assert.That(attached).IsTrue();
        await Assert.That(restyled).IsTrue();
        await Assert.That(ReferenceEquals(ui.Host.KeyBindings, second)).IsTrue();
    }

    /// <summary>Verifies a window with no registry in its options still has one with the controls' usual keys.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Window_WithNoRegistry_HasItsOwn()
    {
        using FakeWindow window = new(Side, Side);
        using var ui = UiWindow.Attach(window, new Column(), new("Keys", 0, 0));

        await Assert.That(ui.Host.KeyBindings.Snapshot.Bindings.Length).IsEqualTo(ControlKeyActions.All.Length);
    }

    /// <summary>Verifies a key pressed in the window invokes the host action that holds it, and stops once the person gives the action another key.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task KeyInTheWindow_InvokesTheHostAction_AndFollowsAChange()
    {
        using FakeWindow window = new(Side, Side);
        using KeyBindingRegistry registry = new();
        registry.Define(KeyAction.ForApp(SaveId, "Save", "File", Chord(CtrlS)));
        var saved = 0;
        using var watch = registry.Invoked.SubscribeSafe(_ => saved++);
        using var ui = UiWindow.Attach(window, new Column(), new("Keys", 0, 0) { KeyBindings = registry });

        Press(window, Key.S);
        var first = saved;
        _ = registry.Set(SaveId, [Chord("Ctrl+W")]);
        Press(window, Key.S);
        Press(window, Key.W);

        await Assert.That(first).IsEqualTo(1);
        await Assert.That(saved).IsEqualTo(Twice);
    }

    /// <summary>Verifies a menu item that names an action with no keys shows no shortcut and answers to none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MenuItem_OfAnActionWithNoKeys_HasNoShortcut()
    {
        using ElementDriver driver = new(new Column(), Side, Side);
        driver.Host.KeyBindings.Define(KeyAction.ForApp(SaveId, "Save", "File", Chord(CtrlS)));
        _ = driver.Host.KeyBindings.Set(SaveId, []);
        MenuItem item = new() { Text = "Save", ActionId = SaveId, ShortcutKey = Key.S, ShortcutModifiers = KeyModifiers.Control };

        await Assert.That(ElementKeyBindings.ShortcutOf(driver.Host, item).IsEmpty).IsTrue();
        await Assert.That(ElementKeyBindings.Matches(driver.Host, item, Chord(CtrlS))).IsFalse();
    }

    /// <summary>Presses a key with Control held in a window.</summary>
    /// <param name="window">The window.</param>
    /// <param name="key">The key.</param>
    private static void Press(FakeWindow window, Key key) => window.Raise(new(WindowEventKind.KeyDown, 0, 0, (uint)key, (uint)KeyModifiers.Control));
}
