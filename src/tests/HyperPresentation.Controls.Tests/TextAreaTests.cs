// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks multi-line text fields: line breaks, wrapping, moving between lines and the wheel.</summary>
public sealed class TextAreaTests
{
    /// <summary>The viewport's width.</summary>
    private const int Width = 640;

    /// <summary>The viewport's height.</summary>
    private const int Height = 400;

    /// <summary>A narrow field's width, so long text wraps.</summary>
    private const double Narrow = 160;

    /// <summary>The lines of a field that scrolls.</summary>
    private const int ManyLines = 30;

    /// <summary>Verifies that Enter starts a line and the arrows move between lines, keeping their place across.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Keys_BreakAndMoveBetweenLines()
    {
        using var window = new FakeWindow(Width, Height);
        var area = new TextField { Kind = TextFieldKind.MultiLine };
        using var ui = Open(window, area);
        ui.Host.Focus(area);

        Type(window, "first");
        Press(window, Key.Enter, KeyModifiers.None);
        Type(window, "second");
        Press(window, Key.Home, KeyModifiers.None);
        var lineStart = area.Caret;
        Press(window, Key.Up, KeyModifiers.None);
        var up = area.Caret;
        Press(window, Key.End, KeyModifiers.None);
        var end = area.Caret;
        Press(window, Key.Down, KeyModifiers.Shift);

        await Assert.That(area.Text).IsEqualTo("first\nsecond");
        await Assert.That(lineStart).IsEqualTo("first\n".Length);
        await Assert.That(up).IsEqualTo(0);
        await Assert.That(end).IsEqualTo("first".Length);
        await Assert.That(area.SelectedText).StartsWith("\nsec");
    }

    /// <summary>Verifies that Enter in a multi-line field is its own and does not press the window's default button.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Enter_DoesNotPressDefault()
    {
        using var window = new FakeWindow(Width, Height);
        var column = new Column();
        var area = new TextField { Kind = TextFieldKind.MultiLine };
        var ok = new Button { Text = "OK", IsDefault = true };
        column.Add(area);
        column.Add(ok);
        using var ui = Open(window, column);
        var pressed = 0;
        using var watch = ok.Clicked.SubscribeSafe(_ => pressed++);
        ui.Host.Focus(area);

        Press(window, Key.Enter, KeyModifiers.None);

        await Assert.That(pressed).IsEqualTo(0);
        await Assert.That(area.Text).IsEqualTo("\n");
    }

    /// <summary>Verifies that long text wraps after spaces to the field's width, and every line fits.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Wrap_BreaksAfterSpaces()
    {
        using var window = new FakeWindow(Width, Height);
        var area = new TextField { Kind = TextFieldKind.MultiLine, Width = Narrow, Text = "calm colours help people read for longer without strain" };
        using var ui = Open(window, area);
        var look = ui.Host.Look;
        var lines = ElementTextArea.Lines(look, area);
        var room = ElementTextArea.Area(look, area.Bounds).Width;
        var widest = 0.0;
        for (var i = 0; i < lines.Count; i++)
        {
            widest = Math.Max(widest, look.Text.Measure(lines.Texts[i].TrimEnd(), look.Body));
        }

        await Assert.That(lines.Count).IsGreaterThan(1);
        await Assert.That(widest).IsLessThanOrEqualTo(room);
        await Assert.That(string.Concat(lines.Texts)).IsEqualTo(area.Text);
        await Assert.That(lines.Texts[0][^1]).IsEqualTo(' ');
    }

    /// <summary>Verifies that pasting keeps line breaks in a multi-line field and turns them to spaces in a single-line one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Paste_KeepsBreaksOnlyInMultiLine()
    {
        var area = new TextField { Kind = TextFieldKind.MultiLine };
        var field = new TextField();

        ElementTextInput.Paste(area, "one\r\ntwo\rthree");
        ElementTextInput.Paste(field, "one\r\ntwo");

        await Assert.That(area.Text).IsEqualTo("one\ntwo\nthree");
        await Assert.That(field.Text).IsEqualTo("one two");
    }

    /// <summary>Verifies that a click puts the caret on the line under it, and the wheel scrolls a long text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Pointer_PlacesCaretAndScrolls()
    {
        using var window = new FakeWindow(Width, Height);
        var area = new TextField { Kind = TextFieldKind.MultiLine, Text = string.Join('\n', Enumerable.Repeat("line", ManyLines)) };
        using var ui = Open(window, area);
        var look = ui.Host.Look;
        var text = ElementTextArea.Area(look, area.Bounds);
        var line = look.Text.LineHeight(look.Body);

        Click(window, (int)text.X + 1, (int)(text.Y + line + (line * Painting.Ink.Half)));
        var clicked = area.Caret;
        window.Raise(new(WindowEventKind.PointerMoved, (int)text.X + 1, (int)text.Y + 1, 0, 0));
        window.Raise(new(WindowEventKind.Scrolled, 0, -WindowEvent.ScrollNotch, 0, 0));
        Draw(window);

        await Assert.That(clicked).IsEqualTo("line\n".Length);
        await Assert.That(area.ScrollTop).IsGreaterThan(0);
    }

    /// <summary>Opens a window on one element in a column.</summary>
    /// <param name="window">The window.</param>
    /// <param name="element">The element.</param>
    /// <returns>The running window.</returns>
    private static Hosting.UiWindow Open(FakeWindow window, Element element)
    {
        var column = new Column();
        column.Add(element);
        var ui = Hosting.UiWindow.Attach(window, column, new("Text", 0, 0));
        Draw(window);
        return ui;
    }

    /// <summary>Asks the window to draw.</summary>
    /// <param name="window">The window.</param>
    private static void Draw(FakeWindow window) => window.Raise(new(WindowEventKind.Exposed, 0, 0, 0, 0));

    /// <summary>Clicks a point.</summary>
    /// <param name="window">The window.</param>
    /// <param name="x">The x.</param>
    /// <param name="y">The y.</param>
    private static void Click(FakeWindow window, int x, int y)
    {
        window.Raise(new(WindowEventKind.PointerDown, x, y, (uint)PointerButtons.Left, 0));
        window.Raise(new(WindowEventKind.PointerUp, x, y, (uint)PointerButtons.Left, 0));
    }

    /// <summary>Presses a key.</summary>
    /// <param name="window">The window.</param>
    /// <param name="key">The key.</param>
    /// <param name="held">The modifiers.</param>
    private static void Press(FakeWindow window, Key key, KeyModifiers held) =>
        window.Raise(new(WindowEventKind.KeyDown, 0, 0, (uint)key, (uint)held));

    /// <summary>Types text.</summary>
    /// <param name="window">The window.</param>
    /// <param name="text">The text.</param>
    private static void Type(FakeWindow window, string text)
    {
        foreach (var character in text)
        {
            window.Raise(new(WindowEventKind.TextInput, 0, 0, character, 0));
        }
    }
}
