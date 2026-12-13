// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using HyperPresentation.Controls.Conventions;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks how a text field is edited: typing, pasting, the clipboard shortcuts, caret moves, deletes and the field's own boxes.</summary>
public sealed class ElementTextInputTests
{
    /// <summary>Some words to move through.</summary>
    private const string Words = "calm  clear text";

    /// <summary>The word the clipboard tests copy.</summary>
    private const string Hello = "hello";

    /// <summary>Two characters.</summary>
    private const int Pair = 2;

    /// <summary>Three characters.</summary>
    private const int Triple = 3;

    /// <summary>Verifies that paste with no clipboard, or an empty one, is used but changes nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Paste_WithNothingToPaste_KeepsTheText()
    {
        var field = new TextField { Text = Hello };

        var none = ElementTextInput.Key(field, Key.V, KeyModifiers.Control, null, InputConventions.Gnome);
        var empty = ElementTextInput.Key(field, Key.V, KeyModifiers.Control, new MemoryClipboard(), InputConventions.Gnome);

        await Assert.That(none).IsTrue();
        await Assert.That(empty).IsTrue();
        await Assert.That(field.Text).IsEqualTo(Hello);
    }

    /// <summary>Verifies the arrows let go of a selection at its near end, Shift with an arrow extends it, and other keys are not used to move.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Arrows_LetGoOfOrExtendTheSelection()
    {
        var field = new TextField { Text = Words };
        var gnome = InputConventions.Gnome;

        field.Select(Pair, Triple);
        _ = ElementTextInput.Key(field, Key.Left, KeyModifiers.None, null, gnome);
        var leftEnd = field.Caret;
        field.Select(Pair, Triple);
        _ = ElementTextInput.Key(field, Key.Right, KeyModifiers.None, null, gnome);
        var rightEnd = field.Caret;
        field.Select(Pair, Triple);
        _ = ElementTextInput.Key(field, Key.Right, KeyModifiers.Shift, null, gnome);
        var extendedRight = field.SelectionLength;
        field.Select(Pair, Triple);
        _ = ElementTextInput.Key(field, Key.Left, KeyModifiers.Shift, null, gnome);
        var extendedLeft = field.SelectionLength;
        var other = ElementTextInput.Key(field, Key.F5, KeyModifiers.None, null, gnome);

        await Assert.That(leftEnd).IsEqualTo(Pair);
        await Assert.That(rightEnd).IsEqualTo(Pair + Triple);
        await Assert.That(extendedRight).IsEqualTo(Triple + 1);
        await Assert.That(extendedLeft).IsEqualTo(Triple - 1);
        await Assert.That(other).IsFalse();
    }

    /// <summary>Verifies that Command with a key other than an arrow keeps its meaning on macOS, and word moves cross spaces at either end of the text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Move_ByWord_CrossesSpacesAtTheEnds()
    {
        var field = new TextField { Text = "  " };
        field.MoveCaret(1, false);

        var home = ElementTextInput.Key(field, Key.Home, KeyModifiers.Control, null, InputConventions.MacOS);
        var after = ElementTextInput.Key(field, Key.Right, KeyModifiers.Control, null, InputConventions.Gnome);
        var end = field.Caret;
        var before = ElementTextInput.Key(field, Key.Left, KeyModifiers.Control, null, InputConventions.Gnome);

        await Assert.That(home).IsTrue();
        await Assert.That(after).IsTrue();
        await Assert.That(end).IsEqualTo(Pair);
        await Assert.That(before).IsTrue();
        await Assert.That(field.Caret).IsEqualTo(0);
    }

    /// <summary>Verifies that typed characters, pairs and pasted text are put at the caret, and line breaks become spaces in a one-line field.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task InsertAndPaste_PutTextAtTheCaret()
    {
        var field = new TextField();
        var area = new TextField { Kind = TextFieldKind.MultiLine };

        ElementTextInput.Insert(field, new('a'));
        ElementTextInput.Insert(field, new(0x1F600));
        ElementTextInput.Paste(field, "x\r\ny\rz\nw");
        ElementTextInput.Paste(field, string.Empty);
        ElementTextInput.Paste(field, null!);
        ElementTextInput.Paste(area, "one\r\ntwo\rthree");

        await Assert.That(field.Text).IsEqualTo("a\U0001F600x y z w");
        await Assert.That(area.Text).IsEqualTo("one\ntwo\nthree");
        await Assert.That(static () => ElementTextInput.Insert(null!, new('a'))).Throws<ArgumentNullException>();
        await Assert.That(static () => ElementTextInput.Paste(null!, "a")).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies the Control shortcuts: select all, copy, cut and paste, and that a password is never copied.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Shortcuts_SelectCopyCutAndPaste()
    {
        var clipboard = new MemoryClipboard();
        var field = new TextField { Text = Hello };
        var secret = new TextField { Kind = TextFieldKind.Password, Text = "secret" };

        _ = ElementTextInput.Key(field, Key.A, KeyModifiers.Control, clipboard);
        _ = ElementTextInput.Key(field, Key.C, KeyModifiers.Control, clipboard);
        var copied = clipboard.Text;
        _ = ElementTextInput.Key(field, Key.X, KeyModifiers.Control, clipboard);
        var cut = field.Text;
        _ = ElementTextInput.Key(field, Key.V, KeyModifiers.Control, clipboard);
        var pasted = field.Text;
        clipboard.Text = null;
        _ = ElementTextInput.Key(field, Key.V, KeyModifiers.Control, clipboard);
        _ = ElementTextInput.Key(field, Key.C, KeyModifiers.Control, null);
        _ = ElementTextInput.Key(field, Key.C, KeyModifiers.Control, clipboard);
        _ = ElementTextInput.Key(secret, Key.A, KeyModifiers.Control, clipboard);
        _ = ElementTextInput.Key(secret, Key.C, KeyModifiers.Control, clipboard);
        var other = ElementTextInput.Key(field, Key.B, KeyModifiers.Control, clipboard);

        await Assert.That(copied).IsEqualTo(Hello);
        await Assert.That(cut).IsEmpty();
        await Assert.That(pasted).IsEqualTo(Hello);
        await Assert.That(clipboard.Text).IsNull();
        await Assert.That(other).IsFalse();
    }

    /// <summary>Verifies the caret keys: arrows with and without a selection, by word, to the ends, extending, and Command on a Mac.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Move_FollowsTheKeysAndConventions()
    {
        var field = new TextField { Text = Words };
        var kde = InputConventions.Kde;
        var mac = InputConventions.MacOS;

        _ = ElementTextInput.Key(field, Key.Home, KeyModifiers.None, null, kde);
        _ = ElementTextInput.Key(field, Key.Right, KeyModifiers.Control, null, kde);
        var word = field.Caret;
        _ = ElementTextInput.Key(field, Key.Right, KeyModifiers.Control, null, kde);
        _ = ElementTextInput.Key(field, Key.Right, KeyModifiers.Control, null, kde);
        _ = ElementTextInput.Key(field, Key.Left, KeyModifiers.Control, null, kde);
        _ = ElementTextInput.Key(field, Key.Left, KeyModifiers.Shift, null, kde);
        var extended = field.SelectionLength;
        _ = ElementTextInput.Key(field, Key.Left, KeyModifiers.None, null, kde);
        _ = ElementTextInput.Key(field, Key.Right, KeyModifiers.Shift, null, kde);
        _ = ElementTextInput.Key(field, Key.Right, KeyModifiers.None, null, kde);
        _ = ElementTextInput.Key(field, Key.Left, KeyModifiers.Control, null, mac);
        var home = field.Caret;
        _ = ElementTextInput.Key(field, Key.Right, KeyModifiers.Control, null, mac);
        var end = field.Caret;
        _ = ElementTextInput.Key(field, Key.Left, KeyModifiers.Alt, null, mac);
        _ = ElementTextInput.Key(field, Key.End, KeyModifiers.None, null, kde);
        var other = ElementTextInput.Key(field, Key.A, KeyModifiers.None, null, kde);

        await Assert.That(word).IsEqualTo("calm".Length);
        await Assert.That(extended).IsEqualTo(1);
        await Assert.That(home).IsEqualTo(0);
        await Assert.That(end).IsEqualTo(Words.Length);
        await Assert.That(other).IsFalse();
    }

    /// <summary>Verifies that Backspace and Delete remove a character, a pair or a selection, and do nothing at the ends.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Delete_RemovesCharactersPairsAndSelections()
    {
        var field = new TextField { Text = "a\U0001F600b" };

        field.MoveCaret(field.Text.Length);
        _ = ElementTextInput.Key(field, Key.Back);
        _ = ElementTextInput.Key(field, Key.Back);
        var afterPair = field.Text;
        field.MoveCaret(0);
        _ = ElementTextInput.Key(field, Key.Back);
        _ = ElementTextInput.Key(field, Key.Delete);
        var afterDelete = field.Text;
        field.Edit("xyz", 0);
        field.Select(0, Pair);
        _ = ElementTextInput.Key(field, Key.Delete);
        field.Edit("end", Triple);
        _ = ElementTextInput.Key(field, Key.Delete);
        field.Edit("\U0001F600z", 0);
        _ = ElementTextInput.Key(field, Key.Delete);
        var afterPairDelete = field.Text;

        await Assert.That(afterPair).IsEqualTo("a");
        await Assert.That(afterDelete).IsEmpty();
        await Assert.That(afterPairDelete).IsEqualTo("z");
        await Assert.That(field.Text.Length).IsEqualTo(1);
    }

    /// <summary>Verifies that Enter adds a line in a multi-line field, Escape empties a search field, and neither does so elsewhere.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EnterAndEscape_DependOnTheKindOfField()
    {
        var area = new TextField { Kind = TextFieldKind.MultiLine, Text = "a" };
        var search = new TextField { Kind = TextFieldKind.Search, Text = "q" };
        var plain = new TextField { Text = "p" };
        area.MoveCaret(1);

        var enter = ElementTextInput.Key(area, Key.Enter);
        var escape = ElementTextInput.Key(search, Key.Escape);
        var plainEnter = ElementTextInput.Key(plain, Key.Enter);
        var plainEscape = ElementTextInput.Key(plain, Key.Escape);
        var emptySearch = ElementTextInput.Key(search, Key.Escape);

        await Assert.That(enter).IsTrue();
        await Assert.That(area.Text).IsEqualTo("a\n");
        await Assert.That(escape).IsTrue();
        await Assert.That(search.Text).IsEmpty();
        await Assert.That(plainEnter).IsFalse();
        await Assert.That(plainEscape).IsFalse();
        await Assert.That(emptySearch).IsFalse();
        await Assert.That(static () => ElementTextInput.Key(null!, Key.A)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies the boxes and states of a field with an error, a clear button and a read-only mark.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Boxes_AndStates_FollowTheField()
    {
        var plain = new TextField { Text = "x" };
        var invalid = new TextField { Text = "x", Error = "No", IsReadOnly = true };
        var search = new TextField { Kind = TextFieldKind.Search, Text = "q" };
        var column = new Column();
        column.Add(plain);
        column.Add(invalid);
        column.Add(search);
        using var driver = new ElementDriver(column);
        var look = driver.Host.Look;

        var plainBox = ElementTextInput.BoxOf(look, plain);
        var errorBox = ElementTextInput.BoxOf(look, invalid);
        var room = ElementTextInput.EndRoom(look, search);
        var none = ElementTextInput.EndRoom(look, plain);
        var states = ElementTextInput.StateOf(invalid, default);
        var measure = ElementTextInput.Measure(look, invalid);

        await Assert.That(plainBox.Height).IsEqualTo(plain.Bounds.Height);
        await Assert.That(errorBox.Height).IsLessThan(invalid.Bounds.Height);
        await Assert.That(room).IsGreaterThan(0);
        await Assert.That(none).IsEqualTo(0);
        await Assert.That(states).IsNotEqualTo(default(Painting.ControlState));
        await Assert.That(measure.Height).IsGreaterThan(ElementTextInput.Measure(look, plain).Height);
        await Assert.That(static () => ElementTextInput.EndRoom(null!, new())).Throws<ArgumentNullException>();
        await Assert.That(static () => ElementTextInput.Measure(null!, new())).Throws<ArgumentNullException>();
        await Assert.That(static () => ElementTextInput.StateOf(null!, default)).Throws<ArgumentNullException>();
        await Assert.That(static () => ElementTextInput.BoxOf(null!, new())).Throws<ArgumentNullException>();
        await Assert.That(static () => ElementTextInput.ErrorHeight(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => ElementTextInput.ClearBounds(null!, new())).Throws<ArgumentNullException>();
        await Assert.That(new Rune('a').Value).IsEqualTo('a');
    }
}
