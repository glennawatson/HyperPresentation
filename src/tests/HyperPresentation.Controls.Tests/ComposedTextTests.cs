// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks how text an input method is composing shows in text fields, to eyes and to screen readers.</summary>
public sealed class ComposedTextTests
{
    /// <summary>The window width.</summary>
    private const int Width = 400;

    /// <summary>The window height.</summary>
    private const int Height = 600;

    /// <summary>The longest text a property types.</summary>
    private const int LongestText = 24;

    /// <summary>A cursor past both ends of anything composed here.</summary>
    private const int WildCursor = 100;

    /// <summary>Where the fields' text is cut to leave a selection.</summary>
    private const int SelectedFrom = 2;

    /// <summary>How many characters are selected.</summary>
    private const int Selected = 3;

    /// <summary>The fields\x27 text.</summary>
    private const string Letters = "abcdefg";

    /// <summary>The text with the composition in the selection\x27s place.</summary>
    private const string Replaced = "abXYfg";

    /// <summary>A short composition.</summary>
    private const string Short = "XY";

    /// <summary>What completes the password.</summary>
    private const string Rest = "cret";

    /// <summary>A word composed.</summary>
    private const string Word = "hello";

    /// <summary>Composed text takes the selection's place, with the input method's cursor and highlight, and leaves the text alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Composition_ShowsInPlaceOfTheSelection()
    {
        var field = new TextField { Text = Letters };
        using var window = new FakeWindow(Width, Height);
        using var ui = Open(window, field);
        Focus(ui, window, field);
        field.Select(SelectedFrom, Selected);

        window.Compose(new(Short, 1, 1));
        var shown = Snapshot(field.Composed);
        window.Compose(new(Short, 0, Short.Length));
        var converting = Snapshot(field.Composed);
        window.Compose(new(Short, -1, -1));
        var hidden = Snapshot(field.Composed);
        window.Compose(new(string.Empty, -1, -1));

        await Assert.That(shown).IsEqualTo(new(Replaced, SelectedFrom + 1, SelectedFrom + 1, 0));
        await Assert.That(converting).IsEqualTo(new(Replaced, SelectedFrom + Short.Length, SelectedFrom, Short.Length));
        await Assert.That(hidden).IsEqualTo(new(Replaced, SelectedFrom + Short.Length, SelectedFrom, 0));
        await Assert.That(field.Composed.IsComposing).IsFalse();
        await Assert.That(field.Composed.Text).IsEqualTo(Letters);
        await Assert.That(field.Text).IsEqualTo(Letters);
    }

    /// <summary>A screen reader reads the composed text where it is, and is told as it changes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ScreenReader_ReadsTheCompositionInPlace()
    {
        var field = new TextField { Text = "ab" };
        using var window = new FakeWindow(Width, Height);
        using var ui = Open(window, field);
        using var reader = ElementAccessibility.Attach(ui.Host);
        var told = new List<AccessibleChange>();
        using var changes = reader.Changes.SubscribeSafe(told.Add);
        Focus(ui, window, field);
        reader.Sync();
        told.Clear();

        window.Compose(new("にほ", SelectedFrom, SelectedFrom));
        reader.Sync();
        var composing = told.Single(static change => change.Kind == AccessibleChangeKind.Text);
        await Assert.That(told.Count(static change => change.Kind == AccessibleChangeKind.Caret)).IsEqualTo(1);
        told.Clear();
        window.Compose(new(string.Empty, -1, -1));
        reader.Sync();

        await Assert.That(composing.Current!.Text!.Value).IsEqualTo("abにほ");
        await Assert.That(composing.Current!.Text!.CaretOffset).IsEqualTo("abにほ".Length);
        await Assert.That(told.Single(static change => change.Kind == AccessibleChangeKind.Text).Current!.Text!.Value).IsEqualTo("ab");
    }

    /// <summary>A password's composed text is drawn and read as dots: two different compositions look exactly the same.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Password_NeverShowsComposedText()
    {
        var field = new TextField { Kind = TextFieldKind.Password, Text = "s3" };
        using var window = new FakeWindow(Width, Height);
        using var ui = Open(window, field);
        Focus(ui, window, field);

        var first = Draw(window, new(Rest, Rest.Length, Rest.Length));
        var read = field.Composed.Text;
        var dots = string.Concat(Enumerable.Repeat("•", "s3cret".Length));
        var second = Draw(window, new(new string('W', Rest.Length), Rest.Length, Rest.Length));

        await Assert.That(read).IsEqualTo(dots);
        await Assert.That(second.AsSpan().SequenceEqual(first)).IsTrue();
    }

    /// <summary>Composed text is drawn, and told apart from typed text by its underline, in every kind of field.</summary>
    /// <param name="kind">The kind.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(TextFieldKind.Text)]
    [Arguments(TextFieldKind.Search)]
    [Arguments(TextFieldKind.MultiLine)]
    public async Task Composition_IsDrawnUnderlined(TextFieldKind kind)
    {
        var field = new TextField { Kind = kind };
        using var window = new FakeWindow(Width, Height);
        using var ui = Open(window, field);
        Focus(ui, window, field);

        var composed = Draw(window, new(Word, Word.Length, Word.Length));
        window.Compose(new(string.Empty, -1, -1));
        field.Text = Word;
        var typed = Draw(window, null);

        await Assert.That(composed.AsSpan().SequenceEqual(typed)).IsFalse();
    }

    /// <summary>A control character in composed text shows as a space, apart from the line breaks of a field with lines.</summary>
    /// <param name="kind">The kind of field.</param>
    /// <param name="shown">What the field shows.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(TextFieldKind.Text, "a b c")]
    [Arguments(TextFieldKind.MultiLine, "a\nb c")]
    public async Task Composition_HoldsNoControlCharacters(TextFieldKind kind, string shown)
    {
        var field = new TextField { Kind = kind };
        using var window = new FakeWindow(Width, Height);
        using var ui = Open(window, field);
        Focus(ui, window, field);

        window.Compose(new("a\nb\tc", 0, 0));

        await Assert.That(field.Composed.Text).IsEqualTo(shown);
    }

    /// <summary>A number box shows composed text in its editor, and the candidate window follows the composed cursor.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NumberBox_ComposesInItsEditor()
    {
        var number = new NumberBox();
        using var window = new FakeWindow(Width, Height);
        using var ui = Open(window, number);
        Focus(ui, window, number);
        var typed = number.Editor.Composed.Text;
        var before = window.TextInputs[^1]!.Value.Caret;
        var plain = Draw(window, null);

        var composed = Draw(window, new(Word, Word.Length, Word.Length));

        await Assert.That(number.Editor.Composed.Text.Length).IsEqualTo(typed.Length + Word.Length);
        await Assert.That(window.TextInputs[^1]!.Value.Caret.X).IsGreaterThan(before.X);
        await Assert.That(composed.AsSpan().SequenceEqual(plain)).IsFalse();
    }

    /// <summary>A composition ends when the focus leaves, and a field that cannot be typed in takes none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Composition_EndsWithFocusAndNeedsAnEditableField()
    {
        var name = new TextField();
        var readOnly = new TextField { IsReadOnly = true };
        var button = new Button { Text = "Save" };
        using var window = new FakeWindow(Width, Height);
        using var ui = Open(window, name, readOnly, button);
        Focus(ui, window, name);
        window.Compose(new(Short, 0, 0));

        Focus(ui, window, button);
        var left = name.Composed.IsComposing;
        window.Compose(new(Short, 0, 0));
        Focus(ui, window, readOnly);
        window.Compose(new(Short, 0, 0));
        var refused = readOnly.Composed.IsComposing;
        Focus(ui, window, name);
        window.Compose(new(Short, 0, 0));
        name.IsReadOnly = true;
        window.Raise(new(WindowEventKind.Exposed, 0, 0, 0, 0));

        await Assert.That(left).IsFalse();
        await Assert.That(refused).IsFalse();
        await Assert.That(name.Composed.IsComposing).IsFalse();
    }

    /// <summary>A click while composing lands in the field's own text, not the composed text.</summary>
    /// <param name="kind">The kind.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(TextFieldKind.Text)]
    [Arguments(TextFieldKind.MultiLine)]
    public async Task Click_WhileComposingStaysInTheText(TextFieldKind kind)
    {
        var field = new TextField { Kind = kind, Text = "ab" };
        using var window = new FakeWindow(Width, Height);
        using var ui = Open(window, field);
        Focus(ui, window, field);
        window.Compose(new("a long composition", 0, 0));
        window.Raise(new(WindowEventKind.Exposed, 0, 0, 0, 0));
        var x = (int)field.Bounds.Right - 1;
        var y = (int)field.Bounds.Y + (ui.Host.Look.Metrics.ControlHeight >> 1);

        window.Raise(new(WindowEventKind.PointerDown, x, y, (uint)PointerButtons.Left, 0));
        window.Raise(new(WindowEventKind.PointerUp, x, y, (uint)PointerButtons.Left, 0));

        await Assert.That(field.Caret).IsEqualTo(SelectedFrom);
    }

    /// <summary>Whatever an input method sends, the shown text is the field's text with that much added, and every place in it is in range.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyComposition_KeepsItsPlacesInRange()
    {
        var field = new TextField();
        using var window = new FakeWindow(Width, Height);
        using var ui = Open(window, field);
        Focus(ui, window, field);
        var checkedCases = 0;

        Gen.Select(
            Gen.Enum<TextFieldKind>(),
            Gen.String[0, LongestText],
            Gen.String[0, LongestText],
            Gen.Select(Gen.Int[-WildCursor, WildCursor], Gen.Int[-WildCursor, WildCursor]),
            Gen.Select(Gen.Int[0, LongestText], Gen.Int[0, LongestText]))
            .Sample(
                (kind, text, preedit, cursor, selection) =>
                {
                    checkedCases++;
                    field.Kind = kind;
                    field.Text = text;
                    field.Select(selection.Item1, selection.Item2);
                    window.Compose(new(preedit, cursor.Item1, cursor.Item2));
                    window.Raise(new(WindowEventKind.Exposed, 0, 0, 0, 0));
                    return InRange(field, preedit);
                },
                iter: FuzzCounts.CostlyIterations,
                threads: 1);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Checks the shown text and every place in it against the field.</summary>
    /// <param name="field">The field.</param>
    /// <param name="preedit">What was composed.</param>
    /// <returns><see langword="true"/> when all are consistent.</returns>
    private static bool InRange(TextField field, string preedit)
    {
        var shown = field.Composed;
        var length = shown.Text.Length;
        var sized = preedit.Length == 0 || length == field.Text.Length - field.SelectionLength + preedit.Length;
        var places = shown.Caret >= 0 && shown.Caret <= length && shown.SelectionStart >= 0 && shown.SelectionStart + shown.SelectionLength <= length;
        var back = Enumerable.Range(0, length + 1).All(i => shown.TextIndexOf(i) >= 0 && shown.TextIndexOf(i) <= field.Text.Length);
        return sized && places && back && (field.Kind != TextFieldKind.Password || shown.Text.All(static c => c == '•'));
    }

    /// <summary>Takes what a composed text shows.</summary>
    /// <param name="shown">The composed text.</param>
    /// <returns>Its values.</returns>
    private static Snapshotted Snapshot(ComposedText shown) => new(shown.Text, shown.Caret, shown.SelectionStart, shown.SelectionLength);

    /// <summary>Composes, if asked, draws and takes the frame.</summary>
    /// <param name="window">The window.</param>
    /// <param name="composition">The composition, if any.</param>
    /// <returns>The frame's pixels.</returns>
    private static byte[] Draw(FakeWindow window, TextComposition? composition)
    {
        if (composition is not null)
        {
            window.Compose(composition);
        }

        window.Raise(new(WindowEventKind.Exposed, 0, 0, 0, 0));
        return [.. window.Cpu.FramePixels];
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

    /// <summary>What a composed text shows.</summary>
    /// <param name="Text">The text.</param>
    /// <param name="Caret">The cursor.</param>
    /// <param name="Start">Where the highlight starts.</param>
    /// <param name="Length">How long the highlight is.</param>
    private sealed record Snapshotted(string Text, int Caret, int Start, int Length);
}
