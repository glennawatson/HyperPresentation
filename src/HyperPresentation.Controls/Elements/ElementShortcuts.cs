// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Conventions;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Elements;

/// <summary>Measures, draws, drives and names a <see cref="ShortcutField"/>.</summary>
internal static class ElementShortcuts
{
    /// <summary>The modifiers a shortcut keeps.</summary>
    private const KeyModifiers Chord = KeyModifiers.Control | KeyModifiers.Shift | KeyModifiers.Alt | KeyModifiers.Meta;

    /// <summary>Measures a shortcut field.</summary>
    /// <param name="look">The look.</param>
    /// <returns>The size.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static ControlSize Measure(ControlLook look) => TextFieldPainter.Measure(look, ShortcutField.Columns);

    /// <summary>Draws a shortcut field: a text field holding the shortcut as the platform writes it, or the hint.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="host">The host.</param>
    /// <param name="element">The element.</param>
    /// <param name="state">Its state.</param>
    /// <returns><see langword="true"/> when it was a shortcut field.</returns>
    internal static bool Draw(IFramePass pass, ElementHost host, IElement element, ControlState state)
    {
        if (element is not ShortcutField field)
        {
            return false;
        }

        TextFieldPainter.Draw(pass, host.Look, field.Bounds, new(WrittenOf(host.Conventions, field), field.Placeholder, -1, 0, 0, 0), state);
        return true;
    }

    /// <summary>
    /// Records the key going down as the shortcut of the field the keyboard is on. Tab, Escape and Enter alone keep their meaning,
    /// Backspace or Delete alone clears the shortcut, and a key with no name records nothing.
    /// </summary>
    /// <param name="host">The host.</param>
    /// <param name="key">The key.</param>
    /// <param name="held">The modifiers held.</param>
    /// <returns><see langword="true"/> when the field used the key.</returns>
    internal static bool Record(ElementHost host, Key key, KeyModifiers held)
    {
        if (host.Focused is not ShortcutField { IsEnabled: true } field || key == Core.Input.Key.Other)
        {
            return false;
        }

        var modifiers = held & Chord;
        if (modifiers == KeyModifiers.None && key is Core.Input.Key.Tab or Core.Input.Key.Escape or Core.Input.Key.Enter)
        {
            return false;
        }

        var clears = modifiers == KeyModifiers.None && key is Core.Input.Key.Back or Core.Input.Key.Delete;
        field.Record(clears ? default : new(key, modifiers));
        return true;
    }

    /// <summary>Gets the shortcut a field holds as the platform writes it, written again only when the shortcut or the platform changes.</summary>
    /// <param name="conventions">The platform's conventions.</param>
    /// <param name="field">The field.</param>
    /// <returns>The written shortcut, or empty for none.</returns>
    internal static string WrittenOf(in InputConventions conventions, ShortcutField field)
    {
        var shortcut = field.Shortcut;
        if (shortcut.IsEmpty)
        {
            return string.Empty;
        }

        var wanted = new ShortcutWritten(shortcut.Key, shortcut.Modifiers, conventions.SymbolShortcuts);
        if (wanted != field.WrittenFor || field.Written.Length == 0)
        {
            field.WrittenFor = wanted;
            field.Written = ShortcutLabels.Label(conventions, shortcut.Key, shortcut.Modifiers);
        }

        return field.Written;
    }

    /// <summary>Gets the role of a shortcut field: an edit field.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The role, or <see langword="null"/> for another kind.</returns>
    internal static AccessibleRole? RoleOf(IElement element) => element is ShortcutField ? AccessibleRole.Edit : null;

    /// <summary>Gets the name a reader speaks for a shortcut field.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The name, or <see langword="null"/> for another kind.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static string? NameOf(IElement element) => (element as ShortcutField)?.Text;

    /// <summary>Gets the value a reader follows: the shortcut as the platform writes it.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The written shortcut, or <see langword="null"/> for another kind.</returns>
    internal static object? ValueOf(IElement element) =>
        element is ShortcutField field ? WrittenOf(ElementChanges.Owner(field)?.Conventions ?? InputConventions.FromEnvironment(), field) : null;

    /// <summary>Gets the states a reader hears: a shortcut field is edited from the keyboard.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The states.</returns>
    internal static AccessibleStates StatesOf(IElement element) => element is ShortcutField ? AccessibleStates.Editable : AccessibleStates.None;
}
