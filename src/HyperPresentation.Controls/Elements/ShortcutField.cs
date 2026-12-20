// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Shared;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// A field that records a keyboard shortcut, as a settings page for key bindings has. With the keyboard on it, the next key and the
/// modifiers held with it become the shortcut, even one a menu uses; Backspace or Delete alone clears it, and Tab, Escape and Enter
/// keep their usual meaning. It shows the shortcut as the platform writes shortcuts.
/// </summary>
[DebuggerDisplay("ShortcutField {Name}: {Shortcut}")]
public sealed partial class ShortcutField : IKeyboardElement, IGenerated
{
    /// <summary>The width of the field in average characters.</summary>
    /// <remarks>Internal: a public constant is copied into callers.</remarks>
    internal const int Columns = 16;

    /// <summary>Signals each shortcut the user records.</summary>
    private readonly Signal<KeyChord> _shortcutChanged = new();

    /// <summary>Signals each Escape that cancels a recording.</summary>
    private readonly Signal<RxVoid> _cancelled = new();

    /// <summary>Gets or sets the shortcut. Setting it from code signals nothing.</summary>
    public KeyChord Shortcut
    {
        get;
        set => SetPaint(ref field, value);
    }

    /// <summary>Gets or sets what the shortcut does, for screen readers, such as "Save shortcut".</summary>
    [System.ComponentModel.Localizable(true)]
    public string Text
    {
        get;
        set => SetPaint(ref field, value ?? string.Empty);
    } = string.Empty;

    /// <summary>Gets or sets the hint shown while there is no shortcut, such as "Press a shortcut".</summary>
    [System.ComponentModel.Localizable(true)]
    public string Placeholder
    {
        get;
        set => SetPaint(ref field, value ?? string.Empty);
    } = string.Empty;

    /// <summary>
    /// Gets or sets a value indicating whether Escape on its own cancels the recording instead of keeping its usual meaning: the field
    /// signals <see cref="Cancelled"/> and takes the key, so Escape does not also close a dialog. Off by default.
    /// </summary>
    public bool CancelsOnEscape
    {
        get;
        set => SetValue(ref field, value);
    }

    /// <summary>Gets the shortcuts the user records, including an empty one when they clear it.</summary>
    public IObservable<KeyChord> ShortcutChanged => _shortcutChanged;

    /// <summary>Gets the presses of Escape that cancel a recording; it signals only when <see cref="CancelsOnEscape"/> is on.</summary>
    public IObservable<RxVoid> Cancelled => _cancelled;

    /// <summary>Gets or sets the shortcut as last written, kept until the shortcut or the platform's way of writing changes.</summary>
    [System.ComponentModel.Browsable(false)]
    public string Written
    {
        get;
        set => field = value ?? string.Empty;
    } = string.Empty;

    /// <summary>Gets or sets the shortcut and the way of writing <see cref="Written"/> was made for.</summary>
    [System.ComponentModel.Browsable(false)]
    public ShortcutWritten WrittenFor { get; set; }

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

    /// <summary>Cancels a recording as the user would with Escape, and signals when the field cancels on Escape.</summary>
    /// <returns><see langword="true"/> when the field took the cancel.</returns>
    public bool Cancel()
    {
        if (!IsEnabled || !CancelsOnEscape)
        {
            return false;
        }

        _cancelled.OnNext(RxVoid.Default);
        return true;
    }

    /// <summary>Completes the element's change signals once it is disposed.</summary>
    private void Release()
    {
        _shortcutChanged.CompleteAndDispose();
        _cancelled.CompleteAndDispose();
    }
}
