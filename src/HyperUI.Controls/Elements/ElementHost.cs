// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperUI.Controls.Painting;
using HyperUI.Core.Layout;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperUI.Controls.Elements;

/// <summary>
/// Owns a tree of elements in a window: where it is drawn, what it is drawn with, and which element is under the pointer, held
/// down and has the keyboard. It signals once when the tree needs a new frame, however many properties change before the frame
/// is drawn, so the app can wake its render loop without polling.
/// </summary>
[DebuggerDisplay("ElementHost: {Viewport}")]
public sealed class ElementHost : IDisposable
{
    /// <summary>Signals that the tree needs a new frame.</summary>
    private readonly Signal<RxVoid> _invalidated = new();

    /// <summary>What the tree is drawn with.</summary>
    private ControlLook _look;

    /// <summary>The control the keyboard was on before the dialog opened.</summary>
    private Element? _returnFocus;

    /// <summary>The control the keyboard goes back to when the popup closes.</summary>
    private Element? _popupReturn;

    /// <summary>1 while a frame has been asked for and not drawn yet, else 0.</summary>
    private int _pending;

    /// <summary>Initializes a new instance of the <see cref="ElementHost"/> class.</summary>
    /// <param name="content">The top element.</param>
    /// <param name="look">What the tree is drawn with.</param>
    private ElementHost(Element content, ControlLook look)
    {
        Content = content;
        _look = look;
    }

    /// <summary>Gets the top element.</summary>
    public Element Content { get; }

    /// <summary>Gets or sets what the tree is drawn with; a new look, as after a scale or scheme change, lays the tree out again.</summary>
    public ControlLook Look
    {
        get => _look;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            _look = value;
            Invalidate(true);
        }
    }

    /// <summary>Gets the area the tree is laid out in.</summary>
    public LayoutRect Viewport { get; private set; }

    /// <summary>Gets a value indicating whether the tree must be laid out before it is drawn.</summary>
    public bool NeedsLayout { get; private set; } = true;

    /// <summary>Gets the element under the pointer.</summary>
    public Element? Hovered { get; internal set; }

    /// <summary>Gets the element held down by the pointer.</summary>
    public Element? Pressed { get; internal set; }

    /// <summary>Gets the element the keyboard is on.</summary>
    public Element? Focused { get; internal set; }

    /// <summary>Gets a value indicating whether the keyboard's place is shown, which it is once the keyboard has moved it.</summary>
    public bool FocusVisible { get; internal set; }

    /// <summary>Gets or sets the clipboard text fields copy to and paste from, or <see langword="null"/> for none.</summary>
    public ITextClipboard? Clipboard { get; set; }

    /// <summary>Gets the dialog shown over the window, or <see langword="null"/>.</summary>
    public Dialog? Dialog { get; private set; }

    /// <summary>Gets the element open over the window under the control that opened it, such as a date picker's calendar, or <see langword="null"/>.</summary>
    public Element? Popup { get; private set; }

    /// <summary>Gets the element input goes to: the open popup, else the open dialog, else the whole tree.</summary>
    public Element InputRoot => Popup ?? Dialog ?? Content;

    /// <summary>Gets a value indicating whether a menu is open.</summary>
    public bool IsMenuOpen => Menus.Count > 0;

    /// <summary>Gets the item the keyboard or pointer is on in the innermost open menu, which screen readers follow.</summary>
    public Element? MenuFocus => Menus.Count > 0 && Menus[^1] is { Highlight: >= 0 } open ? open.Source.Children[open.Highlight] : null;

    /// <summary>Gets the combo box whose list is open.</summary>
    public ComboBox? OpenList { get; internal set; }

    /// <summary>Gets or sets a value indicating whether the hovered element's tool tip is shown. The app sets it once the pointer has rested.</summary>
    public bool ToolTipShown
    {
        get;
        set
        {
            if (field == value)
            {
                return;
            }

            field = value;
            Invalidate(false);
        }
    }

    /// <summary>Gets the row of the open list the keyboard or pointer is on.</summary>
    public int ListHighlight { get; internal set; } = -1;

    /// <summary>Gets the signal that the tree needs a new frame. It fires once until the frame is drawn.</summary>
    public IObservable<RxVoid> Invalidated => _invalidated;

    /// <summary>Gets or sets the platform habits the controls follow: the word modifier, Command with the arrows, dialog button order and shortcut labels.</summary>
    public Conventions.InputConventions Conventions { get; set; } = Controls.Conventions.InputConventions.Current;

    /// <summary>Gets or sets where the tree reads today's date from, such as a calendar's ring on today.</summary>
    public TimeProvider Time { get; set; } = TimeProvider.System;

    /// <summary>Gets or sets the time the next frame shows, in seconds from any fixed start, which moving pictures follow.</summary>
    public double Clock { get; set; }

    /// <summary>Gets a value indicating whether the last frame drew something that moves, so the window should draw another.</summary>
    public bool IsAnimating { get; internal set; }

    /// <summary>Gets or sets the clip the painter has in force, or an empty box for none.</summary>
    internal LayoutRect Clip { get; set; }

    /// <summary>Gets or sets where the pointer last was, which the wheel scrolls under when no control is there.</summary>
    internal LayoutRect PointerAt { get; set; }

    /// <summary>Gets the menus open on the screen, the first opened first; a submenu follows the menu it opened from.</summary>
    internal List<OpenMenu> Menus { get; } = [];

    /// <summary>Gets or sets the menu bar the open menus were opened from, or <see langword="null"/> for a menu shown on its own.</summary>
    internal MenuBar? MenuBarOpen { get; set; }

    /// <summary>Gets or sets the published tree that screen readers follow, told of changes after each frame.</summary>
    internal ElementAccessibility? Reader { get; set; }

    /// <summary>Gets the walk focus moves reuse.</summary>
    internal FocusWalk Walk { get; } = new();

    /// <summary>Makes a host for a tree of elements.</summary>
    /// <param name="content">The top element, which must not be in a panel or another host.</param>
    /// <param name="look">What the tree is drawn with.</param>
    /// <returns>The host.</returns>
    /// <exception cref="InvalidOperationException">The element is already in a panel or a tree.</exception>
    public static ElementHost Attach(Element content, ControlLook look)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(look);
        if (content.Parent is not null || content.Host is not null)
        {
            throw new InvalidOperationException("The element is already in a tree.");
        }

        var host = new ElementHost(content, look);
        content.Host = host;
        return host;
    }

    /// <summary>Lays the tree out in a new area.</summary>
    /// <param name="viewport">The area.</param>
    public void Resize(in LayoutRect viewport)
    {
        if (viewport == Viewport)
        {
            return;
        }

        Viewport = viewport;
        Invalidate(true);
    }

    /// <summary>Shows a dialog over the window and moves the keyboard to its first control. A dialog already shown is closed first.</summary>
    /// <param name="dialog">The dialog, which must not be in a panel or another tree.</param>
    /// <exception cref="InvalidOperationException">The dialog is already in a tree.</exception>
    public void ShowDialog(Dialog dialog)
    {
        ArgumentNullException.ThrowIfNull(dialog);
        if (dialog.Parent is not null || (dialog.Host is not null && dialog.Host != this))
        {
            throw new InvalidOperationException("The dialog is already in a tree.");
        }

        Dialog?.Close();
        ClosePopup();
        _returnFocus = Focused;
        Dialog = dialog;
        dialog.Host = this;
        OpenList = null;
        Hovered = null;
        Pressed = null;
        Invalidate(true);
        _ = ElementInput.MoveFocus(this, false);
    }

    /// <summary>Shows a menu with its top left corner at a point, moved in where it would cross the viewport's edge, as for a right click.</summary>
    /// <param name="menu">The menu, which must not be in a panel or another tree.</param>
    /// <param name="x">The point's x.</param>
    /// <param name="y">The point's y.</param>
    /// <exception cref="InvalidOperationException">The menu is already in a tree.</exception>
    public void ShowMenu(Menu menu, double x, double y)
    {
        ArgumentNullException.ThrowIfNull(menu);
        if (menu.Parent is not null || (menu.Host is not null && menu.Host != this))
        {
            throw new InvalidOperationException("The menu is already in a tree.");
        }

        CloseMenus();
        menu.Host = this;
        ElementMenus.Open(this, menu, x, y);
    }

    /// <summary>Closes every open menu.</summary>
    public void CloseMenus()
    {
        if (Menus.Count == 0)
        {
            return;
        }

        if (Menus[0].Source is Menu shown)
        {
            shown.Host = null;
        }

        Menus.Clear();
        MenuBarOpen = null;
        Invalidate(false);
    }

    /// <summary>Moves the keyboard to an element, showing where it is as keyboard moves do.</summary>
    /// <param name="element">The element, or <see langword="null"/> to take the keyboard off every element.</param>
    public void Focus(Element? element)
    {
        Focused = element;
        FocusVisible = element is not null;
        Invalidate(false);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        Content.Host = null;
        _invalidated.OnCompleted();
        _invalidated.Dispose();
    }

    /// <summary>Asks for a new frame, and new layout when <paramref name="layout"/> is set; signals only the first ask before a frame.</summary>
    /// <param name="layout">Whether elements can have moved.</param>
    internal void Invalidate(bool layout)
    {
        NeedsLayout |= layout;
        if (Interlocked.Exchange(ref _pending, 1) == 0)
        {
            _invalidated.OnNext(RxVoid.Default);
        }
    }

    /// <summary>Opens an element over the window under the control that owns it, and gives it the keyboard. A popup already open is closed first.</summary>
    /// <param name="popup">The element, whose parent is the control that opens it.</param>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    internal void OpenPopup(Element popup) => OpenPopup(popup, true);

    /// <summary>Opens an element over the window under the control that owns it. A popup already open is closed first.</summary>
    /// <param name="popup">The element, whose parent is the control that opens it.</param>
    /// <param name="takeKeyboard">Whether it takes the keyboard, as a calendar does; a suggestion list leaves it with its field.</param>
    internal void OpenPopup(Element popup, bool takeKeyboard)
    {
        if (Popup == popup)
        {
            return;
        }

        ClosePopup();
        _popupReturn = Focused;
        Popup = popup;
        Hovered = null;
        Pressed = null;
        Focused = takeKeyboard ? popup : Focused;
        Invalidate(true);
    }

    /// <summary>Closes the popup and gives the keyboard back to the control that opened it.</summary>
    internal void ClosePopup()
    {
        if (Popup is null)
        {
            return;
        }

        Popup = null;
        Hovered = null;
        Pressed = null;
        Focused = _popupReturn;
        _popupReturn = null;
        Invalidate(true);
    }

    /// <summary>Takes the dialog down and gives the keyboard back to the control it was on before.</summary>
    internal void CloseDialog()
    {
        if (Dialog is not { } dialog)
        {
            return;
        }

        dialog.Host = null;
        Dialog = null;
        OpenList = null;
        Hovered = null;
        Pressed = null;
        Focused = _returnFocus;
        _returnFocus = null;
        Invalidate(true);
    }

    /// <summary>Records that the tree was laid out.</summary>
    internal void LaidOut() => NeedsLayout = false;

    /// <summary>Records that a frame was drawn, so the next change signals again.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void Painted() => Volatile.Write(ref _pending, 0);
}
