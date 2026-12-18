// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Input;

namespace HyperPresentation.Controls.Tests;

/// <summary>The keys a menu item's shortcut may be, sorted by how a window treats them without a modifier.</summary>
internal static class ShortcutKeys
{
    /// <summary>Gets the function keys, which choose their item from anywhere in the window.</summary>
    internal static Key[] Function { get; } =
        [Key.F1, Key.F2, Key.F3, Key.F4, Key.F5, Key.F6, Key.F7, Key.F8, Key.F9, Key.F10, Key.F11, Key.F12];

    /// <summary>Gets the keys that write no character, which choose their item when nothing else used them.</summary>
    internal static Key[] Quiet { get; } =
    [
        Key.Left, Key.Right, Key.Up, Key.Down, Key.PageUp, Key.PageDown, Key.Home, Key.End, Key.Enter, Key.Escape, Key.Delete, Key.Back, Key.Menu, Key.Insert,
    ];

    /// <summary>Gets the keys that write a character, or move the keyboard, which never choose an item without Control or Alt.</summary>
    internal static Key[] Typing { get; } =
    [
        Key.Space, Key.Plus, Key.Minus, Key.A, Key.C, Key.F, Key.O, Key.S, Key.W, Key.V, Key.B, Key.E, Key.G, Key.I, Key.N, Key.P, Key.T, Key.Y, Key.Z,
        Key.Comma, Key.Period, Key.Digit0, Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9,
        Key.H, Key.M, Key.D, Key.X, Key.J, Key.K, Key.L, Key.Q, Key.R, Key.U, Key.Tab,
    ];

    /// <summary>Gets the keys a text input edits with when Control is held.</summary>
    internal static Key[] Editing { get; } =
        [Key.A, Key.C, Key.X, Key.V, Key.Left, Key.Right, Key.Up, Key.Down, Key.Home, Key.End, Key.Back, Key.Delete];
}
