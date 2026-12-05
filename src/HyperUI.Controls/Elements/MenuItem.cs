// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperUI.Controls.Declarative;
using HyperUI.Controls.Shapes;
using HyperUI.Core.Input;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperUI.Controls.Elements;

/// <summary>
/// One row of a menu, or a title of a <see cref="MenuBar"/>. Its children, more items and separators, are the menu it opens;
/// an item with none is an action, or an option when it is checkable.
/// </summary>
[DebuggerDisplay("MenuItem {Name}: {Text}")]
public sealed class MenuItem : Panel
{
    /// <summary>Signals each time the item is chosen.</summary>
    private readonly Signal<RxVoid> _clicked = new();

    /// <summary>Signals each change the user makes to a checkable item.</summary>
    private readonly Signal<bool> _checkedChanged = new();

    /// <summary>Initializes a new instance of the <see cref="MenuItem"/> class.</summary>
    public MenuItem()
        : base(Orientation.Vertical)
    {
    }

    /// <summary>Gets or sets the label.</summary>
    public string Text
    {
        get;
        set => SetPaint(ref field, value ?? string.Empty);
    } = string.Empty;

    /// <summary>Gets or sets the keys shown against the row's end, such as "Ctrl+S"; empty to write them from <see cref="ShortcutKey"/> the platform's way.</summary>
    public string Shortcut
    {
        get;
        set => SetPaint(ref field, value ?? string.Empty);
    } = string.Empty;

    /// <summary>Gets or sets the key that chooses the item from anywhere in the window, with <see cref="ShortcutModifiers"/>; <see cref="Key.Other"/> for none.</summary>
    public Key ShortcutKey { get; set; }

    /// <summary>Gets or sets the modifiers held with <see cref="ShortcutKey"/>. Control is Command on macOS.</summary>
    public KeyModifiers ShortcutModifiers { get; set; }

    /// <summary>Gets or sets a value indicating whether the item is an option that is on or off, which shows a tick when on.</summary>
    public bool IsCheckable
    {
        get;
        set => SetPaint(ref field, value);
    }

    /// <summary>Gets or sets a value indicating whether a checkable item is on. Setting it from code signals nothing.</summary>
    [UserChanges(nameof(CheckedChanged))]
    public bool IsChecked
    {
        get;
        set => SetPaint(ref field, value);
    }

    /// <summary>Gets or sets the glyph shown before the label when the item is not ticked, or <see cref="GlyphKind.None"/>.</summary>
    public GlyphKind Glyph
    {
        get;
        set => SetPaint(ref field, value);
    } = GlyphKind.None;

    /// <summary>
    /// Gets or sets the set of choices the item belongs to, or empty for none. Choosing an item of a set ticks it with a dot and clears
    /// the others of its menu in the same set, as radio buttons do.
    /// </summary>
    public string Group
    {
        get;
        set => SetPaint(ref field, value ?? string.Empty);
    } = string.Empty;

    /// <summary>Gets or sets a value indicating whether the item is a heading over the items after it, which is never chosen or reached by the keys.</summary>
    public bool IsHeading
    {
        get;
        set => SetPaint(ref field, value);
    }

    /// <summary>Gets a value indicating whether the item opens a menu of its own.</summary>
    public bool HasSubmenu => Children.Count > 0;

    /// <summary>Gets the times the item is chosen.</summary>
    public IObservable<RxVoid> Clicked => _clicked;

    /// <summary>Gets the changes the user makes to a checkable item.</summary>
    public IObservable<bool> CheckedChanged => _checkedChanged;

    /// <summary>Gets or sets the shortcut label written from the key, kept until the key or the platform's way of writing it changes.</summary>
    internal string WrittenShortcut { get; set; } = string.Empty;

    /// <summary>Gets or sets what <see cref="WrittenShortcut"/> was written for.</summary>
    internal ShortcutWritten WrittenFor { get; set; }

    /// <summary>Chooses the item as the user would: turns a checkable item over, and signals.</summary>
    public void Click()
    {
        if (!IsEnabled || HasSubmenu || IsHeading)
        {
            return;
        }

        if (Group.Length > 0)
        {
            ChooseInGroup();
        }
        else if (IsCheckable)
        {
            IsChecked = !IsChecked;
            _checkedChanged.OnNext(IsChecked);
        }

        _clicked.OnNext(RxVoid.Default);
    }

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing)
        {
            return;
        }

        _clicked.OnCompleted();
        _clicked.Dispose();
        _checkedChanged.OnCompleted();
        _checkedChanged.Dispose();
    }

    /// <summary>Ticks the item and clears the others of its set in its menu, signalling each change.</summary>
    private void ChooseInGroup()
    {
        if (Parent is Panel menu)
        {
            foreach (var other in menu.Children)
            {
                if (other is not MenuItem { IsChecked: true } item || item == this || item.Group != Group)
                {
                    continue;
                }

                item.IsChecked = false;
                item._checkedChanged.OnNext(false);
            }
        }

        if (IsChecked)
        {
            return;
        }

        IsChecked = true;
        _checkedChanged.OnNext(true);
    }
}
