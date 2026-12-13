// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Declarative;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Core.Input;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// One row of a menu, or a title of a <see cref="MenuBar"/>. Its children, more items and separators, are the menu it opens;
/// an item with none is an action, or an option when it is checkable.
/// </summary>
[GeneratedElement(ElementShape.Children, Orientation.Vertical)]
[DebuggerDisplay("MenuItem {Name}: {Text}")]
public sealed partial class MenuItem
{
    /// <summary>Signals each time the item is chosen.</summary>
    private readonly Signal<RxVoid> _clicked = new();

    /// <summary>Signals each item of the menu chosen, with the item.</summary>
    private readonly Signal<IElement> _itemClicked = new();

    /// <summary>Signals each change the user makes to a checkable item.</summary>
    private readonly Signal<bool> _checkedChanged = new();

    /// <summary>
    /// Gets or sets the label. An underscore before a character makes it the access key, shown underlined: in an open menu the
    /// key chooses the item, and with Alt it opens a menu bar's title. Two underscores write one.
    /// </summary>
    [DisplayText]
    public string Text
    {
        get;
        set
        {
            var text = value ?? string.Empty;
            if (SetPaint(ref field, text))
            {
                Access = AccessKeys.Read(text);
            }
        }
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

    /// <summary>Gets or sets the app-owned icon shown before the label when the item is not ticked, in place of <see cref="Glyph"/>.</summary>
    public IToolIcon? Icon
    {
        get;
        set => SetPaint(ref field, value);
    }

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

    /// <summary>
    /// Gets or sets a value indicating whether the item is drawn as a line between groups of items, which is never chosen or reached
    /// by the keys, as a Win32 separator item is. It lets a menu built from one kind of view model draw its separators.
    /// </summary>
    public bool IsSeparator
    {
        get;
        set => SetPaint(ref field, value);
    }

    /// <summary>Gets a value indicating whether the item opens a menu of its own.</summary>
    public bool HasSubmenu => Children.Count > 0;

    /// <summary>Gets the times the item is chosen.</summary>
    public IObservable<RxVoid> Clicked => _clicked;

    /// <summary>
    /// Gets the items of the item's menu as each is chosen, after the item's own <see cref="Clicked"/>. With <c>itemViews</c> a layout
    /// gets the view model the chosen item shows, so one command can answer a menu of documents or recent files.
    /// </summary>
    public IObservable<IElement> ItemClicked => _itemClicked;

    /// <summary>Gets the changes the user makes to a checkable item.</summary>
    public IObservable<bool> CheckedChanged => _checkedChanged;

    /// <summary>Gets the shortcut label written from the key, kept until the key or the platform's way of writing it changes.</summary>
    public string WrittenShortcut { get; internal set; } = string.Empty;

    /// <summary>Gets the label read for its access key: the text shown, where the key is in it, and the key.</summary>
    public AccessText Access { get; private set; } = AccessKeys.None;

    /// <summary>Gets what <see cref="WrittenShortcut"/> was written for.</summary>
    public ShortcutWritten WrittenFor { get; internal set; }

    /// <summary>Chooses the item as the user would: turns a checkable item over, and signals.</summary>
    public void Click()
    {
        if (!IsEnabled || HasSubmenu || IsHeading || IsSeparator)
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
        if (Parent is MenuItem menu)
        {
            menu._itemClicked.OnNext(this);
        }
    }

    /// <summary>Completes the element's change signals once it is disposed.</summary>
    private void Release()
    {
        _clicked.OnCompleted();
        _clicked.Dispose();
        _checkedChanged.OnCompleted();
        _checkedChanged.Dispose();
        _itemClicked.OnCompleted();
        _itemClicked.Dispose();
    }

    /// <summary>Ticks the item and clears the others of its set in its menu, signalling each change.</summary>
    private void ChooseInGroup()
    {
        if (Parent is IPanel menu)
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
