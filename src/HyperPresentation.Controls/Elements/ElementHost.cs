// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Layout;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Owns a tree of elements in a window: where it is drawn, what it is drawn with, and which element is under the pointer, held
/// down and has the keyboard. It signals once when the tree needs a new frame, however many properties change before the frame
/// is drawn, so the app can wake its render loop without polling.
/// </summary>
[DebuggerDisplay("ElementHost: {Viewport}")]
public sealed class ElementHost : IDisposable
{
    /// <summary>The least a toast stays, in milliseconds.</summary>
    private const int ToastShortest = 4000;

    /// <summary>The most a toast stays, in milliseconds.</summary>
    private const int ToastLongest = 12_000;

    /// <summary>The milliseconds a toast stays longer for each character.</summary>
    private const int ToastPerCharacter = 60;

    /// <summary>Signals that the tree needs a new frame.</summary>
    private readonly Signal<RxVoid> _invalidated = new();

    /// <summary>Signals each new title.</summary>
    private readonly Signal<string> _titleChanged = new();

    /// <summary>What the tree is drawn with.</summary>
    private ControlLook _look;

    /// <summary>The control the keyboard was on before the dialog opened.</summary>
    private IElement? _returnFocus;

    /// <summary>The control the keyboard goes back to when the popup closes.</summary>
    private IElement? _popupReturn;

    /// <summary>The Back row shared by replacement submenus.</summary>
    private MenuItem? _menuBack;

    /// <summary>1 while a frame has been asked for and not drawn yet, else 0.</summary>
    private int _pending;

    /// <summary>Whether the host has been disposed.</summary>
    private int _disposed;

    /// <summary>Initializes a new instance of the <see cref="ElementHost"/> class.</summary>
    /// <param name="content">The top element.</param>
    /// <param name="look">What the tree is drawn with.</param>
    private ElementHost(IElement content, ControlLook look)
    {
        Content = content;
        _look = look;
    }

    /// <summary>Gets the top element.</summary>
    public IElement Content { get; }

    /// <summary>Gets the toast shown over the bottom of the window, or <see langword="null"/>.</summary>
    public ToastNote? Toast { get; private set; }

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

    /// <summary>Gets or sets the logger the tree's controls report failures to; nothing is written unless one is given.</summary>
    public ILogger Logger
    {
        get;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            field = value;
        }
    } = NullLogger.Instance;

    /// <summary>Gets the area the tree is laid out in.</summary>
    public LayoutRect Viewport { get; private set; }

    /// <summary>Gets a value indicating whether the tree must be laid out before it is drawn.</summary>
    public bool NeedsLayout { get; private set; } = true;

    /// <summary>Gets the element under the pointer.</summary>
    public IElement? Hovered { get; internal set; }

    /// <summary>Gets the element held down by the pointer.</summary>
    public IElement? Pressed { get; internal set; }

    /// <summary>Gets the element the keyboard is on.</summary>
    public IElement? Focused { get; internal set; }

    /// <summary>Gets a value indicating whether the keyboard's place is shown, which it is once the keyboard has moved it.</summary>
    public bool FocusVisible { get; internal set; }

    /// <summary>Gets or sets the clipboard text fields copy to and paste from, or <see langword="null"/> for none.</summary>
    public ITextClipboard? Clipboard { get; set; }

    /// <summary>
    /// Gets or sets the platform window the tree runs in, for the system services views reach without a window of their own, such
    /// as the desktop's file chooser; <see langword="null"/> when the tree is not in a platform window.
    /// </summary>
    public Windowing.Windows.IPlatformWindow? Platform { get; set; }

    /// <summary>Gets or sets what opens a view in a window of its own, or <see langword="null"/> when the tree's window opens no others.</summary>
    public IWindowOpener? Windows { get; set; }

    /// <summary>Gets or sets the title of the window the tree runs in, such as a layout's <c>title</c> binding gives; none is empty.</summary>
    public string Title
    {
        get;
        set
        {
            var title = value ?? string.Empty;
            if (string.Equals(title, field, StringComparison.Ordinal))
            {
                return;
            }

            field = title;
            _titleChanged.OnNext(title);
        }
    } = string.Empty;

    /// <summary>Gets the signal of each new <see cref="Title"/>, which the window shows.</summary>
    public IObservable<string> TitleChanged => _titleChanged;

    /// <summary>Gets the dialog shown over the window, or <see langword="null"/>.</summary>
    public Dialog? Dialog { get; private set; }

    /// <summary>Gets the element open over the window under the control that opened it, such as a date picker's calendar, or <see langword="null"/>.</summary>
    public IElement? Popup { get; private set; }

    /// <summary>Gets the element input goes to: the open popup, else the open dialog, else the whole tree.</summary>
    public IElement InputRoot => Popup ?? Dialog ?? Content;

    /// <summary>Gets a value indicating whether a menu is open.</summary>
    public bool IsMenuOpen => Menus.Count > 0;

    /// <summary>Gets the item the keyboard or pointer is on in the innermost open menu, which screen readers follow.</summary>
    public IElement? MenuFocus => Menus.Count > 0 && Menus[^1] is { Highlight: >= 0 } open && open.Highlight < open.Count ? open.At(open.Highlight) : null;

    /// <summary>Gets or sets whether pointing opens submenus or switches open menu bar titles.</summary>
    public bool OpenMenusOnHover
    {
        get;
        set
        {
            if (field == value)
            {
                return;
            }

            field = value;
            CloseMenus();
        }
    } = true;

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
    public Conventions.InputConventions Conventions { get; set; } = Controls.Conventions.InputConventions.FromEnvironment();

    /// <summary>Gets or sets where the tree reads today's date from, such as a calendar's ring on today.</summary>
    public TimeProvider Time { get; set; } = TimeProvider.System;

    /// <summary>Gets or sets the time the next frame shows, in seconds from any fixed start, which moving pictures follow.</summary>
    public double Clock { get; set; }

    /// <summary>Gets a value indicating whether the last frame drew something that moves, so the window should draw another.</summary>
    public bool IsAnimating { get; internal set; }

    /// <summary>Gets or sets the clip the painter has in force, or an empty box for none.</summary>
    public LayoutRect Clip { get; set; }

    /// <summary>Gets or sets where the pointer last was, which the wheel scrolls under when no control is there.</summary>
    public LayoutRect PointerAt { get; set; }

    /// <summary>Gets the menus open on the screen, the first opened first; a submenu follows the menu it opened from.</summary>
    public List<OpenMenu> Menus { get; } = [];

    /// <summary>Gets the dialogs suspended beneath <see cref="Dialog"/>, the first opened first.</summary>
    public List<StackedLayer> StackedDialogs { get; } = [];

    /// <summary>Gets the popups suspended beneath <see cref="Popup"/>, the first opened first.</summary>
    public List<StackedLayer> StackedPopups { get; } = [];

    /// <summary>Gets the shared Back row used by replacement submenus in this host.</summary>
    public MenuItem MenuBack => _menuBack ??= new() { Text = "Back", Glyph = Shapes.GlyphKind.ChevronLeft };

    /// <summary>Gets or sets the menu bar the open menus were opened from, or <see langword="null"/> for a menu shown on its own.</summary>
    public MenuBar? MenuBarOpen { get; set; }

    /// <summary>Gets or sets the published tree that screen readers follow, told of changes after each frame.</summary>
    public ElementAccessibility? Reader { get; set; }

    /// <summary>Gets the walk focus moves reuse.</summary>
    public FocusWalk Walk { get; } = new();

    /// <summary>Makes a host for a tree of elements.</summary>
    /// <param name="content">The top element, which must not be in a panel or another host.</param>
    /// <param name="look">What the tree is drawn with.</param>
    /// <returns>The host.</returns>
    /// <exception cref="InvalidOperationException">The element is already in a panel or a tree.</exception>
    public static ElementHost Attach(IElement content, ControlLook look)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(look);
        if (content.Parent is not null || content.ElementState.Host is not null)
        {
            throw new InvalidOperationException("The element is already in a tree.");
        }

        var host = new ElementHost(content, look);
        content.ElementState.Host = host;
        if (content.ElementState.WaitingTitle is { } title)
        {
            content.ElementState.WaitingTitle = null;
            host.Title = title;
        }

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

    /// <summary>Shows a dialog over the window and moves the keyboard to its first control. Every dialog already shown is closed first.</summary>
    /// <param name="dialog">The dialog, which must not be in a panel or another tree.</param>
    /// <exception cref="InvalidOperationException">The dialog is already in a tree.</exception>
    public void ShowDialog(Dialog dialog)
    {
        RequireStandaloneDialog(dialog);
        while (Dialog is { } open)
        {
            open.Close();
        }

        CloseAllPopups();
        _returnFocus = Focused;
        AttachDialog(dialog);
    }

    /// <summary>Shows a dialog on top of any dialog already open, returning the keyboard to the lower dialog when the upper one closes.</summary>
    /// <param name="dialog">The dialog, which must not be in a panel or another tree.</param>
    /// <exception cref="InvalidOperationException">The dialog is already in a tree.</exception>
    public void PushDialog(Dialog dialog)
    {
        RequireStandaloneDialog(dialog);
        if (Dialog == dialog)
        {
            return;
        }

        CloseAllPopups();
        if (Dialog is { } current)
        {
            Reader?.DetachBranch(current);
            StackedDialogs.Add(new(current, Focused));
        }
        else
        {
            _returnFocus = Focused;
        }

        AttachDialog(dialog);
    }

    /// <summary>Shows a menu with its top left corner at a point, moved in where it would cross the viewport's edge, as for a right click.</summary>
    /// <param name="menu">The menu, which must not be in a panel or another tree.</param>
    /// <param name="x">The point's x.</param>
    /// <param name="y">The point's y.</param>
    /// <exception cref="InvalidOperationException">The menu is already in a tree.</exception>
    public void ShowMenu(Menu menu, double x, double y)
    {
        ArgumentNullException.ThrowIfNull(menu);
        if (menu.Parent is not null || (menu.ElementState.Host is not null && menu.ElementState.Host != this))
        {
            throw new InvalidOperationException("The menu is already in a tree.");
        }

        CloseMenus();
        menu.ElementState.Host = this;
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
            shown.ElementState.Host = null;
        }

        Menus.Clear();
        MenuBarOpen = null;
        Invalidate(false);
    }

    /// <summary>Moves the keyboard to an element, showing where it is as keyboard moves do.</summary>
    /// <param name="element">The element, or <see langword="null"/> to take the keyboard off every element.</param>
    public void Focus(IElement? element)
    {
        Focused = element;
        FocusVisible = element is not null;
        Invalidate(false);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        Reader?.Dispose();
        Content.ElementState.Host = null;
        _menuBack?.Dispose();
        _invalidated.OnCompleted();
        _invalidated.Dispose();
        _titleChanged.OnCompleted();
        _titleChanged.Dispose();
    }

    /// <summary>Shows a short notice over the bottom of the window for as long as it takes to read, and has screen readers speak it. A toast already shown is replaced.</summary>
    /// <param name="text">What it says, such as "Saved".</param>
    /// <param name="kind">Its kind.</param>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public void ShowToast(string text, InfoKind kind) => ShowToast(text, kind, ReadingTime(text));

    /// <summary>Shows a short notice over the bottom of the window for a while, and has screen readers speak it. A toast already shown is replaced.</summary>
    /// <param name="text">What it says.</param>
    /// <param name="kind">Its kind.</param>
    /// <param name="duration">How long it stays.</param>
    public void ShowToast(string text, InfoKind kind, TimeSpan duration)
    {
        ArgumentException.ThrowIfNullOrEmpty(text);
        Toast = new(text, kind, Time.GetTimestamp(), duration);
        Reader?.Announce(text);
        Invalidate(false);
    }

    /// <summary>Opens a popover under an element, or above it when there is no room below, and gives it the keyboard. A popup already open closes first.</summary>
    /// <param name="popover">The popover.</param>
    /// <param name="anchor">The element it belongs to, such as the button that opens it.</param>
    public void ShowPopover(Popover popover, IElement anchor)
    {
        ArgumentNullException.ThrowIfNull(popover);
        ArgumentNullException.ThrowIfNull(anchor);
        popover.AnchorRect = null;
        popover.ElementState.Parent = anchor;
        OpenPopup(popover, true);
    }

    /// <summary>Opens a popover anchored to a window rectangle, such as a region inside a canvas, and gives it the keyboard. A popup already open closes first.</summary>
    /// <param name="popover">The popover.</param>
    /// <param name="anchor">The anchor box in window coordinates.</param>
    public void ShowPopover(Popover popover, in LayoutRect anchor)
    {
        ArgumentNullException.ThrowIfNull(popover);
        popover.ElementState.Parent = null;
        popover.AnchorRect = anchor;
        OpenPopup(popover, true);
    }

    /// <summary>Closes the popover or other popups that are open.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void ClosePopover() => CloseAllPopups();

    /// <summary>Takes the toast down before its time.</summary>
    public void DismissToast()
    {
        if (Toast is null)
        {
            return;
        }

        Toast = null;
        Invalidate(false);
    }

    /// <summary>Takes the toast down once its time is up, asking for the frame that clears it.</summary>
    /// <returns><see langword="true"/> when it was taken down.</returns>
    public bool ExpireToast()
    {
        if (Toast is not { } toast || Time.GetElapsedTime(toast.Shown) < toast.Duration)
        {
            return false;
        }

        DismissToast();
        return true;
    }

    /// <summary>Asks for a new frame, and new layout when <paramref name="layout"/> is set; signals only the first ask before a frame.</summary>
    /// <param name="layout">Whether elements can have moved.</param>
    public void Invalidate(bool layout)
    {
        // A handler can dispose the window while its loop is still running, and a toast can run out after that.
        if (Volatile.Read(ref _disposed) != 0)
        {
            return;
        }

        NeedsLayout |= layout;
        if (Interlocked.Exchange(ref _pending, 1) == 0)
        {
            _invalidated.OnNext(RxVoid.Default);
        }
    }

    /// <summary>Opens an element over the window under the control that owns it, and gives it the keyboard. A popup already open is closed first.</summary>
    /// <param name="popup">The element, whose parent is the control that opens it.</param>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public void OpenPopup(IElement popup) => OpenPopup(popup, true);

    /// <summary>Opens an element over the window under the control that owns it. A popup outside the current popup closes first; one inside it stacks over it.</summary>
    /// <param name="popup">The element, whose parent is the control that opens it.</param>
    /// <param name="takeKeyboard">Whether it takes the keyboard, as a calendar does; a suggestion list leaves it with its field.</param>
    public void OpenPopup(IElement popup, bool takeKeyboard)
    {
        ArgumentNullException.ThrowIfNull(popup);
        if (Popup == popup)
        {
            return;
        }

        if (Popup is { } current && popup.Parent is not null && IsInBranch(popup.Parent, current))
        {
            StackedPopups.Add(new(current, Focused));
        }
        else
        {
            CloseAllPopups();
            _popupReturn = Focused;
        }

        Popup = popup;
        Reader?.AttachBranch(popup, true);
        Hovered = null;
        Pressed = null;
        Focused = takeKeyboard ? popup : Focused;
        Invalidate(true);
    }

    /// <summary>Closes the topmost popup and gives the keyboard back to the popup or control that opened it.</summary>
    public void ClosePopup()
    {
        if (Popup is not { } closed)
        {
            return;
        }

        Hovered = null;
        Pressed = null;
        Reader?.DetachBranch(closed);
        if (StackedPopups.Count > 0)
        {
            var previous = StackedPopups[^1];
            StackedPopups.RemoveAt(StackedPopups.Count - 1);
            Popup = previous.Root;
            Focused = previous.Focused;
        }
        else
        {
            Popup = null;
            Focused = _popupReturn;
            _popupReturn = null;
        }

        Invalidate(true);
        (closed as Popover)?.SignalClosed();
    }

    /// <summary>Closes every open popup from top to bottom.</summary>
    public void CloseAllPopups()
    {
        while (Popup is not null)
        {
            ClosePopup();
        }
    }

    /// <summary>Takes the topmost dialog down and gives the keyboard back to the dialog or control it was on before.</summary>
    public void CloseDialog()
    {
        if (Dialog is { } dialog)
        {
            _ = CloseDialog(dialog);
        }
    }

    /// <summary>Takes a specific shown or stacked dialog down.</summary>
    /// <param name="dialog">The dialog to close.</param>
    /// <returns><see langword="true"/> when the dialog was open in this host.</returns>
    public bool CloseDialog(Dialog dialog)
    {
        ArgumentNullException.ThrowIfNull(dialog);
        if (Dialog == dialog)
        {
            CloseTopDialog(dialog);
            return true;
        }

        for (var i = StackedDialogs.Count - 1; i >= 0; i--)
        {
            if (StackedDialogs[i].Root != dialog)
            {
                continue;
            }

            StackedDialogs.RemoveAt(i);
            dialog.ElementState.Host = null;
            Invalidate(true);
            return true;
        }

        return false;
    }

    /// <summary>Releases focus, capture, and accessibility state for an element taken out of the tree.</summary>
    /// <param name="branch">The detached element and its descendants.</param>
    public void ForgetBranch(IElement branch)
    {
        ArgumentNullException.ThrowIfNull(branch);
        if (IsInBranch(Focused, branch))
        {
            Focused = null;
            FocusVisible = false;
        }

        Hovered = IsInBranch(Hovered, branch) ? null : Hovered;
        Pressed = IsInBranch(Pressed, branch) ? null : Pressed;
        _returnFocus = IsInBranch(_returnFocus, branch) ? null : _returnFocus;
        _popupReturn = IsInBranch(_popupReturn, branch) ? null : _popupReturn;
        ScrubStack(StackedDialogs, branch);
        ScrubStack(StackedPopups, branch);
        Reader?.DetachBranch(branch);
    }

    /// <summary>Records that the tree was laid out.</summary>
    public void LaidOut() => NeedsLayout = false;

    /// <summary>Records that a frame was drawn, so the next change signals again.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Painted() => Volatile.Write(ref _pending, 0);

    /// <summary>Clears any remembered focus in a suspended stack that pointed into a detached branch.</summary>
    /// <param name="stack">The suspended layers.</param>
    /// <param name="branch">The detached branch.</param>
    private static void ScrubStack(List<StackedLayer> stack, IElement branch)
    {
        for (var i = 0; i < stack.Count; i++)
        {
            if (IsInBranch(stack[i].Focused, branch))
            {
                stack[i] = stack[i] with { Focused = null };
            }
        }
    }

    /// <summary>Checks whether an element belongs to a detached branch.</summary>
    /// <param name="element">The element to check.</param>
    /// <param name="branch">The branch root.</param>
    /// <returns>Whether the element is in that branch.</returns>
    private static bool IsInBranch(IElement? element, IElement branch)
    {
        for (var at = element; at is not null; at = at.Parent)
        {
            if (at == branch)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Gets how long a toast stays: four seconds and a little more for each character, so a long one can be read, up to twelve.</summary>
    /// <param name="text">What it says.</param>
    /// <returns>The time.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private static TimeSpan ReadingTime(string text) =>
        TimeSpan.FromMilliseconds(Math.Min(ToastLongest, ToastShortest + (text.Length * ToastPerCharacter)));

    /// <summary>Checks that a dialog is not in a panel, in another host, or suspended beneath another dialog.</summary>
    /// <param name="dialog">The dialog.</param>
    /// <exception cref="InvalidOperationException">The dialog is already in a tree.</exception>
    private void RequireStandaloneDialog(Dialog dialog)
    {
        ArgumentNullException.ThrowIfNull(dialog);
        if (dialog.Parent is not null || (dialog.ElementState.Host is not null && dialog.ElementState.Host != this) || IsStackedDialog(dialog))
        {
            throw new InvalidOperationException("The dialog is already in a tree.");
        }
    }

    /// <summary>Checks whether a dialog is currently suspended in <see cref="StackedDialogs"/>.</summary>
    /// <param name="dialog">The dialog.</param>
    /// <returns><see langword="true"/> when suspended.</returns>
    private bool IsStackedDialog(Dialog dialog)
    {
        for (var i = 0; i < StackedDialogs.Count; i++)
        {
            if (StackedDialogs[i].Root == dialog)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Makes a dialog the active modal root and moves focus into it.</summary>
    /// <param name="dialog">The dialog.</param>
    private void AttachDialog(Dialog dialog)
    {
        Dialog = dialog;
        dialog.ElementState.Host = this;
        Reader?.AttachBranch(dialog, true);
        OpenList = null;
        Hovered = null;
        Pressed = null;
        Invalidate(true);
        _ = ElementInput.MoveFocus(this, false);
    }

    /// <summary>Closes the active dialog and restores the lower dialog or the window's previous focus.</summary>
    /// <param name="dialog">The active dialog.</param>
    private void CloseTopDialog(Dialog dialog)
    {
        CloseAllPopups();
        dialog.ElementState.Host = null;
        OpenList = null;
        Hovered = null;
        Pressed = null;
        Reader?.DetachBranch(dialog);
        if (StackedDialogs.Count > 0)
        {
            var previous = StackedDialogs[^1];
            StackedDialogs.RemoveAt(StackedDialogs.Count - 1);
            var restored = (Dialog)previous.Root;
            Dialog = restored;
            Reader?.AttachBranch(restored, true);
            RestoreDialogFocus(restored, previous.Focused);
            Invalidate(true);
            return;
        }

        Dialog = null;
        Focused = _returnFocus;
        _returnFocus = null;
        Invalidate(true);
    }

    /// <summary>Returns focus to the remembered control of a restored dialog, or its first focusable control when gone.</summary>
    /// <param name="dialog">The restored dialog.</param>
    /// <param name="remembered">The control that had focus before another dialog was pushed.</param>
    private void RestoreDialogFocus(Dialog dialog, IElement? remembered)
    {
        if (remembered is not null && IsInBranch(remembered, dialog) && ElementInput.IsUsable(remembered))
        {
            Focused = remembered;
            return;
        }

        Focused = null;
        _ = ElementInput.MoveFocus(this, false);
    }
}
