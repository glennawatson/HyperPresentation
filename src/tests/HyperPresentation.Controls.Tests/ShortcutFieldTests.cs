// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Conventions;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks a shortcut field records the keys pressed on it, before any menu, and shows them as the platform writes shortcuts.</summary>
public sealed class ShortcutFieldTests
{
    /// <summary>The frame's width.</summary>
    private const int Width = 640;

    /// <summary>The frame's height.</summary>
    private const int Height = 480;

    /// <summary>Gets Control+Shift+S.</summary>
    private static KeyChord Saving { get; } = new(Key.S, KeyModifiers.Control | KeyModifiers.Shift);

    /// <summary>Checks the next key with its modifiers becomes the shortcut, before a menu with that shortcut can take it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Key_BecomesTheShortcut_BeforeAMenu()
    {
        var saved = 0;
        var save = new MenuItem { Text = "Save", ShortcutKey = Key.S, ShortcutModifiers = KeyModifiers.Control };
        using var saving = save.Clicked.SubscribeSafe(_ => saved++);
        var file = new MenuItem { Text = "File" };
        file.Add(save);
        var bar = new MenuBar();
        bar.Add(file);
        var field = new ShortcutField { Text = "Save shortcut", Placeholder = "Press a shortcut" };
        using var window = new Column();
        window.Add(bar);
        window.Add(field);
        using var driver = new ElementDriver(window, Width, Height);
        var recorded = new List<KeyChord>();
        using var watch = field.ShortcutChanged.SubscribeSafe(recorded.Add);
        driver.Paint();
        driver.Host.Focus(field);

        var used = driver.Key(Key.S, KeyModifiers.Control | KeyModifiers.Meta);
        driver.Paint();
        var written = ElementShortcuts.WrittenOf(driver.Host.Conventions, field);
        _ = driver.Key(Key.S, KeyModifiers.Control | KeyModifiers.Meta);
        _ = driver.Key(Key.F5);
        _ = driver.Key(Key.Back, KeyModifiers.Shift);
        _ = driver.Key(Key.Back);

        await Assert.That(used).IsTrue();
        await Assert.That(saved).IsEqualTo(0);
        await Assert.That(written).IsEqualTo(ShortcutLabels.Label(driver.Host.Conventions, Key.S, KeyModifiers.Control | KeyModifiers.Meta));
        KeyChord[] expected = [new(Key.S, KeyModifiers.Control | KeyModifiers.Meta), new(Key.F5, KeyModifiers.None), new(Key.Back, KeyModifiers.Shift), default];
        await Assert.That(recorded).IsEquivalentTo(expected);
        await Assert.That(field.Shortcut.IsEmpty).IsTrue();
        await Assert.That(ElementShortcuts.WrittenOf(driver.Host.Conventions, field)).IsEqualTo(string.Empty);
    }

    /// <summary>Checks Tab, Escape, Enter and keys with no name keep their meaning, and a disabled or unfocused field records nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OtherKeys_KeepTheirMeaning()
    {
        var field = new ShortcutField { Shortcut = Saving };
        var next = new Button { Text = "Next" };
        using var row = new Row();
        row.Add(field);
        row.Add(next);
        using var driver = new ElementDriver(row, Width, Height);
        driver.Host.Focus(field);

        var escape = ElementShortcuts.Record(driver.Host, Key.Escape, KeyModifiers.None);
        var enter = ElementShortcuts.Record(driver.Host, Key.Enter, KeyModifiers.None);
        var other = ElementShortcuts.Record(driver.Host, Key.Other, KeyModifiers.Control);
        _ = driver.Key(Key.Tab);
        var moved = driver.Host.Focused;
        var unfocused = ElementShortcuts.Record(driver.Host, Key.A, KeyModifiers.Control);
        driver.Host.Focus(field);
        field.IsEnabled = false;
        var disabled = ElementShortcuts.Record(driver.Host, Key.A, KeyModifiers.Control);
        field.Record(default);

        await Assert.That(escape).IsFalse();
        await Assert.That(enter).IsFalse();
        await Assert.That(other).IsFalse();
        await Assert.That(moved).IsSameReferenceAs(next);
        await Assert.That(unfocused).IsFalse();
        await Assert.That(disabled).IsFalse();
        await Assert.That(field.Shortcut).IsEqualTo(Saving);
    }

    /// <summary>Checks the written shortcut is kept until the shortcut or the platform's way of writing changes, and what a reader hears.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Written_IsKeptAndRead()
    {
        var field = new ShortcutField { Text = "Find shortcut", Shortcut = new(Key.F, KeyModifiers.Control) };
        using var driver = new ElementDriver(field, Width, Height);
        var words = driver.Host.Conventions with { SymbolShortcuts = false };
        var symbols = words with { SymbolShortcuts = true };

        var first = ElementShortcuts.WrittenOf(words, field);
        var again = ElementShortcuts.WrittenOf(words, field);
        var symbolic = ElementShortcuts.WrittenOf(symbols, field);
        field.Shortcut = new(Key.G, KeyModifiers.Control);
        var changed = ElementShortcuts.WrittenOf(words, field);

        await Assert.That(again).IsSameReferenceAs(first);
        await Assert.That(symbolic).IsEqualTo(ShortcutLabels.Label(symbols, Key.F, KeyModifiers.Control));
        await Assert.That(changed).IsEqualTo(ShortcutLabels.Label(words, Key.G, KeyModifiers.Control));
        await Assert.That(ElementKinds.Role(field)).IsEqualTo(AccessibleRole.Edit);
        await Assert.That(ElementKinds.NameOf(field)).IsEqualTo("Find shortcut");
        await Assert.That(ElementKinds.ValueOf(field)).IsEqualTo(ElementShortcuts.WrittenOf(driver.Host.Conventions, field));
        await Assert.That(ElementKinds.States(field)).IsEqualTo(AccessibleStates.Editable);
        await Assert.That(ElementKinds.TakesKeyboard(field)).IsTrue();
        await Assert.That(ElementShortcuts.ValueOf(new ShortcutField())).IsEqualTo(string.Empty);
    }

    /// <summary>Checks the family leaves other kinds alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OtherKinds_AreLeftAlone()
    {
        using var label = new Label();
        using var driver = new ElementDriver(label, Width, Height);
        using var pass = driver.Frame.Backend.BeginFrame();

        await Assert.That(ElementShortcuts.Draw(pass, driver.Host, label, Painting.ControlState.None)).IsFalse();
        await Assert.That(ElementShortcuts.RoleOf(label)).IsNull();
        await Assert.That(ElementShortcuts.NameOf(label)).IsNull();
        await Assert.That(ElementShortcuts.ValueOf(label)).IsNull();
        await Assert.That(ElementShortcuts.StatesOf(label)).IsEqualTo(AccessibleStates.None);
    }
}
