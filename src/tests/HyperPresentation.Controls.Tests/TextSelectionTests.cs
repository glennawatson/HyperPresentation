// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks selecting text in a field, and copying, cutting and pasting it through the window's clipboard.</summary>
public sealed class TextSelectionTests
{
    /// <summary>The window's width.</summary>
    private const int Width = 400;

    /// <summary>The window's height.</summary>
    private const int Height = 200;

    /// <summary>The field's starting text.</summary>
    private const string Start = "hello brave world";

    /// <summary>Verifies that Shift with the arrows and Control by word select, and typing replaces the selection.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ShiftArrows_SelectAndTypingReplaces()
    {
        using var window = new FakeWindow(Width, Height);
        var field = new TextField { Text = Start };
        using var ui = Open(window, field);

        Press(window, Key.Left, KeyModifiers.Shift | KeyModifiers.Control);
        var selected = field.SelectedText;
        Type(window, "moon");

        await Assert.That(selected).IsEqualTo("world");
        await Assert.That(field.Text).IsEqualTo("hello brave moon");
        await Assert.That(field.SelectionLength).IsEqualTo(0);
    }

    /// <summary>Verifies that select all and copy put the text on the clipboard, and cut takes it out of the field.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CopyAndCut_UseTheClipboard()
    {
        using var window = new FakeWindow(Width, Height);
        var field = new TextField { Text = Start };
        using var ui = Open(window, field);

        Press(window, Key.A, KeyModifiers.Control);
        Press(window, Key.C, KeyModifiers.Control);
        var copied = window.ClipboardText;
        Press(window, Key.Home, KeyModifiers.None);
        Press(window, Key.Right, KeyModifiers.Shift | KeyModifiers.Control);
        Press(window, Key.X, KeyModifiers.Control);

        await Assert.That(copied).IsEqualTo(Start);
        await Assert.That(window.ClipboardText).IsEqualTo("hello");
        await Assert.That(field.Text).IsEqualTo(" brave world");
    }

    /// <summary>Verifies that paste replaces the selection and turns line breaks into spaces.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Paste_ReplacesTheSelectionOnOneLine()
    {
        using var window = new FakeWindow(Width, Height);
        var field = new TextField { Text = Start };
        using var ui = Open(window, field);
        window.ClipboardText = "kind\r\nold";

        Press(window, Key.Left, KeyModifiers.Control);
        Press(window, Key.Left, KeyModifiers.Control);
        Press(window, Key.Right, KeyModifiers.Shift | KeyModifiers.Control);
        Press(window, Key.V, KeyModifiers.Control);

        await Assert.That(field.Text).IsEqualTo("hello kind old world");
    }

    /// <summary>Verifies that dragging across a field selects from where the press began, and Backspace deletes the selection.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Drag_SelectsAndBackspaceDeletes()
    {
        using var window = new FakeWindow(Width, Height);
        var field = new TextField { Text = Start };
        using var ui = Open(window, field);
        var y = (int)(field.Bounds.Y + (field.Bounds.Height / (1 + 1)));
        var left = (int)field.Bounds.X + 1;
        var right = (int)field.Bounds.Right - 1;

        window.Raise(new(WindowEventKind.PointerDown, left, y, (uint)PointerButtons.Left, 0));
        window.Raise(new(WindowEventKind.PointerMoved, right, y, 0, 0));
        window.Raise(new(WindowEventKind.PointerUp, right, y, (uint)PointerButtons.Left, 0));
        var selected = field.SelectedText;
        Press(window, Key.Back, KeyModifiers.None);

        await Assert.That(selected).IsEqualTo(Start);
        await Assert.That(field.Text).IsEmpty();
    }

    /// <summary>Opens a window on a field, lays it out and puts the keyboard on the field.</summary>
    /// <param name="window">The window.</param>
    /// <param name="field">The field.</param>
    /// <returns>The running window.</returns>
    private static UiWindow Open(FakeWindow window, TextField field)
    {
        var column = new Column();
        column.Add(field);
        var ui = UiWindow.Attach(window, column, new("Text", 0, 0));

        // These tests move by word with Control, as Windows and Linux do; the conventions tests cover Option and Command on macOS.
        ui.Host.Conventions = Conventions.InputConventions.Windows;
        window.Raise(new(WindowEventKind.Exposed, 0, 0, 0, 0));
        ui.Host.Focus(field);
        return ui;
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
