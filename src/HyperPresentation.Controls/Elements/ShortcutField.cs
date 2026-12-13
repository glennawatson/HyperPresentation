// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Declarative;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// A field that records a keyboard shortcut, as a settings page for key bindings has. With the keyboard on it, the next key and the
/// modifiers held with it become the shortcut, even one a menu uses; Backspace or Delete alone clears it, and Tab, Escape and Enter
/// keep their usual meaning. It shows the shortcut as the platform writes shortcuts.
/// </summary>
[GeneratedElement(ElementShape.Plain)]
[DebuggerDisplay("ShortcutField {Name}: {Shortcut}")]
public sealed partial class ShortcutField
{
    /// <summary>The width of the field in average characters.</summary>
    internal const int Columns = 16;

    /// <summary>Signals each shortcut the user records.</summary>
    private readonly Signal<KeyChord> _shortcutChanged = new();

    /// <summary>Gets or sets the shortcut. Setting it from code signals nothing.</summary>
    [UserChanges(nameof(ShortcutChanged))]
    public KeyChord Shortcut
    {
        get;
        set => SetPaint(ref field, value);
    }

    /// <summary>Gets or sets what the shortcut does, for screen readers, such as "Save shortcut".</summary>
    [DisplayText]
    public string Text
    {
        get;
        set => SetPaint(ref field, value ?? string.Empty);
    } = string.Empty;

    /// <summary>Gets or sets the hint shown while there is no shortcut, such as "Press a shortcut".</summary>
    [DisplayText]
    public string Placeholder
    {
        get;
        set => SetPaint(ref field, value ?? string.Empty);
    } = string.Empty;

    /// <summary>Gets the shortcuts the user records, including an empty one when they clear it.</summary>
    public IObservable<KeyChord> ShortcutChanged => _shortcutChanged;

    /// <summary>Gets or sets the shortcut as last written, kept until the shortcut or the platform's way of writing changes.</summary>
    internal string Written { get; set; } = string.Empty;

    /// <summary>Gets or sets the shortcut and the way of writing <see cref="Written"/> was made for.</summary>
    internal ShortcutWritten WrittenFor { get; set; }

    /// <summary>Records a shortcut as the user would, and signals when it changed.</summary>
    /// <param name="shortcut">The shortcut; the default clears it.</param>
    public void Record(KeyChord shortcut)
    {
        if (!IsEnabled || shortcut == Shortcut)
        {
            return;
        }

        Shortcut = shortcut;
        _shortcutChanged.OnNext(shortcut);
    }

    /// <summary>Completes the element's change signals once it is disposed.</summary>
    private void Release()
    {
        _shortcutChanged.OnCompleted();
        _shortcutChanged.Dispose();
    }
}
