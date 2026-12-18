// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks what a window tells the input method as the focus moves between controls.</summary>
public sealed class UiWindowTextInputTests
{
    /// <summary>The window width.</summary>
    private const int Width = 400;

    /// <summary>The window height.</summary>
    private const int Height = 600;

    /// <summary>The longest text a property types.</summary>
    private const int LongestText = 40;

    /// <summary>The text of the surrounding text tests.</summary>
    private const string Around = "abcdefg";

    /// <summary>Where the selection starts.</summary>
    private const int From = 2;

    /// <summary>How many characters are selected.</summary>
    private const int Picked = 3;

    /// <summary>A count past any text here.</summary>
    private const int Wild = 100;

    /// <summary>A control that takes text is switched on, moved as its caret moves, and switched off when the focus leaves it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Focus_SwitchesTheInputMethodPerControl()
    {
        var name = new TextField { Text = "ab" };
        var password = new TextField { Kind = TextFieldKind.Password };
        var button = new Button { Text = "Save" };
        using var window = new FakeWindow(Width, Height);
        using var ui = Open(window, name, password, button);

        Focus(ui, window, name);
        Focus(ui, window, name);
        var first = window.TextInputs.Single()!.Value;
        name.MoveCaret(0);
        Focus(ui, window, name);
        var moved = window.TextInputs[^1]!.Value;
        Focus(ui, window, password);
        Focus(ui, window, button);
        Focus(ui, window, button);

        await Assert.That(first.Purpose).IsEqualTo(TextContentPurpose.Normal);
        await Assert.That(first.Hints).IsEqualTo(TextContentHints.None);
        await Assert.That(Inside(name, first.Caret)).IsTrue();
        await Assert.That(moved.Caret.X).IsLessThan(first.Caret.X);
        await Assert.That(window.TextInputs.Count).IsEqualTo(1 + 1 + 1 + 1 + 1);
        await Assert.That(window.TextInputs[1 + 1]).IsNull();
        await Assert.That(window.TextInputs[1 + 1 + 1]!.Value.Purpose).IsEqualTo(TextContentPurpose.Password);
        await Assert.That(window.TextInputs[^1]).IsNull();
    }

    /// <summary>A window rebuilt on a new connection is told about the focused control again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Reconnected_TellsAgain()
    {
        var name = new TextField();
        using var window = new FakeWindow(Width, Height);
        using var ui = Open(window, name);
        Focus(ui, window, name);

        window.Raise(new(WindowEventKind.Reconnected, Width, Height, 0, 0));

        await Assert.That(window.TextInputs.Count).IsEqualTo(1 + 1);
        await Assert.That(window.TextInputs[1]).IsEqualTo(window.TextInputs[0]);
    }

    /// <summary>A number box asks for numbers, and its caret is inside it; a field that cannot be typed in asks for nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NumberBoxAndReadOnlyField()
    {
        var number = new NumberBox();
        var readOnly = new TextField { IsReadOnly = true };
        var disabled = new TextField { IsEnabled = false };
        using var window = new FakeWindow(Width, Height);
        using var ui = Open(window, number, readOnly, disabled);

        Focus(ui, window, readOnly);
        var read = window.TextInputs.Single()!.Value;
        Focus(ui, window, disabled);
        window.TextInputs.Clear();
        Focus(ui, window, number);

        await Assert.That(read.IsReadOnly).IsTrue();
        await Assert.That(read.SurroundingText).IsNull();
        await Assert.That(Inside(readOnly, read.Caret)).IsTrue();
        var told = window.TextInputs.Single()!.Value;
        await Assert.That(told.IsReadOnly).IsFalse();
        await Assert.That(told.Purpose).IsEqualTo(TextContentPurpose.Number);
        await Assert.That(Inside(number, told.Caret)).IsTrue();
    }

    /// <summary>A field's kind, purpose and characters decide the purpose the input method is told.</summary>
    /// <param name="kind">The kind of field.</param>
    /// <param name="purpose">The purpose set on it.</param>
    /// <param name="characters">The characters it takes.</param>
    /// <param name="expected">The purpose told.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(TextFieldKind.Password, TextContentPurpose.Pin, TextCharacterSet.Any, TextContentPurpose.Pin)]
    [Arguments(TextFieldKind.Password, TextContentPurpose.Normal, TextCharacterSet.Any, TextContentPurpose.Password)]
    [Arguments(TextFieldKind.Text, TextContentPurpose.Email, TextCharacterSet.Digits, TextContentPurpose.Email)]
    [Arguments(TextFieldKind.Text, TextContentPurpose.Normal, TextCharacterSet.Digits, TextContentPurpose.Digits)]
    [Arguments(TextFieldKind.Text, TextContentPurpose.Normal, TextCharacterSet.DecimalNumber, TextContentPurpose.Number)]
    [Arguments(TextFieldKind.Text, TextContentPurpose.Normal, TextCharacterSet.Any, TextContentPurpose.Normal)]
    public async Task Field_TellsItsPurpose(TextFieldKind kind, TextContentPurpose purpose, TextCharacterSet characters, TextContentPurpose expected)
    {
        var field = new TextField { Kind = kind, ContentPurpose = purpose, CharacterSet = characters };
        using var window = new FakeWindow(Width, Height);
        using var ui = Open(window, field);
        Focus(ui, window, field);

        await Assert.That(window.TextInputs[^1]!.Value.Purpose).IsEqualTo(expected);
    }

    /// <summary>Whatever a field is set to, what the input method is told keeps passwords hidden and unlearnt, and names a caret it can sit beside.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyField_IsDescribedSafely()
    {
        var field = new TextField();
        using var window = new FakeWindow(Width, Height);
        using var ui = Open(window, field);
        var checkedCases = 0;

        Gen.Select(
            Gen.Enum<TextFieldKind>(),
            Gen.Enum<TextContentPurpose>(),
            Gen.Int[0, (int)TextContentHints.Multiline],
            Gen.Select(Gen.Enum<TextCasing>(), Gen.Enum<TextCharacterSet>()),
            Gen.String[0, LongestText])
            .Sample(
                (kind, purpose, hints, rules, text) =>
                {
                    checkedCases++;
                    field.Kind = kind;
                    field.ContentPurpose = purpose;
                    field.ContentHints = (TextContentHints)hints;
                    field.Casing = rules.Item1;
                    field.CharacterSet = rules.Item2;
                    field.Text = text;
                    Focus(ui, window, field);
                    var told = ElementInputMethod.StateOf(ui.Host.Look, field)!.Value;
                    var secret = kind == TextFieldKind.Password || purpose is TextContentPurpose.Password or TextContentPurpose.Pin;
                    const TextContentHints Hidden = TextContentHints.HiddenText | TextContentHints.SensitiveData;
                    var hidden = !secret || (told.Hints & Hidden) == Hidden;
                    var password = kind != TextFieldKind.Password || told.Purpose is TextContentPurpose.Password or TextContentPurpose.Pin;
                    return hidden && password && (told.Hints & field.ContentHints) == field.ContentHints && told.Caret is { Width: > 0, Height: > 0 };
                },
                iter: FuzzCounts.CostlyIterations,
                threads: 1);

        await Assert.That(checkedCases).IsGreaterThan(0);
        await Assert.That(ElementInputMethod.StateOf(ui.Host.Look, null)).IsNull();
    }

    /// <summary>The input method is told the text around the cursor, and its deletions and selections edit the field.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SurroundingText_IsToldAndEdited()
    {
        var field = new TextField { Text = Around };
        using var window = new FakeWindow(Width, Height);
        using var ui = Open(window, field);
        Focus(ui, window, field);
        field.Select(From, Picked);
        window.Raise(new(WindowEventKind.Exposed, 0, 0, 0, 0));
        var told = window.TextInputs[^1]!.Value;

        window.Raise(new(WindowEventKind.SurroundingSelected, 0, From, 0, 0));
        var selected = field.SelectedText;
        field.MoveCaret(Picked);
        window.Raise(new(WindowEventKind.SurroundingDeleted, 1, 1, 0, 0));
        var deleted = field.Text;
        window.Raise(new(WindowEventKind.SurroundingDeleted, 0, 0, 0, 0));
        window.Raise(new(WindowEventKind.SurroundingDeleted, Wild, Wild, 0, 0));

        await Assert.That(told.SurroundingText).IsEqualTo(Around);
        await Assert.That(told.SurroundingCursor).IsEqualTo(From + Picked);
        await Assert.That(told.SurroundingAnchor).IsEqualTo(From);
        await Assert.That(selected).IsEqualTo(Around[..From]);
        await Assert.That(deleted).IsEqualTo(Around.Remove(Picked - 1, 1 + 1));
        await Assert.That(field.Text).IsEmpty();
    }

    /// <summary>A secret field\x27s text is never told, and no request edits it; neither does one for a read-only field or a button.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SecretText_IsNeverToldOrEdited()
    {
        var password = new TextField { Kind = TextFieldKind.Password, Text = Around };
        var sensitive = new TextField { ContentHints = TextContentHints.SensitiveData, Text = Around };
        var readOnly = new TextField { IsReadOnly = true, Text = Around };
        var button = new Button { Text = "Save" };
        using var window = new FakeWindow(Width, Height);
        using var ui = Open(window, password, sensitive, readOnly, button);
        foreach (var control in new IElement[] { password, sensitive, readOnly, button })
        {
            Focus(ui, window, control);
            window.Raise(new(WindowEventKind.SurroundingDeleted, Wild, Wild, 0, 0));
            window.Raise(new(WindowEventKind.SurroundingSelected, 0, From, 0, 0));
        }

        await Assert.That(window.TextInputs.TrueForAll(static told => told?.SurroundingText is null)).IsTrue();
        await Assert.That(string.Concat(password.Text, sensitive.Text, readOnly.Text)).IsEqualTo(string.Concat(Around, Around, Around));
    }

    /// <summary>Whatever an input method asks, a field\x27s text only shrinks by deletion, and no half of a surrogate pair is left.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRequest_LeavesWholeText()
    {
        var field = new TextField();
        using var window = new FakeWindow(Width, Height);
        using var ui = Open(window, field);
        Focus(ui, window, field);
        var checkedCases = 0;

        Gen.Select(
            Gen.OneOf(Gen.Const("a"), Gen.Const("\U0001F600")).Array[0, LongestText >> 1].Select(string.Concat),
            Gen.Int[0, LongestText],
            Gen.Select(Gen.Int[-Wild, Wild], Gen.Int[-Wild, Wild]),
            Gen.Bool)
            .Sample(
                (text, caret, request, delete) =>
                {
                    checkedCases++;
                    field.Text = text;
                    field.MoveCaret(caret);
                    var kind = delete ? WindowEventKind.SurroundingDeleted : WindowEventKind.SurroundingSelected;
                    window.Raise(new(kind, request.Item1, request.Item2, 0, 0));
                    var whole = field.Text.EnumerateRunes().All(static rune => rune != System.Text.Rune.ReplacementChar);
                    return whole && field.Text.Length <= text.Length && (delete || field.Text == text);
                },
                iter: FuzzCounts.CostlyIterations,
                threads: 1);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Attaches a window showing the controls in a column.</summary>
    /// <param name="window">The window.</param>
    /// <param name="controls">The controls.</param>
    /// <returns>The window host.</returns>
    private static UiWindow Open(FakeWindow window, params ReadOnlySpan<IElement> controls)
    {
        var column = new Column();
        foreach (var control in controls)
        {
            column.Add(control);
        }

        return UiWindow.Attach(window, column, new("Input", 0, 0));
    }

    /// <summary>Gives a control the focus and draws.</summary>
    /// <param name="ui">The window host.</param>
    /// <param name="window">The window.</param>
    /// <param name="control">The control.</param>
    private static void Focus(UiWindow ui, FakeWindow window, IElement control)
    {
        ui.Host.Focus(control);
        window.Raise(new(WindowEventKind.Exposed, 0, 0, 0, 0));
    }

    /// <summary>Tells whether a caret starts within a control.</summary>
    /// <param name="control">The control.</param>
    /// <param name="caret">The caret.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    private static bool Inside(IElement control, in TextInputArea caret) => control.Bounds.Contains(caret.X, caret.Y);
}
