// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Builds, draws and drives the toast that has an action. The action is a button the host owns, so it takes the keyboard, is
/// named and pressed by screen readers, and is drawn as a link. F6 moves the keyboard to it and back; Enter or Space presses it;
/// Escape takes the toast down. The toast stays while the pointer is over it or the keyboard is on it.
/// </summary>
public static class ElementToasts
{
    /// <summary>Makes a toast, with its action's region and button when it has one.</summary>
    /// <param name="host">The host the toast is shown in.</param>
    /// <param name="text">What it says.</param>
    /// <param name="kind">Its kind.</param>
    /// <param name="duration">How long it stays.</param>
    /// <param name="action">The button that is its action, or <see langword="null"/> for a toast with none.</param>
    /// <returns>The toast.</returns>
    public static ToastNote Make(ElementHost host, string text, InfoKind kind, TimeSpan duration, Button? action)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(text);
        var note = new ToastNote(text, kind, host.Time.GetTimestamp(), duration);
        if (action is null)
        {
            return note;
        }

        var region = new StatusBar { ToolTip = text };
        region.Add(action);
        region.ElementState.Parent = host.Content;
        return note with { ActionText = action.Text, Region = region, Action = action };
    }

    /// <summary>Lets go of a toast's region and button: the keyboard and pointer leave them, readers forget them, and the button's signal completes.</summary>
    /// <param name="host">The host.</param>
    /// <param name="toast">The toast being taken down.</param>
    public static void Close(ElementHost host, ToastNote toast)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(toast);
        if (toast.Region is not { } region)
        {
            return;
        }

        if (host.Focused == toast.Action)
        {
            host.Focused = host.ToastReturn;
        }

        host.Hovered = host.Hovered == toast.Action ? null : host.Hovered;
        host.Pressed = host.Pressed == toast.Action ? null : host.Pressed;
        host.ToastReturn = null;
        host.ToastHovered = false;
        host.Reader?.DetachBranch(region);
        region.Dispose();
    }

    /// <summary>Gets whether the pointer or the keyboard is on a toast's action, which keeps the toast up.</summary>
    /// <param name="host">The host.</param>
    /// <param name="toast">The toast.</param>
    /// <returns><see langword="true"/> for a toast with an action that is being used.</returns>
    public static bool IsHeld(ElementHost host, ToastNote toast)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(toast);
        return toast.Action is { } action && (host.ToastHovered || host.Focused == action || host.Pressed == action);
    }

    /// <summary>Presses the toast's action, then takes the toast down.</summary>
    /// <param name="host">The host.</param>
    /// <param name="action">The action's button.</param>
    public static void Press(ElementHost host, Button action)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(action);
        action.Click();
        host.DismissToast();
    }

    /// <summary>Gets whether an element is the action of the toast shown.</summary>
    /// <param name="host">The host.</param>
    /// <param name="element">The element.</param>
    /// <returns><see langword="true"/> for the action's button.</returns>
    public static bool IsAction(ElementHost host, IElement element)
    {
        ArgumentNullException.ThrowIfNull(host);
        return host.Toast?.Action == element;
    }

    /// <summary>Draws a toast, placing its action where the pointer and screen readers find it.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="host">The host.</param>
    /// <param name="toast">The toast.</param>
    public static void Draw(IFramePass pass, ElementHost host, ToastNote toast)
    {
        ArgumentNullException.ThrowIfNull(pass);
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(toast);
        var look = host.Look;
        var bounds = ToastPainter.Bounds(look, host.Viewport, toast.Text, toast.ActionText);
        if (toast.Region is not { } region || toast.Action is not { } action)
        {
            ToastPainter.Draw(pass, look, in bounds, toast.Text, (int)toast.Kind);
            return;
        }

        region.ElementState.Bounds = bounds;
        action.ElementState.Bounds = ToastPainter.ActionBounds(look, in bounds, toast.ActionText);
        ToastPainter.Draw(pass, look, in bounds, toast.Text, (int)toast.Kind, toast.ActionText, ElementPainter.StateOf(host, action));
    }

    /// <summary>Tracks the pointer over a toast with an action.</summary>
    /// <param name="host">The host.</param>
    /// <param name="x">The pointer's x.</param>
    /// <param name="y">The pointer's y.</param>
    /// <returns><see langword="true"/> while the pointer is over the toast.</returns>
    public static bool PointerMoved(ElementHost host, double x, double y) =>
        ToastInUse(host) is { Region: { } region, Action: { } action } && Moved(host, region, action, x, y);

    /// <summary>Presses a toast's action when the press lands on it, and keeps a press anywhere else on the toast from the window under it.</summary>
    /// <param name="host">The host.</param>
    /// <param name="pointer">The pointer.</param>
    /// <returns><see langword="true"/> when the press was on the toast.</returns>
    public static bool PointerDown(ElementHost host, in PointerInput pointer) =>
        ToastInUse(host) is { Region: { } region, Action: { } action }
        && (pointer.Buttons & PointerButtons.Left) != 0
        && Down(host, region, action, pointer.X, pointer.Y);

    /// <summary>Follows a toast's action when the button comes up over it.</summary>
    /// <param name="host">The host.</param>
    /// <param name="pointer">The pointer.</param>
    /// <returns><see langword="true"/> when the action was held.</returns>
    public static bool PointerUp(ElementHost host, in PointerInput pointer) =>
        ToastInUse(host) is { Action: { } action } && (pointer.Buttons & PointerButtons.Left) != 0 && Up(host, action, pointer.X, pointer.Y);

    /// <summary>Notes that the pointer left the window, which lets a toast run out.</summary>
    /// <param name="host">The host.</param>
    public static void PointerLeft(ElementHost host)
    {
        ArgumentNullException.ThrowIfNull(host);
        host.ToastHovered = false;
    }

    /// <summary>Handles the keys for a toast with an action: F6 moves the keyboard to it and back, Enter and Space press it, Escape and Tab leave.</summary>
    /// <param name="host">The host.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    public static bool KeyDown(ElementHost host, in KeyInput key) =>
        ToastInUse(host) is { Action: { } action } && UseKey(host, action, key.Key, key.Held);

    /// <summary>Gets the toast with an action that input can reach.</summary>
    /// <param name="host">The host.</param>
    /// <returns>The toast, or <see langword="null"/>.</returns>
    private static ToastNote? ToastInUse(ElementHost host)
    {
        ArgumentNullException.ThrowIfNull(host);
        if (host.Toast is not { Region: not null, Action: not null } toast)
        {
            return null;
        }

        if (!host.IsMenuOpen && host.OpenList is null && host.Popup is null && host.Dialog is null)
        {
            return toast;
        }

        // A menu, list, popup or dialog owns the input while it is open, and a pointer over the toast no longer holds it.
        host.ToastHovered = false;
        return null;
    }

    /// <summary>Tracks the pointer over the toast and its action.</summary>
    /// <param name="host">The host.</param>
    /// <param name="region">The toast's region.</param>
    /// <param name="action">The action's button.</param>
    /// <param name="x">The pointer's x.</param>
    /// <param name="y">The pointer's y.</param>
    /// <returns><see langword="true"/> while the pointer is over the toast.</returns>
    private static bool Moved(ElementHost host, StatusBar region, Button action, double x, double y)
    {
        var inside = region.Bounds.Contains(x, y);
        var changed = host.ToastHovered != inside;
        host.ToastHovered = inside;
        if (!inside)
        {
            if (changed)
            {
                host.Invalidate(false);
            }

            return false;
        }

        IElement? over = action.Bounds.Contains(x, y) ? action : null;
        if (host.Hovered != over)
        {
            ElementInput.LeaveHovered(host);
            host.Hovered = over;
            host.ToolTipShown = false;
            changed = true;
        }

        if (changed)
        {
            host.Invalidate(false);
        }

        return true;
    }

    /// <summary>Presses the action when the press lands on it; a press anywhere else on the toast is kept from the window under it.</summary>
    /// <param name="host">The host.</param>
    /// <param name="region">The toast's region.</param>
    /// <param name="action">The action's button.</param>
    /// <param name="x">The press's x.</param>
    /// <param name="y">The press's y.</param>
    /// <returns><see langword="true"/> when the press was on the toast.</returns>
    private static bool Down(ElementHost host, StatusBar region, Button action, double x, double y)
    {
        if (!region.Bounds.Contains(x, y))
        {
            return false;
        }

        if (action.Bounds.Contains(x, y))
        {
            host.Pressed = action;
            host.Hovered = action;
            host.Invalidate(false);
        }

        return true;
    }

    /// <summary>Follows the action when the button comes up over the action it went down on.</summary>
    /// <param name="host">The host.</param>
    /// <param name="action">The action's button.</param>
    /// <param name="x">The pointer's x.</param>
    /// <param name="y">The pointer's y.</param>
    /// <returns><see langword="true"/> when the action was held.</returns>
    private static bool Up(ElementHost host, Button action, double x, double y)
    {
        if (host.Pressed != action)
        {
            return false;
        }

        host.Pressed = null;
        if (action.Bounds.Contains(x, y))
        {
            Press(host, action);
        }
        else
        {
            host.Invalidate(false);
        }

        return true;
    }

    /// <summary>Handles the keys for the toast: F6 moves the keyboard to it and back, Enter and Space press the action, Escape and Tab leave.</summary>
    /// <param name="host">The host.</param>
    /// <param name="action">The action's button.</param>
    /// <param name="key">The key.</param>
    /// <param name="held">The modifiers held.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    private static bool UseKey(ElementHost host, Button action, Key key, KeyModifiers held)
    {
        if (key == Key.F6 && held == KeyModifiers.None)
        {
            return host.Focused == action ? Leave(host) : Enter(host, action);
        }

        if (host.Focused != action)
        {
            return false;
        }

        switch (key)
        {
            case Key.Enter or Key.Space:
            {
                Press(host, action);
                return true;
            }

            case Key.Escape:
            {
                host.DismissToast();
                return true;
            }

            case Key.Tab:
            {
                return Leave(host);
            }

            default:
            {
                return false;
            }
        }
    }

    /// <summary>Moves the keyboard to the toast's action, remembering where it was.</summary>
    /// <param name="host">The host.</param>
    /// <param name="action">The action's button.</param>
    /// <returns><see langword="true"/>.</returns>
    private static bool Enter(ElementHost host, Button action)
    {
        host.ToastReturn = host.Focused;
        host.Focus(action);
        return true;
    }

    /// <summary>Gives the keyboard back to where it was before the toast took it.</summary>
    /// <param name="host">The host.</param>
    /// <returns><see langword="true"/>.</returns>
    private static bool Leave(ElementHost host)
    {
        host.Focus(host.ToastReturn);
        host.ToastReturn = null;
        return true;
    }
}
