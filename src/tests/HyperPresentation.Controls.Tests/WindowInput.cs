// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Layout;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Tests;

/// <summary>Opens windows on elements and sends them the input a user would.</summary>
internal static class WindowInput
{
    /// <summary>Opens a window on one element in a column and draws it.</summary>
    /// <param name="window">The window.</param>
    /// <param name="element">The element.</param>
    /// <returns>The running window.</returns>
    internal static UiWindow Open(FakeWindow window, IElement element)
    {
        var column = new Column();
        column.Add(element);
        var ui = UiWindow.Attach(window, column, new(nameof(WindowInput), 0, 0));
        Draw(window);
        return ui;
    }

    /// <summary>Asks the window to draw.</summary>
    /// <param name="window">The window.</param>
    internal static void Draw(FakeWindow window) => window.Raise(new(WindowEventKind.Exposed, 0, 0, 0, 0));

    /// <summary>Clicks the middle of a box.</summary>
    /// <param name="window">The window.</param>
    /// <param name="bounds">The box.</param>
    internal static void Click(FakeWindow window, in LayoutRect bounds) =>
        Click(window, (int)(bounds.X + (bounds.Width / (1 + 1))), (int)(bounds.Y + (bounds.Height / (1 + 1))));

    /// <summary>Clicks a point with the left button.</summary>
    /// <param name="window">The window.</param>
    /// <param name="x">The x position.</param>
    /// <param name="y">The y position.</param>
    internal static void Click(FakeWindow window, int x, int y)
    {
        window.Raise(new(WindowEventKind.PointerDown, x, y, (uint)PointerButtons.Left, 0));
        window.Raise(new(WindowEventKind.PointerUp, x, y, (uint)PointerButtons.Left, 0));
    }

    /// <summary>Presses a key with no modifiers held.</summary>
    /// <param name="window">The window.</param>
    /// <param name="key">The key.</param>
    internal static void Press(FakeWindow window, Key key) => Press(window, key, KeyModifiers.None);

    /// <summary>Presses a key with modifiers held.</summary>
    /// <param name="window">The window.</param>
    /// <param name="key">The key.</param>
    /// <param name="held">The modifiers held.</param>
    internal static void Press(FakeWindow window, Key key, KeyModifiers held) =>
        window.Raise(new(WindowEventKind.KeyDown, 0, 0, (uint)key, (uint)held));

    /// <summary>Types text one character at a time.</summary>
    /// <param name="window">The window.</param>
    /// <param name="text">The text.</param>
    internal static void Type(FakeWindow window, string text)
    {
        foreach (var character in text)
        {
            window.Raise(new(WindowEventKind.TextInput, 0, 0, character, 0));
        }
    }
}
