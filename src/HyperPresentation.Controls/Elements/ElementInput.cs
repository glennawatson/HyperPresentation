// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Routes a window's pointer, key and text events to its element tree the way KDE applications behave: Tab and Shift+Tab move
/// the keyboard in reading order and show where it is, Space presses or toggles, Enter presses the default button, the arrow keys
/// move sliders, combo boxes and radio sets, and Escape closes an open list. A pointer press only counts as a click when it is
/// let go over the control it started on, so a slip of the hand can be taken back.
/// <para>
/// A menu item's shortcut works from anywhere in the window. A function key, alone or with Shift, chooses its item before any
/// control sees it. A Control or Alt shortcut does too, except that a text input keeps the editing keys it uses. Other keys that
/// type nothing, such as Delete and Escape, choose their item only when no control, popup or dialog used them.
/// </para>
/// </summary>
public static class ElementInput
{
    /// <summary>The first character code that is not a control character.</summary>
    private const uint FirstPrintable = 0x20;

    /// <summary>The delete control character.</summary>
    private const uint DeleteCharacter = 0x7F;

    /// <summary>Handles a key going down, after the host's key bindings have turned a rebound key into the one the controls know.</summary>
    /// <param name="host">The host.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when the tree used the key.</returns>
    public static bool KeyDown(ElementHost host, in KeyInput key)
    {
        ArgumentNullException.ThrowIfNull(host);
        return ElementKeyBindings.KeyDown(host, in key);
    }

    /// <summary>Handles a key coming up.</summary>
    /// <param name="host">The host.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when the tree used the key.</returns>
    public static bool KeyUp(ElementHost host, in KeyInput key)
    {
        ArgumentNullException.ThrowIfNull(host);
        if (ElementCanvases.KeyUp(host, in key) || ElementSheets.KeyUp(host, in key))
        {
            return true;
        }

        ElementAccessKeys.KeyUp(host, key.Held);
        return false;
    }

    /// <summary>Handles a typed character.</summary>
    /// <param name="host">The host.</param>
    /// <param name="typed">The character.</param>
    /// <returns><see langword="true"/> when the tree used it.</returns>
    public static bool TextInput(ElementHost host, in TypedCharacter typed)
    {
        ArgumentNullException.ThrowIfNull(host);
        if (ElementCanvases.TextInput(host, in typed) || host.IsMenuOpen)
        {
            return true;
        }

        var code = (uint)typed.Character.Value;
        return host.OpenList is { } combo ? ElementDropDowns.Type(host, combo, code) : Insert(host, code);
    }

    /// <summary>Handles the pointer moving.</summary>
    /// <param name="host">The host.</param>
    /// <param name="pointer">The pointer.</param>
    /// <returns><see langword="true"/> when anything changed.</returns>
    public static bool PointerMoved(ElementHost host, in PointerInput pointer)
    {
        ArgumentNullException.ThrowIfNull(host);
        if (ElementToasts.PointerMoved(host, pointer.X, pointer.Y))
        {
            return true;
        }

        ElementCanvases.PointerMoved(host, in pointer);
        if (ElementSheets.PointerMoved(host, in pointer))
        {
            return true;
        }

        if (host.IsMenuOpen)
        {
            return ElementMenus.PointerMoved(host, pointer.X, pointer.Y);
        }

        return host.OpenList is { } combo ? ElementDropDowns.PointerMoved(host, combo, pointer.X, pointer.Y) : MoveOver(host, pointer.X, pointer.Y);
    }

    /// <summary>Handles a button going down.</summary>
    /// <param name="host">The host.</param>
    /// <param name="pointer">The pointer.</param>
    /// <returns><see langword="true"/> when the tree used the press.</returns>
    public static bool PointerDown(ElementHost host, in PointerInput pointer)
    {
        ArgumentNullException.ThrowIfNull(host);
        if (ElementToasts.PointerDown(host, in pointer) || ElementCanvases.PointerDown(host, in pointer) || ElementSheets.PointerDown(host, in pointer))
        {
            return true;
        }

        ElementAccessKeys.Hide(host);
        if (host.IsMenuOpen)
        {
            return ElementMenus.PointerDown(host, pointer.X, pointer.Y);
        }

        if ((pointer.Buttons & PointerButtons.Left) == 0)
        {
            return (pointer.Buttons & (PointerButtons.Middle | PointerButtons.Right)) != 0 && AlternatePress(host, pointer.X, pointer.Y, pointer.Buttons);
        }

        return host.OpenList is { } combo
            ? ElementDropDowns.PointerDown(host, combo, pointer.X, pointer.Y)
            : PressLeft(host, pointer.X, pointer.Y, pointer.Held);
    }

    /// <summary>Handles a button coming up.</summary>
    /// <param name="host">The host.</param>
    /// <param name="pointer">The pointer.</param>
    /// <returns><see langword="true"/> when a control was held.</returns>
    public static bool PointerUp(ElementHost host, in PointerInput pointer)
    {
        ArgumentNullException.ThrowIfNull(host);
        if (ElementToasts.PointerUp(host, in pointer) || ElementCanvases.PointerUp(host, in pointer) || ElementSheets.PointerUp(host, in pointer))
        {
            return true;
        }

        if (host.IsMenuOpen)
        {
            return ElementMenuScrolling.Release(host);
        }

        return host.OpenList is not null && host.ListScroll.IsDragging
            ? ElementDropDowns.Release(host)
            : (pointer.Buttons & PointerButtons.Left) != 0 && LetGo(host, pointer.X, pointer.Y);
    }

    /// <summary>Handles a press ending without the button coming up: whatever was held lets go, and nothing is clicked.</summary>
    /// <param name="host">The host.</param>
    /// <param name="pointer">The pointer.</param>
    /// <returns><see langword="true"/> when a control was held.</returns>
    public static bool PointerCancelled(ElementHost host, in PointerInput pointer)
    {
        ArgumentNullException.ThrowIfNull(host);
        return host.IsMenuOpen ? ElementMenuScrolling.Release(host) : ElementCancellation.Cancel(host, in pointer);
    }

    /// <summary>Handles the pointer leaving the window.</summary>
    /// <param name="host">The host.</param>
    /// <returns><see langword="true"/> when a control was under it.</returns>
    public static bool PointerLeft(ElementHost host)
    {
        ArgumentNullException.ThrowIfNull(host);
        ElementToasts.PointerLeft(host);
        if (host.Hovered is null)
        {
            return false;
        }

        // The control under the pointer loses its lit part, as it would if the pointer moved onto another control.
        LeaveHovered(host);
        host.Hovered = null;
        host.ToolTipShown = false;
        host.Invalidate(false);
        return true;
    }

    /// <summary>Handles the wheel or a touchpad scrolling.</summary>
    /// <param name="host">The host.</param>
    /// <param name="scroll">How far it scrolled.</param>
    /// <returns><see langword="true"/> when anything scrolled.</returns>
    public static bool Scrolled(ElementHost host, in ScrollInput scroll)
    {
        ArgumentNullException.ThrowIfNull(host);
        if (ElementCanvases.Scrolled(host, in scroll) || ElementSheets.Scrolled(host, in scroll))
        {
            return true;
        }

        if (host.IsMenuOpen)
        {
            return ElementMenus.ScrollWheel(host, scroll.Up);
        }

        return host.OpenList is { } combo
            ? ElementDropDowns.Wheel(host, combo, scroll.Up)
            : TabStrip.Wheel(host, in scroll) || ElementScrolling.Wheel(host, scroll.Up, scroll.Held);
    }

    /// <summary>Deletes the text an input method takes away beside the cursor.</summary>
    /// <param name="host">The host.</param>
    /// <param name="deletion">How much it takes.</param>
    /// <returns><see langword="true"/> when a field took it.</returns>
    public static bool SurroundingDeleted(ElementHost host, SurroundingDeletion deletion)
    {
        ArgumentNullException.ThrowIfNull(host);
        return ElementInputMethod.Delete(host, deletion);
    }

    /// <summary>Selects the text an input method asks for.</summary>
    /// <param name="host">The host.</param>
    /// <param name="selection">The text.</param>
    /// <returns><see langword="true"/> when a field took it.</returns>
    public static bool SurroundingSelected(ElementHost host, SurroundingSelection selection)
    {
        ArgumentNullException.ThrowIfNull(host);
        return ElementInputMethod.Select(host, selection);
    }

    /// <summary>Handles the window's states changing, as when another window takes the keyboard.</summary>
    /// <param name="host">The host.</param>
    public static void StateChanged(ElementHost host)
    {
        ArgumentNullException.ThrowIfNull(host);

        // A window switched away from with Alt and Tab never hears Alt come up.
        ElementAccessKeys.Hide(host);
    }

    /// <summary>Gets whether an element and every panel it is in are shown and enabled.</summary>
    /// <param name="element">The element.</param>
    /// <returns><see langword="true"/> when the element can be used.</returns>
    public static bool IsUsable(IElement element)
    {
        for (var at = element; at is not null; at = at.Parent)
        {
            if (!at.IsEnabled || !at.IsVisible)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Gets whether an element takes the keyboard.</summary>
    /// <param name="element">The element.</param>
    /// <returns><see langword="true"/> for usable buttons, check boxes, radio buttons, fields, sliders and combo boxes.</returns>
    public static bool IsFocusable(IElement element) =>
        (element is Button or CheckBox or RadioButton or TextField or Slider or ComboBox or ListView or TabView { ShowTabs: true } || ElementKinds.TakesKeyboard(element)) && IsUsable(element);

    /// <summary>Finds the control under a point: the innermost shown element that is not a panel.</summary>
    /// <param name="host">The host.</param>
    /// <param name="x">The point's x.</param>
    /// <param name="y">The point's y.</param>
    /// <returns>The control, or <see langword="null"/>.</returns>
    public static IElement? HitTest(ElementHost host, double x, double y)
    {
        ArgumentNullException.ThrowIfNull(host);
        return HitTest(host.Look, host.InputRoot, x, y);
    }

    /// <summary>Moves the keyboard to the next or previous control that takes it, wrapping at the ends, and shows where it is.</summary>
    /// <param name="host">The host.</param>
    /// <param name="backwards">Whether to move back, as Shift+Tab does.</param>
    /// <returns><see langword="true"/> when the keyboard landed on a control.</returns>
    public static bool MoveFocus(ElementHost host, bool backwards)
    {
        ArgumentNullException.ThrowIfNull(host);
        var walk = host.Walk.Start(host.Focused);
        Walk(host.InputRoot, walk);
        var next = backwards ? walk.Before ?? walk.Last : walk.After ?? walk.First;
        host.Focus(next);
        if (next is null)
        {
            return false;
        }

        ElementScrolling.IntoView(host, next);
        return true;
    }

    /// <summary>Gives the controls a key after any rebound key is turned into the key they know.</summary>
    /// <param name="host">The host.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when the tree used the key.</returns>
    public static bool Route(ElementHost host, in KeyInput key)
    {
        ArgumentNullException.ThrowIfNull(host);
        if (ElementToasts.KeyDown(host, in key)
            || FunctionShortcut(host, key.Key, key.Held)
            || ElementCanvases.KeyDown(host, in key)
            || ElementSheets.KeyDown(host, in key))
        {
            return true;
        }

        ElementAccessKeys.KeyDown(host, in key);
        if (host.IsMenuOpen)
        {
            return ElementMenus.Key(host, key.Key);
        }

        return host.OpenList is { } combo ? ElementDropDowns.Key(host, combo, key.Key) : UseKey(host, key.Key, key.Held);
    }

    /// <summary>Puts out the lit part of the control the pointer is leaving: a list's row, a tab, a segment.</summary>
    /// <param name="host">The host.</param>
    public static void LeaveHovered(ElementHost host)
    {
        ArgumentNullException.ThrowIfNull(host);
        switch (host.Hovered)
        {
            case ListView list:
            {
                list.HoverRow = -1;
                break;
            }

            case TabView tabs:
            {
                tabs.IsAddHovered = false;
                _ = tabs.ShowHover(-1, TabHover.None);
                break;
            }

            case { } other:
            {
                ElementKinds.Leave(other);
                break;
            }

            default:
            {
                break;
            }
        }
    }

    /// <summary>Drags a held control with the pointer: selects across a field, moves a slider or a divider.</summary>
    /// <param name="host">The host.</param>
    /// <param name="held">The held control.</param>
    /// <param name="x">The pointer's x.</param>
    /// <param name="y">The pointer's y.</param>
    /// <returns><see langword="true"/> when the held control follows the pointer.</returns>
    private static bool Drag(ElementHost host, IElement held, double x, double y)
    {
        switch (held)
        {
            case TextField selecting:
            {
                // Dragging across a field selects from where the press began.
                selecting.MoveCaret(CaretAt(host.Look, selecting, x, y), true);
                return true;
            }

            case SplitView split:
            {
                ElementPanels.Drag(host.Look, split, x, y);
                return true;
            }

            case TabView tabs:
            {
                return TabStrip.Drag(host.Look, tabs, x, y);
            }

            case Table { Resizing: >= 0 } table:
            {
                ElementRows.Resize(host.Look, table, x);
                return true;
            }

            case Slider slider:
            {
                slider.Change(slider.Minimum + (SliderPainter.FractionAt(host.Look, slider.Bounds, x, y, slider.IsVertical) * (slider.Maximum - slider.Minimum)));
                return true;
            }

            case ScrollBar bar:
            {
                return ElementChoices.Drag(host.Look, bar, x, y);
            }

            case RangeSlider range:
            {
                ElementRangeSliders.Drag(host.Look, range, x);
                return true;
            }

            case InkPad pad:
            {
                ElementInk.Drag(pad, x, y);
                return true;
            }

            default:
            {
                return false;
            }
        }
    }

    /// <summary>Handles the pointer moving: tracks the control under it and drags a held slider.</summary>
    /// <param name="host">The host.</param>
    /// <param name="x">The pointer's x.</param>
    /// <param name="y">The pointer's y.</param>
    /// <returns><see langword="true"/> when anything changed.</returns>
    private static bool MoveOver(ElementHost host, double x, double y)
    {
        host.PointerAt = new(x, y, 0, 0);
        if (ElementScrollBars.Drag(host, x, y) || (host.Pressed is { } held && Drag(host, held, x, y)))
        {
            return true;
        }

        var hit = HitTest(host.Look, host.InputRoot, x, y);
        if (ElementScrollBars.Hover(host, hit, x, y) is { } moved)
        {
            return moved;
        }

        var lit = LightPart(host, hit, x, y);
        if (hit == host.Hovered)
        {
            return lit;
        }

        LeaveHovered(host);
        host.Hovered = hit;
        host.ToolTipShown = false;
        host.Invalidate(false);
        return true;
    }

    /// <summary>Lights the part of a control under the pointer: a row, a tab, a segment.</summary>
    /// <param name="host">The host.</param>
    /// <param name="hit">The control, or <see langword="null"/>.</param>
    /// <param name="x">The pointer's x.</param>
    /// <param name="y">The pointer's y.</param>
    /// <returns><see langword="true"/> when the part lit changed.</returns>
    private static bool LightPart(ElementHost host, IElement? hit, double x, double y) =>
        (hit is ListView list && ElementScrolling.Hover(host, list, y))
        || (hit is TabView tabs && TabStrip.Hover(host.Look, tabs, x, y))
        || (hit is not null && ElementKinds.Hover(host, hit, x, y));

    /// <summary>Handles the left button going down: closes or picks from an open list, presses and focuses a control.</summary>
    /// <param name="host">The host.</param>
    /// <param name="x">The pointer's x.</param>
    /// <param name="y">The pointer's y.</param>
    /// <param name="held">The modifiers held: Shift extends a field's selection.</param>
    /// <returns><see langword="true"/> when the tree used the press.</returns>
    private static bool PressLeft(ElementHost host, double x, double y, KeyModifiers held)
    {
        host.CloseHoverCard();
        var hit = HitTest(host.Look, host.InputRoot, x, y);
        host.Hovered = hit;
        host.ToolTipShown = false;
        if (ElementScrollBars.Press(host, hit, x, y))
        {
            return true;
        }

        if (DismissOutsidePopups(host, ref hit, x, y))
        {
            return true;
        }

        if (hit is null || !IsUsable(hit))
        {
            return false;
        }

        host.Pressed = hit;
        if (IsFocusable(hit))
        {
            host.Focused = hit;
            host.FocusVisible = false;
        }

        PressAt(host, hit, x, y, (held & KeyModifiers.Shift) != 0);
        host.Invalidate(false);
        return true;
    }

    /// <summary>Closes any open popups outside the pressed point, letting a press inside a lower stacked popup reach its control.</summary>
    /// <param name="host">The host.</param>
    /// <param name="hit">The element hit in the current input root, updated if a stacked popup is uncovered.</param>
    /// <param name="x">The press's x.</param>
    /// <param name="y">The press's y.</param>
    /// <returns><see langword="true"/> when the press only dismissed open popups.</returns>
    private static bool DismissOutsidePopups(ElementHost host, ref IElement? hit, double x, double y)
    {
        if (hit is not null || host.Popup is null)
        {
            return false;
        }

        host.ClosePopup(PopupDismissal.OutsidePress);
        if (host.Popup is null)
        {
            return true;
        }

        hit = HitTest(host.Look, host.InputRoot, x, y);
        host.Hovered = hit;
        if (hit is not null)
        {
            return false;
        }

        host.CloseAllPopups(PopupDismissal.OutsidePress);
        return true;
    }

    /// <summary>Acts on a press where it lands: moves a field's caret or a slider's level.</summary>
    /// <param name="host">The host.</param>
    /// <param name="hit">The pressed control.</param>
    /// <param name="x">The pointer's x.</param>
    /// <param name="y">The pointer's y.</param>
    /// <param name="extend">Whether a field's selection is extended to the press.</param>
    private static void PressAt(ElementHost host, IElement hit, double x, double y, bool extend)
    {
        if (hit is MenuItem title && title.Parent is MenuBar bar)
        {
            ElementMenus.OpenFromBar(host, bar, title);
        }
        else if (hit is TextField { Kind: TextFieldKind.Search, Text.Length: > 0 } search && ElementTextInput.ClearBounds(host.Look, search).Contains(x, y))
        {
            search.Edit(string.Empty, 0);
        }
        else if (hit is TextField field)
        {
            field.MoveCaret(CaretAt(host.Look, field, x, y), extend);
        }
        else if (hit is Slider slider)
        {
            slider.Change(slider.Minimum + (SliderPainter.FractionAt(host.Look, slider.Bounds, x, y, slider.IsVertical) * (slider.Maximum - slider.Minimum)));
        }
        else
        {
            PressView(host, hit, x, y, extend);
        }
    }

    /// <summary>Acts on a press on a view of rows, a tab strip or a scroll bar.</summary>
    /// <param name="host">The host.</param>
    /// <param name="hit">The pressed control.</param>
    /// <param name="x">The pointer's x.</param>
    /// <param name="y">The pointer's y.</param>
    /// <param name="extend">Whether Shift was held.</param>
    private static void PressView(ElementHost host, IElement hit, double x, double y, bool extend)
    {
        switch (hit)
        {
            case ListView list:
            {
                PressList(host, list, y);
                break;
            }

            case TabView tabs:
            {
                TabStrip.Press(host.Look, tabs, x, y);
                break;
            }

            case IRowView rows:
            {
                ElementRows.Press(host, rows, x, y, extend);
                break;
            }

            case ScrollBar scrollBar:
            {
                ElementChoices.Press(host.Look, scrollBar, x, y);
                break;
            }

            case RangeSlider range:
            {
                ElementRangeSliders.Press(host.Look, range, x);
                break;
            }

            case InkPad pad:
            {
                ElementInk.Press(pad, x, y);
                break;
            }

            default:
            {
                // Other kinds act on the click, or not at all.
                break;
            }
        }
    }

    /// <summary>Makes the row under a press current; in a field's suggestion list, the press takes the suggestion.</summary>
    /// <param name="host">The host.</param>
    /// <param name="list">The list.</param>
    /// <param name="y">The press's y.</param>
    private static void PressList(ElementHost host, ListView list, double y)
    {
        ElementScrolling.Press(host, list, y);
        if (list.Parent is TextField suggesting)
        {
            ElementSuggestions.Take(host, suggesting);
        }
    }

    /// <summary>Handles the left button coming up: a click when it comes up over the control it went down on.</summary>
    /// <param name="host">The host.</param>
    /// <param name="x">The pointer's x.</param>
    /// <param name="y">The pointer's y.</param>
    /// <returns><see langword="true"/> when a control was held.</returns>
    private static bool LetGo(ElementHost host, double x, double y)
    {
        var pressed = host.Pressed;
        if (pressed is null)
        {
            return false;
        }

        host.Pressed = null;
        if (ElementScrollBars.Release(host, pressed) || (pressed is TabView tabs && TabStrip.Release(host.Look, tabs, x, y)))
        {
            return true;
        }

        if (pressed is Table { Resizing: >= 0 } resized)
        {
            resized.Resizing = -1;
            return true;
        }

        if (pressed is InkPad pad)
        {
            // The stroke ends wherever the pointer is let go, even outside the pad.
            pad.Finish();
            host.Invalidate(false);
            return true;
        }

        if (HitTest(host.Look, host.InputRoot, x, y) == pressed)
        {
            Activate(host, pressed, x, y);
        }

        host.Invalidate(false);
        return true;
    }

    /// <summary>Handles a middle or right press: a tab's own action first, then a right press opens the context menu under it.</summary>
    /// <param name="host">The host.</param>
    /// <param name="x">The press's x.</param>
    /// <param name="y">The press's y.</param>
    /// <param name="buttons">The buttons held.</param>
    /// <returns><see langword="true"/> when the press was used.</returns>
    private static bool AlternatePress(ElementHost host, double x, double y, PointerButtons buttons) =>
        TabStrip.AlternatePress(host, x, y, buttons)
        || ((buttons & PointerButtons.Right) != 0 && host.OpenList is null && ElementContextMenus.OpenAt(host, x, y));

    /// <summary>Handles a key going down.</summary>
    /// <param name="host">The host.</param>
    /// <param name="key">The key.</param>
    /// <param name="held">The modifiers held.</param>
    /// <returns><see langword="true"/> when the tree used the key.</returns>
    private static bool UseKey(ElementHost host, Key key, KeyModifiers held)
    {
        if (FirstKey(host, key, held))
        {
            return true;
        }

        if (key == Key.Tab || ((held & KeyModifiers.Control) != 0 && key is Key.PageDown or Key.PageUp))
        {
            return Navigate(host, key, held);
        }

        if (host.Focused is { } focused && IsUsable(focused) && FocusedKey(host, focused, key, held))
        {
            host.FocusVisible = true;
            host.Invalidate(false);
            return true;
        }

        return WindowKey(host, key, held);
    }

    /// <summary>Lets a shortcut field record the key before a menu can take it as its shortcut, then lets the menus have it.</summary>
    /// <param name="host">The host.</param>
    /// <param name="key">The key.</param>
    /// <param name="held">The modifiers held.</param>
    /// <returns><see langword="true"/> when a shortcut field, a menu or the tab close keys used the key.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool FirstKey(ElementHost host, Key key, KeyModifiers held) =>
        ElementShortcuts.Record(host, key, held)
        || ElementRangeSliders.Tab(host, key, held)
        || ElementRichLabels.Tab(host, key, held)
        || MenuKey(host, key, held)
        || TabStrip.CloseKey(host, key, held);

    /// <summary>
    /// Chooses the menu item whose shortcut a function key is, alone or with Shift. An open menu or list keeps every key, a
    /// shortcut field records it first, and Shift+F10 opens the context menu of what has the keyboard when it has one.
    /// </summary>
    /// <param name="host">The host.</param>
    /// <param name="key">The key.</param>
    /// <param name="held">The modifiers held.</param>
    /// <returns><see langword="true"/> when a menu was opened or an item was chosen.</returns>
    private static bool FunctionShortcut(ElementHost host, Key key, KeyModifiers held) =>
        IsFunctionKey(key, held)
        && !host.IsMenuOpen
        && host.OpenList is null
        && host.Focused is not ShortcutField { IsEnabled: true }
        && (ElementContextMenus.OpenForKey(host, key, held) || ElementMenus.Shortcut(host, key, held));

    /// <summary>Gets whether a key is a function key, alone or with Shift.</summary>
    /// <param name="key">The key.</param>
    /// <param name="held">The modifiers held.</param>
    /// <returns><see langword="true"/> for F1 to F12 with no modifier but Shift.</returns>
    private static bool IsFunctionKey(Key key, KeyModifiers held) =>
        (key is Key.F2 or (>= Key.F3 and <= Key.F10) or Key.F5 or Key.F11 or (>= Key.F1 and <= Key.F12)) && (held & ~KeyModifiers.Shift) == KeyModifiers.None;

    /// <summary>
    /// Chooses the menu item whose shortcut a key is that types nothing and that nothing else used, such as Delete or Escape,
    /// alone or with Shift.
    /// </summary>
    /// <param name="host">The host.</param>
    /// <param name="key">The key.</param>
    /// <param name="held">The modifiers held.</param>
    /// <returns><see langword="true"/> when an item was chosen.</returns>
    private static bool UnusedKeyShortcut(ElementHost host, Key key, KeyModifiers held) =>
        (held & ~KeyModifiers.Shift) == KeyModifiers.None && TypesNothing(key) && ElementMenus.Shortcut(host, key, held);

    /// <summary>
    /// Gets whether a key that is not a function key or Tab writes no character: the arrows, the page keys, Home, End, Enter,
    /// Escape, Delete, Backspace, Menu and Insert.
    /// </summary>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> for those keys, not for Space, the letters, digits, signs or punctuation.</returns>
    private static bool TypesNothing(Key key) => key is (>= Key.Left and <= Key.Back) or Key.Menu or Key.Insert;

    /// <summary>
    /// Chooses the menu item whose shortcut a Control or Alt key is. A focused text input that edits with the key keeps it
    /// instead, and the key counts as used either way.
    /// </summary>
    /// <param name="host">The host.</param>
    /// <param name="key">The key.</param>
    /// <param name="held">The modifiers held.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    private static bool ChordShortcut(ElementHost host, Key key, KeyModifiers held)
    {
        if (ElementMenus.ShortcutItem(host, key, held) is not { } item)
        {
            return false;
        }

        if (!Edits(host, key, held))
        {
            item.Click();
        }

        return true;
    }

    /// <summary>Lets the focused text input use one of its editing keys.</summary>
    /// <param name="host">The host.</param>
    /// <param name="key">The key.</param>
    /// <param name="held">The modifiers held.</param>
    /// <returns><see langword="true"/> when a text input used the key.</returns>
    private static bool Edits(ElementHost host, Key key, KeyModifiers held)
    {
        if (host.Focused is not { } focused
            || focused is not (TextField or NumberBox)
            || !IsUsable(focused)
            || !IsEditingKey(key, held, host.Conventions.Word)
            || !FocusedKey(host, focused, key, held))
        {
            return false;
        }

        host.FocusVisible = true;
        host.Invalidate(false);
        return true;
    }

    /// <summary>
    /// Gets whether a chord is one text inputs edit with: Control with A, C, X or V, or Control or the word modifier with an arrow,
    /// Home, End, Backspace or Delete.
    /// </summary>
    /// <param name="key">The key.</param>
    /// <param name="held">The modifiers held.</param>
    /// <param name="word">The platform's modifier for moving by word.</param>
    /// <returns><see langword="true"/> for an editing chord.</returns>
    private static bool IsEditingKey(Key key, KeyModifiers held, KeyModifiers word) => key switch
    {
        Key.A or Key.C or Key.X or Key.V => held == KeyModifiers.Control,
        (>= Key.Left and <= Key.Down) or Key.Home or Key.End or Key.Delete or Key.Back => (held & ~(KeyModifiers.Shift | KeyModifiers.Control | word)) == KeyModifiers.None,
        _ => false,
    };

    /// <summary>
    /// Opens the context menu for the Menu key or Shift+F10, the menu bar for F10, and chooses the menu item whose shortcut a
    /// Control or Alt key is.
    /// </summary>
    /// <param name="host">The host.</param>
    /// <param name="key">The key.</param>
    /// <param name="held">The modifiers held.</param>
    /// <returns><see langword="true"/> when a menu used the key.</returns>
    private static bool MenuKey(ElementHost host, Key key, KeyModifiers held)
    {
        if (ElementContextMenus.OpenForKey(host, key, held))
        {
            return true;
        }

        var chord = (held & (KeyModifiers.Control | KeyModifiers.Alt)) != 0;

        // A shortcut written on an item wins over a title's access key with the same keys.
        return key == Key.F10 && !chord
            ? ElementMenus.OpenFirst(host)
            : chord && (ChordShortcut(host, key, held) || (held == KeyModifiers.Alt && ElementMenus.OpenByAccessKey(host, key)));
    }

    /// <summary>Moves the keyboard with Tab, or turns tab pages with Control+Tab, Control+PageDown and their reverses.</summary>
    /// <param name="host">The host.</param>
    /// <param name="key">The key.</param>
    /// <param name="held">The modifiers held.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    private static bool Navigate(ElementHost host, Key key, KeyModifiers held)
    {
        var backwards = key == Key.PageUp || (held & KeyModifiers.Shift) != 0;
        if ((held & KeyModifiers.Control) != 0)
        {
            return TabStrip.Cycle(host.Focused ?? host.InputRoot, backwards);
        }

        var moved = MoveFocus(host, backwards);
        ElementRangeSliders.Entered(host.Focused, backwards);
        ElementRichLabels.Entered(host.Focused, backwards);
        return moved;
    }

    /// <summary>
    /// Handles the keys that act on the whole window: Escape closes a popup or a dialog, Enter presses the default button, and a
    /// key nothing else used chooses the menu item it is the shortcut of.
    /// </summary>
    /// <param name="host">The host.</param>
    /// <param name="key">The key.</param>
    /// <param name="held">The modifiers held.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    private static bool WindowKey(ElementHost host, Key key, KeyModifiers held)
    {
        if (key == Key.Escape && host.HoverCard is not null)
        {
            host.CloseHoverCard();
            return true;
        }

        if (key == Key.Escape && host.Popup is not null)
        {
            host.ClosePopup(PopupDismissal.Escape);
            return true;
        }

        if (key == Key.Escape && host.Dialog is { } dialog)
        {
            dialog.Close();
            return true;
        }

        return (key == Key.Enter && PressDefault(host.InputRoot)) || UnusedKeyShortcut(host, key, held);
    }

    /// <summary>Lets the control the keyboard is on use a key.</summary>
    /// <param name="host">The host.</param>
    /// <param name="focused">The control.</param>
    /// <param name="key">The key.</param>
    /// <param name="held">The modifiers held.</param>
    /// <returns><see langword="true"/> when the control used the key.</returns>
    private static bool FocusedKey(ElementHost host, IElement focused, Key key, KeyModifiers held) => focused switch
    {
        Button button when key is Key.Space or Key.Enter => Do(button.Click),
        CheckBox check when key == Key.Space => Do(check.Toggle),
        RadioButton radio => RadioKey(host, radio, key),
        Slider slider => SliderKey(slider, key),
        ComboBox combo => ComboKey(host, combo, key, held),
        TextField field => FieldKey(host, field, key, held),
        ListView list => ElementScrolling.ListKey(host, list, key),
        TabView tabs => TabStrip.Key(tabs, key),
        _ => ElementKinds.Key(host, focused, key, held),
    };

    /// <summary>Handles a key on a radio button: Space chooses it, the arrow keys choose the next or previous of its set.</summary>
    /// <param name="host">The host.</param>
    /// <param name="radio">The radio button.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    private static bool RadioKey(ElementHost host, RadioButton radio, Key key)
    {
        if (key == Key.Space)
        {
            return Do(radio.Choose);
        }

        var step = key switch
        {
            Key.Down or Key.Right => 1,
            Key.Up or Key.Left => -1,
            _ => 0,
        };
        if (step == 0 || radio.Parent is not IPanel panel || SiblingRadio(panel, radio, step) is not { } next)
        {
            return false;
        }

        next.Choose();
        host.Focused = next;
        return true;
    }

    /// <summary>Finds the next usable radio button of the same set in a panel, wrapping at the ends.</summary>
    /// <param name="panel">The panel.</param>
    /// <param name="radio">The radio button to start from.</param>
    /// <param name="step">1 for the next, -1 for the previous.</param>
    /// <returns>The radio button, or <see langword="null"/> when the set has no other.</returns>
    private static RadioButton? SiblingRadio(IPanel panel, RadioButton radio, int step)
    {
        var children = panel.Children;

        // The radio button is the panel's child, so the search always stops on it.
        var start = 0;
        while (children[start] != radio)
        {
            start++;
        }

        for (var n = 1; n < children.Count; n++)
        {
            var i = (((start + (n * step)) % children.Count) + children.Count) % children.Count;
            if (children[i] is RadioButton other && IsUsable(other) && string.Equals(other.GroupName, radio.GroupName, StringComparison.Ordinal))
            {
                return other;
            }
        }

        return null;
    }

    /// <summary>Handles a key on a slider: arrows step, page keys step ten times, Home and End go to the ends.</summary>
    /// <param name="slider">The slider.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    private static bool SliderKey(Slider slider, Key key)
    {
        var step = slider.Step > 0 ? slider.Step : slider.PageStep;
        double? value = key switch
        {
            Key.Right or Key.Up => slider.Value + step,
            Key.Left or Key.Down => slider.Value - step,
            Key.PageUp => slider.Value + slider.PageStep,
            Key.PageDown => slider.Value - slider.PageStep,
            Key.Home => slider.Minimum,
            Key.End => slider.Maximum,
            _ => null,
        };
        if (value is not { } chosen)
        {
            return false;
        }

        slider.Change(chosen);
        return true;
    }

    /// <summary>Handles a key on a closed combo box: Space or Alt+Down opens it, Up and Down choose the item before or after.</summary>
    /// <param name="host">The host.</param>
    /// <param name="combo">The combo box.</param>
    /// <param name="key">The key.</param>
    /// <param name="held">The modifiers held.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    private static bool ComboKey(ElementHost host, ComboBox combo, Key key, KeyModifiers held)
    {
        if (key == Key.Space || (key == Key.Down && (held & KeyModifiers.Alt) != 0))
        {
            ElementDropDowns.Open(host, combo);
            return true;
        }

        var step = key switch
        {
            Key.Down => 1,
            Key.Up => -1,
            _ => 0,
        };
        if (step == 0 || combo.Items.Count == 0)
        {
            return false;
        }

        combo.Choose(Math.Clamp(combo.SelectedIndex + step, 0, combo.Items.Count - 1));
        return true;
    }

    /// <summary>Handles typed text: inserts it at the caret of the field the keyboard is on.</summary>
    /// <param name="host">The host.</param>
    /// <param name="code">The character's code point.</param>
    /// <returns><see langword="true"/> when the text went into a field.</returns>
    private static bool Insert(ElementHost host, uint code)
    {
        if (host.Focused is not { } focused || !IsUsable(focused) || code < FirstPrintable || code == DeleteCharacter)
        {
            return false;
        }

        if (focused is not TextField field)
        {
            return ElementKinds.Type(focused, new(code));
        }

        ElementTextInput.Insert(field, new(code));
        ElementSuggestions.Update(host, field);
        return true;
    }

    /// <summary>Does what a click on a control does.</summary>
    /// <param name="host">The host.</param>
    /// <param name="element">The control.</param>
    /// <param name="x">Where the click came up, across.</param>
    /// <param name="y">Where the click came up, down.</param>
    private static void Activate(ElementHost host, IElement element, double x, double y)
    {
        switch (element)
        {
            case Button button:
            {
                button.Click();
                break;
            }

            case CheckBox check:
            {
                check.Toggle();
                break;
            }

            case RadioButton radio:
            {
                radio.Choose();
                break;
            }

            case ComboBox combo:
            {
                ElementDropDowns.Open(host, combo);
                break;
            }

            default:
            {
                ElementKinds.Click(host, element, x, y);
                break;
            }
        }
    }

    /// <summary>Presses the first usable default button of a tree.</summary>
    /// <param name="element">The tree.</param>
    /// <returns><see langword="true"/> when a default button was pressed.</returns>
    private static bool PressDefault(IElement element)
    {
        if (element is Button { IsDefault: true } button && IsUsable(button))
        {
            button.Click();
            return true;
        }

        if (element is not IPanel panel)
        {
            return false;
        }

        var children = panel.Children;
        for (var i = 0; i < children.Count; i++)
        {
            if (PressDefault(children[i]))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Gets whether a panel takes the pointer itself rather than passing it to a child: a menu item or menu button, whose children are
    /// its menu, a tab view's strip, an expander's heading or a split view's divider.
    /// </summary>
    /// <param name="look">The look.</param>
    /// <param name="element">The element.</param>
    /// <param name="x">The point's x.</param>
    /// <param name="y">The point's y.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    private static bool TakesPointerItself(ControlLook look, IElement element, double x, double y) =>
        element is MenuItem or MenuButton
        || (element is TabView tabs && TabStrip.Bounds(look, tabs).Contains(x, y))
        || ElementPanels.HandleOf(look, element).Contains(x, y);

    /// <summary>Finds the innermost shown element under a point that is not a panel, or a tab view's strip.</summary>
    /// <param name="look">The look.</param>
    /// <param name="element">The tree.</param>
    /// <param name="x">The point's x.</param>
    /// <param name="y">The point's y.</param>
    /// <returns>The element, or <see langword="null"/>.</returns>
    private static IElement? HitTest(ControlLook look, IElement element, double x, double y)
    {
        if (!element.IsVisible || !element.Bounds.Contains(x, y))
        {
            return null;
        }

        if (TakesPointerItself(look, element, x, y))
        {
            return element;
        }

        if (element is not IPanel panel)
        {
            return element;
        }

        var children = panel.Children;
        for (var i = children.Count - 1; i >= 0; i--)
        {
            if (ElementPanels.Shows(panel, children[i]) && HitTest(look, children[i], x, y) is { } hit)
            {
                return hit;
            }
        }

        return null;
    }

    /// <summary>Walks a tree in keyboard order, noting the controls around the current one.</summary>
    /// <param name="element">The tree.</param>
    /// <param name="walk">What the walk has found.</param>
    private static void Walk(IElement element, FocusWalk walk)
    {
        if (element is MenuBar)
        {
            // A menu bar is reached with Alt or F10, never with Tab.
            return;
        }

        if (element is TabView tabs)
        {
            // The strip takes the keyboard, then the open page's controls; closed pages are skipped.
            Visit(element, walk);
            if (tabs.SelectedPage is { } page)
            {
                Walk(page, walk);
            }

            return;
        }

        if (element is not IPanel panel)
        {
            Visit(element, walk);
            return;
        }

        if (ElementKinds.TakesKeyboard(panel))
        {
            // An expander's heading or a split view's divider comes before what it holds.
            Visit(panel, walk);
        }

        if (!ElementPanels.IsOpen(panel))
        {
            return;
        }

        var children = panel.Children;
        for (var i = 0; i < children.Count; i++)
        {
            if (ElementPanels.Shows(panel, children[i]))
            {
                Walk(children[i], walk);
            }
        }
    }

    /// <summary>Notes one control in a walk in keyboard order.</summary>
    /// <param name="element">The control.</param>
    /// <param name="walk">What the walk has found.</param>
    private static void Visit(IElement element, FocusWalk walk)
    {
        if (element == walk.Current)
        {
            walk.Passed = true;
            return;
        }

        if (!IsFocusable(element))
        {
            return;
        }

        walk.First ??= element;
        walk.Last = element;
        if (walk.Passed)
        {
            walk.After ??= element;
        }
        else
        {
            walk.Before = element;
        }
    }

    /// <summary>Gets the character nearest a point across a text field.</summary>
    /// <param name="look">The look.</param>
    /// <param name="field">The field.</param>
    /// <param name="x">The point's x.</param>
    /// <returns>The caret position.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int IndexAt(ControlLook look, TextField field, double x) =>
        field.Composed.TextIndexOf(ElementTextArea.Nearest(look, field.Composed.Text, x - TextFieldPainter.TextArea(look, ElementTextInput.BoxOf(look, field)).X + field.Scroll));

    /// <summary>Gets the character nearest a point in a text field, down the lines of a multi-line field or across a single line.</summary>
    /// <param name="look">The look.</param>
    /// <param name="field">The field.</param>
    /// <param name="x">The point's x.</param>
    /// <param name="y">The point's y.</param>
    /// <returns>The caret position.</returns>
    private static int CaretAt(ControlLook look, TextField field, double x, double y) =>
        field.Kind == TextFieldKind.MultiLine ? ElementTextArea.IndexAt(look, field, x, y) : IndexAt(look, field, x);

    /// <summary>Lets a text field use a key: a multi-line field moves between its lines first, then every field edits.</summary>
    /// <param name="host">The host.</param>
    /// <param name="field">The field.</param>
    /// <param name="key">The key.</param>
    /// <param name="held">The modifiers held.</param>
    /// <returns><see langword="true"/> when the field used the key.</returns>
    private static bool FieldKey(ElementHost host, TextField field, Key key, KeyModifiers held)
    {
        if (ElementSuggestions.Key(host, field, key) || (field.Kind == TextFieldKind.MultiLine && ElementTextArea.Key(host.Look, field, key, held, host.Conventions)))
        {
            return true;
        }

        var text = field.Text;
        var used = ElementTextInput.Key(field, key, held, host.Clipboard, host.Conventions);
        if (!ReferenceEquals(text, field.Text))
        {
            ElementSuggestions.Update(host, field);
        }

        return used || (key == Key.Enter && field.Submit());
    }

    /// <summary>Runs an action and reports the key used.</summary>
    /// <param name="action">The action.</param>
    /// <returns><see langword="true"/>.</returns>
    private static bool Do(Action action)
    {
        action();
        return true;
    }
}
