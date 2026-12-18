// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;

namespace HyperPresentation.Controls.Tests;

/// <summary>Verifies which keys choose a menu item from anywhere in the window, and which a focused control keeps.</summary>
public sealed class ElementShortcutKeysTests
{
    /// <summary>Two words, to move across.</summary>
    private const string Phrase = "one two";

    /// <summary>Gets the function keys.</summary>
    private static Key[] FunctionKeys => ShortcutKeys.Function;

    /// <summary>Gets the keys that write no character, which choose their item when nothing else used them.</summary>
    private static Key[] QuietKeys => ShortcutKeys.Quiet;

    /// <summary>Gets the keys that write a character, or that move the keyboard.</summary>
    private static Key[] TypingKeys => ShortcutKeys.Typing;

    /// <summary>Verifies that a function key, alone or with Shift, chooses its item whichever control has the keyboard.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FunctionKey_ChoosesItsItemFromAnywhere()
    {
        var chosen = 0;
        var expected = 0;
        foreach (var held in new[] { KeyModifiers.None, KeyModifiers.Shift })
        {
            foreach (var key in FunctionKeys)
            {
                using var window = new ShortcutWindow();
                _ = window.Add(key, held);
                foreach (var focus in Focuses(window))
                {
                    window.Focus(focus);
                    chosen += window.Press(key, held);
                    expected++;
                }
            }
        }

        await Assert.That(chosen).IsEqualTo(expected);
    }

    /// <summary>Verifies that a function key with Shift does not choose the item of the same key alone, nor the other way round.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FunctionKey_ChoosesTheItemOfItsOwnModifiers()
    {
        using var window = new ShortcutWindow();
        _ = window.Add(Key.F5, KeyModifiers.None);
        _ = window.Add(Key.F5, KeyModifiers.Shift);

        var plain = window.Press(Key.F5, KeyModifiers.None);
        var shifted = window.Press(Key.F5, KeyModifiers.Shift);
        var other = window.Press(Key.F6, KeyModifiers.None);

        await Assert.That(plain).IsEqualTo(1);
        await Assert.That(shifted).IsEqualTo(1);
        await Assert.That(other).IsEqualTo(0);
    }

    /// <summary>Verifies that an item that cannot be used is not chosen by a function key or a quiet key, so another key does what it did.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DisabledItem_DoesNotUseTheKey()
    {
        using var window = new ShortcutWindow();
        window.Add(Key.F5, KeyModifiers.None).IsEnabled = false;
        window.Add(Key.Delete, KeyModifiers.None).IsEnabled = false;
        window.Focus(window.Button);

        var function = window.Press(Key.F5, KeyModifiers.None);
        var quiet = window.Press(Key.Delete, KeyModifiers.None);

        await Assert.That(function).IsEqualTo(0);
        await Assert.That(quiet).IsEqualTo(0);
    }

    /// <summary>Verifies that Shift+F10 opens the context menu of what has the keyboard, and chooses the item only when it has none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ShiftF10_OpensTheContextMenuBeforeChoosingTheItem()
    {
        using var window = new ShortcutWindow();
        _ = window.Add(Key.F10, KeyModifiers.Shift);
        var menu = new Menu();
        menu.Add(new MenuItem { Text = "Own" });
        window.Button.ContextMenu = menu;

        window.Focus(window.Button);
        var withMenu = window.Press(Key.F10, KeyModifiers.Shift);
        var opened = window.Driver.Host.IsMenuOpen;
        window.Driver.Host.CloseMenus();
        window.Focus(window.Field);
        var without = window.Press(Key.F10, KeyModifiers.Shift);

        await Assert.That(withMenu).IsEqualTo(0);
        await Assert.That(opened).IsTrue();
        await Assert.That(without).IsEqualTo(1);
        await Assert.That(window.Driver.Host.IsMenuOpen).IsFalse();
    }

    /// <summary>Verifies that an item on F10 is chosen in place of the menu bar opening, and F10 opens the bar when no item has it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task F10_ChoosesItsItemInsteadOfOpeningTheBar()
    {
        using var window = new ShortcutWindow();
        _ = window.Add(Key.F9, KeyModifiers.None);

        var opens = window.Press(Key.F10, KeyModifiers.None);
        var opened = window.Driver.Host.IsMenuOpen;
        window.Driver.Host.CloseMenus();
        _ = window.Add(Key.F10, KeyModifiers.None);
        var chooses = window.Press(Key.F10, KeyModifiers.None);

        await Assert.That(opens).IsEqualTo(0);
        await Assert.That(opened).IsTrue();
        await Assert.That(chooses).IsEqualTo(1);
        await Assert.That(window.Driver.Host.IsMenuOpen).IsFalse();
    }

    /// <summary>Verifies that an open menu or list keeps every key, so a function key chooses nothing while one is open.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OpenMenuOrList_KeepsTheKey()
    {
        using var window = new ShortcutWindow();
        _ = window.Add(Key.F5, KeyModifiers.None);
        window.Focus(window.Combo);
        _ = window.Driver.Key(Key.Space);
        var listOpen = window.Driver.Host.OpenList is not null;
        var inList = window.Press(Key.F5, KeyModifiers.None);
        _ = window.Driver.Key(Key.Escape);
        _ = ElementMenus.OpenFirst(window.Driver.Host);
        var inMenu = window.Press(Key.F5, KeyModifiers.None);

        await Assert.That(listOpen).IsTrue();
        await Assert.That(inList).IsEqualTo(0);
        await Assert.That(inMenu).IsEqualTo(0);
    }

    /// <summary>Verifies that a shortcut field records a function key, even one an item has, instead of the item being chosen.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ShortcutField_RecordsTheFunctionKey()
    {
        using var window = new ShortcutWindow();
        _ = window.Add(Key.F5, KeyModifiers.None);
        window.Focus(window.Recorder);

        var chosen = window.Press(Key.F5, KeyModifiers.None);

        await Assert.That(chosen).IsEqualTo(0);
        await Assert.That(window.Recorder.Shortcut.Key).IsEqualTo(Key.F5);
    }

    /// <summary>Verifies that a disabled shortcut field does not take a function key from the item.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DisabledShortcutField_DoesNotTakeTheKey()
    {
        using var window = new ShortcutWindow();
        _ = window.Add(Key.F5, KeyModifiers.None);
        window.Focus(window.Recorder);
        window.Recorder.IsEnabled = false;

        var chosen = window.Press(Key.F5, KeyModifiers.None);

        await Assert.That(chosen).IsEqualTo(1);
    }

    /// <summary>Verifies that Delete and Escape choose their items when nothing uses them, with or without Shift.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task QuietKey_ChoosesItsItemWhenNothingUsesIt()
    {
        var chosen = 0;
        var expected = 0;
        foreach (var held in new[] { KeyModifiers.None, KeyModifiers.Shift })
        {
            foreach (var key in new[] { Key.Delete, Key.Escape, Key.Insert, Key.PageDown })
            {
                using var window = new ShortcutWindow();
                _ = window.Add(key, held);
                window.Focus(window.Button);
                chosen += window.Press(key, held);
                window.Focus(null);
                chosen += window.Press(key, held);
                expected += 1 + 1;
            }
        }

        await Assert.That(chosen).IsEqualTo(expected);
    }

    /// <summary>Verifies that a text field keeps Delete, and Backspace and the arrows, so an item with that key is not chosen.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TextField_KeepsTheKeysItEditsWith()
    {
        using var window = new ShortcutWindow();
        _ = window.Add(Key.Delete, KeyModifiers.None);
        _ = window.Add(Key.Back, KeyModifiers.None);
        _ = window.Add(Key.Left, KeyModifiers.None);
        _ = window.Add(Key.Home, KeyModifiers.None);
        window.Focus(window.Field);
        window.Field.MoveCaret(1, false);

        var chosen = window.Press(Key.Left, KeyModifiers.None) + window.Press(Key.Delete, KeyModifiers.None) + window.Press(Key.Back, KeyModifiers.None) + window.Press(Key.Home, KeyModifiers.None);

        await Assert.That(chosen).IsEqualTo(0);
        await Assert.That(window.Field.Text).IsEqualTo("bc");
    }

    /// <summary>Verifies that a key a text field does not use goes on to its item: Up in a single line, Enter in a field without lines.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TextField_PassesOnTheKeysItDoesNotUse()
    {
        using var window = new ShortcutWindow();
        _ = window.Add(Key.Up, KeyModifiers.None);
        _ = window.Add(Key.Enter, KeyModifiers.None);
        _ = window.Add(Key.Escape, KeyModifiers.None);
        window.Focus(window.Field);

        var up = window.Press(Key.Up, KeyModifiers.None);
        var enter = window.Press(Key.Enter, KeyModifiers.None);
        var escape = window.Press(Key.Escape, KeyModifiers.None);
        window.Focus(window.Area);
        var multiline = window.Press(Key.Enter, KeyModifiers.None);
        window.Focus(window.Search);
        var searchEmpty = window.Press(Key.Escape, KeyModifiers.None);
        window.Search.Edit("find", 0);
        var searchFull = window.Press(Key.Escape, KeyModifiers.None);

        await Assert.That(up).IsEqualTo(1);
        await Assert.That(enter).IsEqualTo(1);
        await Assert.That(escape).IsEqualTo(1);
        await Assert.That(multiline).IsEqualTo(0);
        await Assert.That(searchEmpty).IsEqualTo(1);
        await Assert.That(searchFull).IsEqualTo(0);
        await Assert.That(window.Search.Text).IsEmpty();
    }

    /// <summary>Verifies that a default button takes Enter before an item does.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DefaultButton_TakesEnterBeforeTheItem()
    {
        using var window = new ShortcutWindow();
        _ = window.Add(Key.Enter, KeyModifiers.None);
        window.Button.IsDefault = true;

        var chosen = window.Press(Key.Enter, KeyModifiers.None);

        await Assert.That(chosen).IsEqualTo(0);
    }

    /// <summary>Verifies that a popup keeps Escape, and a key it does not use chooses its item.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Popup_KeepsEscape()
    {
        using var window = new ShortcutWindow();
        _ = window.Add(Key.Escape, KeyModifiers.None);
        _ = window.Add(Key.Delete, KeyModifiers.None);
        window.Driver.Host.OpenPopup(new Label { Text = "Popup" });
        var open = window.Driver.Host.Popup is not null;

        var escape = window.Press(Key.Escape, KeyModifiers.None);
        var closed = window.Driver.Host.Popup is null;
        window.Driver.Host.OpenPopup(new Label { Text = "Popup" });
        var delete = window.Press(Key.Delete, KeyModifiers.None);

        await Assert.That(open).IsTrue();
        await Assert.That(escape).IsEqualTo(0);
        await Assert.That(closed).IsTrue();
        await Assert.That(delete).IsEqualTo(1);
    }

    /// <summary>Verifies that a dialog keeps Escape, and a key it does not use chooses its item.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dialog_KeepsEscape()
    {
        using var window = new ShortcutWindow();
        _ = window.Add(Key.Escape, KeyModifiers.None);
        _ = window.Add(Key.Delete, KeyModifiers.None);
        var dialog = new Dialog { Title = "Rename" };
        dialog.Add(new Label { Text = "Name" });
        window.Driver.Host.ShowDialog(dialog);
        window.Driver.Layout();

        var delete = window.Press(Key.Delete, KeyModifiers.None);
        var escape = window.Press(Key.Escape, KeyModifiers.None);

        await Assert.That(delete).IsEqualTo(1);
        await Assert.That(escape).IsEqualTo(0);
        await Assert.That(window.Driver.Host.Dialog).IsNull();
    }

    /// <summary>Verifies that no key that writes a character, or that moves the keyboard, chooses an item without Control or Alt.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TypingKey_ChoosesNothing()
    {
        var chosen = 0;
        foreach (var key in TypingKeys)
        {
            foreach (var held in new[] { KeyModifiers.None, KeyModifiers.Shift })
            {
                using var window = new ShortcutWindow();
                _ = window.Add(key, held);
                foreach (var focus in Focuses(window))
                {
                    window.Focus(focus);
                    chosen += window.Press(key, held);
                }
            }
        }

        await Assert.That(chosen).IsEqualTo(0);
    }

    /// <summary>Verifies that a quiet key with Control or Alt chooses its item as it did before, and with the menu bar's own keys nothing changes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ChordKey_StillChoosesItsItem()
    {
        var chosen = 0;
        var expected = 0;
        foreach (var held in new[] { KeyModifiers.Control, KeyModifiers.Alt, KeyModifiers.Control | KeyModifiers.Shift })
        {
            foreach (var key in QuietKeys.Concat(FunctionKeys))
            {
                using var window = new ShortcutWindow();
                _ = window.Add(key, held);
                window.Focus(window.Button);
                chosen += window.Press(key, held);
                expected++;
            }
        }

        await Assert.That(chosen).IsEqualTo(expected);
    }

    /// <summary>Verifies that a text field copies, cuts, pastes and selects all with its Control keys though items have the same shortcuts.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TextField_KeepsItsClipboardAndSelectionKeys()
    {
        using var window = new ShortcutWindow();
        foreach (var key in new[] { Key.A, Key.C, Key.X, Key.V })
        {
            _ = window.Add(key, KeyModifiers.Control);
        }

        window.Focus(window.Field);
        var selected = window.Press(Key.A, KeyModifiers.Control);
        var all = window.Field.SelectionLength;
        var copied = window.Press(Key.C, KeyModifiers.Control);
        var copy = window.Clipboard.Text;
        var cut = window.Press(Key.X, KeyModifiers.Control);
        var empty = window.Field.Text;
        window.Clipboard.Text = "pasted";
        var pasted = window.Press(Key.V, KeyModifiers.Control);

        await Assert.That(selected + copied + cut + pasted).IsEqualTo(0);
        await Assert.That(all).IsEqualTo("abc".Length);
        await Assert.That(copy).IsEqualTo("abc");
        await Assert.That(empty).IsEmpty();
        await Assert.That(window.Field.Text).IsEqualTo("pasted");
        await Assert.That(window.Driver.Host.FocusVisible).IsTrue();
    }

    /// <summary>Verifies that a text input moves and deletes by word with Control though items have those shortcuts, and number boxes edit the same way.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TextInput_KeepsItsWordKeys()
    {
        using var window = new ShortcutWindow();
        foreach (var key in new[] { Key.Left, Key.Right, Key.Home, Key.End, Key.Delete, Key.Back })
        {
            _ = window.Add(key, KeyModifiers.Control);
            _ = window.Add(key, KeyModifiers.Control | KeyModifiers.Shift);
        }

        window.Field.Text = Phrase;
        window.Focus(window.Field);
        window.Field.MoveCaret(window.Field.Text.Length, false);
        var back =window.Press(Key.Left, KeyModifiers.Control);
        var caretBack = window.Field.Caret;
        var forward = window.Press(Key.Right, KeyModifiers.Control);
        var caretForward = window.Field.Caret;
        var extended = window.Press(Key.Left, KeyModifiers.Control | KeyModifiers.Shift);
        var extent = window.Field.SelectionLength;
        var deleted = window.Press(Key.Delete, KeyModifiers.Control);
        window.Focus(window.Number);
        window.Number.Editor.Select(0, window.Number.Editor.Text.Length);
        var number = window.Press(Key.A, KeyModifiers.Control) + window.Press(Key.Back, KeyModifiers.Control);

        await Assert.That(back + forward + extended + deleted + number).IsEqualTo(0);
        await Assert.That(caretBack).IsEqualTo("one ".Length);
        await Assert.That(caretForward).IsEqualTo(Phrase.Length);
        await Assert.That(extent).IsEqualTo("two".Length);
    }

    /// <summary>Verifies that a text input does not keep the shortcuts it has no use for: Control with S, Z and Y, and Control with Up in one line.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TextInput_PassesOnTheShortcutsItDoesNotEditWith()
    {
        using var window = new ShortcutWindow();
        foreach (var key in new[] { Key.S, Key.Z, Key.Y, Key.F, Key.Up, Key.PageDown, Key.Enter })
        {
            _ = window.Add(key, KeyModifiers.Control);
        }

        var chosen = 0;
        var expected = 0;
        foreach (var focus in new IElement[] { window.Field, window.Area, window.Number })
        {
            window.Focus(focus);
            foreach (var key in new[] { Key.S, Key.Z, Key.Y, Key.F, Key.PageDown, Key.Enter })
            {
                chosen += window.Press(key, KeyModifiers.Control);
                expected++;
            }
        }

        window.Focus(window.Field);
        var single = window.Press(Key.Up, KeyModifiers.Control);
        window.Focus(window.Area);
        window.Area.MoveCaret(window.Area.Text.Length, false);
        var lines = window.Press(Key.Up, KeyModifiers.Control);

        await Assert.That(chosen).IsEqualTo(expected);
        await Assert.That(single).IsEqualTo(1);
        await Assert.That(lines).IsEqualTo(0);
    }

    /// <summary>Verifies that Control with Shift and a letter, and Alt with a key, are not editing keys, so an item with them is chosen.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TextInput_PassesOnShiftedLettersAndAltKeys()
    {
        using var window = new ShortcutWindow();
        _ = window.Add(Key.C, KeyModifiers.Control | KeyModifiers.Shift);
        _ = window.Add(Key.Left, KeyModifiers.Alt);
        _ = window.Add(Key.Delete, KeyModifiers.Alt);
        window.Focus(window.Field);

        var letters = window.Press(Key.C, KeyModifiers.Control | KeyModifiers.Shift);
        var arrow = window.Press(Key.Left, KeyModifiers.Alt);
        var delete = window.Press(Key.Delete, KeyModifiers.Alt);

        await Assert.That(letters).IsEqualTo(1);
        await Assert.That(arrow).IsEqualTo(1);
        await Assert.That(delete).IsEqualTo(1);
    }

    /// <summary>Verifies that on macOS the Option key with an arrow moves by word in a field, and Control (Command) with it goes to an end.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MacOS_OptionArrowsStayWithTheField()
    {
        using var window = new ShortcutWindow(InputConventions.MacOS);
        _ = window.Add(Key.Left, KeyModifiers.Alt);
        _ = window.Add(Key.Left, KeyModifiers.Control);
        window.Field.Text = Phrase;
        window.Focus(window.Field);
        window.Field.MoveCaret(window.Field.Text.Length, false);

        var word = window.Press(Key.Left, KeyModifiers.Alt);
        var caretWord = window.Field.Caret;
        var toStart = window.Press(Key.Left, KeyModifiers.Control);

        await Assert.That(word).IsEqualTo(0);
        await Assert.That(caretWord).IsEqualTo("one ".Length);
        await Assert.That(toStart).IsEqualTo(0);
        await Assert.That(window.Field.Caret).IsEqualTo(0);
    }

    /// <summary>Verifies that a disabled text field does not keep editing keys, so an item has them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DisabledField_DoesNotKeepEditingKeys()
    {
        using var window = new ShortcutWindow();
        _ = window.Add(Key.C, KeyModifiers.Control);
        window.Focus(window.Field);
        window.Field.IsEnabled = false;

        var chosen = window.Press(Key.C, KeyModifiers.Control);

        await Assert.That(chosen).IsEqualTo(1);
    }

    /// <summary>Verifies that every key chooses its item as the rules say, by pressing each key with an item of its own.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EveryKey_ChoosesItsItemOnlyAsTheRulesSay()
    {
        var wrong = new List<Key>();
        foreach (var key in Enum.GetValues<Key>().Where(static key => key != Key.Other))
        {
            using var window = new ShortcutWindow();
            _ = window.Add(key, KeyModifiers.None);
            var chosen = window.Press(key, KeyModifiers.None) > 0;
            var expected = FunctionKeys.Contains(key) || QuietKeys.Contains(key);
            if (chosen != expected)
            {
                wrong.Add(key);
            }
        }

        await Assert.That(wrong).IsEmpty();
        await Assert.That(QuietKeys.Concat(FunctionKeys).Concat(TypingKeys).Distinct().Count()).IsEqualTo(Enum.GetValues<Key>().Length - 1);
    }

    /// <summary>Gets what the keyboard may be on in a window: nothing, or each control.</summary>
    /// <param name="window">The window.</param>
    /// <returns>The elements, with <see langword="null"/> for none.</returns>
    private static IEnumerable<IElement?> Focuses(ShortcutWindow window) =>
        [null, window.Field, window.Area, window.Search, window.Number, window.Button, window.Combo];
}
