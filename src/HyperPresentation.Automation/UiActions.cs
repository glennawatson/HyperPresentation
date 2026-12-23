// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Text;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Automation;

/// <summary>
/// The tries of the steps that use an element: each finds the one element its locator names, checks that a person could use it now,
/// and gives the window the same input a person would. A try that cannot go ahead says why and is made again later.
/// </summary>
/// <remarks>Internal: the way steps are tried is not part of what a test depends on.</remarks>
internal static class UiActions
{
    /// <summary>The most elements a message about too many matches names.</summary>
    private const int MostNamed = 3;

    /// <summary>The share of a box's side that reaches its middle.</summary>
    private const double Half = 0.5;

    /// <summary>Finds the one element a locator names.</summary>
    /// <param name="locator">The locator.</param>
    /// <param name="memo">Told when nothing matches.</param>
    /// <returns>The element, or <see langword="null"/> when nothing matches yet.</returns>
    /// <exception cref="InvalidOperationException">More than one element matches.</exception>
    internal static AccessibleNode? One(UiLocator locator, UiStepMemo memo)
    {
        var found = locator.Page.Find(locator);
        if (found.Count == 1)
        {
            return found[0];
        }

        if (found.Count == 0)
        {
            memo.Reason = "nothing matches";
            return null;
        }

        var named = new StringBuilder();
        for (var i = 0; i < found.Count && i < MostNamed; i++)
        {
            _ = named.Append(i == 0 ? string.Empty : ", ").Append(UiTreeOutline.Describe(found[i]));
        }

        throw new InvalidOperationException(
            $"{locator.Describe()} matches {found.Count} elements ({named}{(found.Count > MostNamed ? ", ..." : string.Empty)}). Narrow the locator, or choose one with First, Last or Nth.");
    }

    /// <summary>Clicks the middle of an element once.</summary>
    /// <param name="locator">The locator.</param>
    /// <param name="memo">What the step remembers.</param>
    /// <param name="button">The button.</param>
    /// <param name="held">The modifier keys held.</param>
    /// <returns>How the try ended.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static UiOutcome Click(UiLocator locator, UiStepMemo memo, PointerButtons button, KeyModifiers held) => Click(locator, memo, new(button, held, 1));

    /// <summary>Clicks the middle of an element, as many times as asked with no pause between.</summary>
    /// <param name="locator">The locator.</param>
    /// <param name="memo">What the step remembers.</param>
    /// <param name="clicks">The button, the modifier keys held and how many times.</param>
    /// <returns>How the try ended.</returns>
    internal static UiOutcome Click(UiLocator locator, UiStepMemo memo, UiClicks clicks)
    {
        if (Aim(locator, memo) is not { } at)
        {
            return UiOutcome.Retry;
        }

        var window = locator.Page.Platform;
        locator.Page.Pointer = at;
        window.SendPointerMove(new(at.X, at.Y, PointerButtons.None, clicks.Held));
        for (var i = 0; i < clicks.Count; i++)
        {
            window.SendPointerDown(new(at.X, at.Y, clicks.Button, clicks.Held));
            window.SendPointerUp(new(at.X, at.Y, clicks.Button, clicks.Held));
        }

        return UiOutcome.Acted;
    }

    /// <summary>Moves the pointer to the middle of an element.</summary>
    /// <param name="locator">The locator.</param>
    /// <param name="memo">What the step remembers.</param>
    /// <returns>How the try ended.</returns>
    internal static UiOutcome Hover(UiLocator locator, UiStepMemo memo)
    {
        if (Aim(locator, memo) is not { } at)
        {
            return UiOutcome.Retry;
        }

        locator.Page.Pointer = at;
        locator.Page.Platform.SendPointerMove(new(at.X, at.Y, PointerButtons.None, KeyModifiers.None));
        return UiOutcome.Acted;
    }

    /// <summary>Turns the wheel with the pointer over the middle of an element.</summary>
    /// <param name="locator">The locator.</param>
    /// <param name="memo">What the step remembers.</param>
    /// <param name="left">Notches to the left.</param>
    /// <param name="up">Notches up.</param>
    /// <returns>How the try ended.</returns>
    internal static UiOutcome Scroll(UiLocator locator, UiStepMemo memo, double left, double up)
    {
        if (Hover(locator, memo) == UiOutcome.Retry)
        {
            return UiOutcome.Retry;
        }

        locator.Page.Platform.SendScroll(new(left, up, KeyModifiers.None));
        return UiOutcome.Acted;
    }

    /// <summary>Gives an element the keyboard.</summary>
    /// <param name="locator">The locator.</param>
    /// <param name="memo">What the step remembers.</param>
    /// <returns>How the try ended.</returns>
    internal static UiOutcome Focus(UiLocator locator, UiStepMemo memo) =>
        Usable(locator, memo) is { } node && TakeKeyboard(locator.Page, node, memo) ? UiOutcome.Acted : UiOutcome.Retry;

    /// <summary>Gives an element the keyboard and presses a key.</summary>
    /// <param name="locator">The locator.</param>
    /// <param name="memo">What the step remembers.</param>
    /// <param name="key">The key.</param>
    /// <param name="held">The modifier keys held.</param>
    /// <returns>How the try ended.</returns>
    internal static UiOutcome Press(UiLocator locator, UiStepMemo memo, Key key, KeyModifiers held)
    {
        if (Focus(locator, memo) == UiOutcome.Retry)
        {
            return UiOutcome.Retry;
        }

        SendKey(locator.Page.Platform, key, held);
        return UiOutcome.Acted;
    }

    /// <summary>Gives an element the keyboard and types text at its cursor.</summary>
    /// <param name="locator">The locator.</param>
    /// <param name="memo">What the step remembers.</param>
    /// <param name="text">The text.</param>
    /// <returns>How the try ended.</returns>
    internal static UiOutcome Type(UiLocator locator, UiStepMemo memo, string text)
    {
        if (Focus(locator, memo) == UiOutcome.Retry)
        {
            return UiOutcome.Retry;
        }

        SendText(locator.Page.Platform, text);
        return UiOutcome.Acted;
    }

    /// <summary>Replaces the text of anything a person can type text into, by selecting it all and typing over it.</summary>
    /// <param name="locator">The locator.</param>
    /// <param name="memo">What the step remembers.</param>
    /// <param name="text">The text the element is to hold.</param>
    /// <returns>How the try ended.</returns>
    /// <exception cref="InvalidOperationException">The element takes no text.</exception>
    internal static UiOutcome Fill(UiLocator locator, UiStepMemo memo, string text)
    {
        if (Usable(locator, memo) is not { } node)
        {
            return UiOutcome.Retry;
        }

        if (!TakesText(node))
        {
            throw new InvalidOperationException($"{UiTreeOutline.Describe(node)} takes no text, so it cannot be filled.");
        }

        if ((node.States & AccessibleStates.ReadOnly) != 0)
        {
            memo.Reason = "it is read-only";
            return UiOutcome.Retry;
        }

        var page = locator.Page;
        var element = page.Tree.ElementOf(node.Id);
        if (EditorOf(element) is { } editor)
        {
            page.Window.Host.Focus(element);

            // The selection is made on the field itself: the key that selects everything is one an app can change.
            editor.Select(0, editor.Text.Length);
            Replace(page.Platform, text, editor.SelectionLength > 0);
            return UiOutcome.Acted;
        }

        if (!TakeKeyboard(page, node, memo))
        {
            return UiOutcome.Retry;
        }

        // An editor the app draws itself keeps its own text, so it is asked to select it all as a person asks.
        SendKey(page.Platform, Key.A, KeyModifiers.Control);
        Replace(page.Platform, text, true);
        return UiOutcome.Acted;
    }

    /// <summary>Determines whether a person can type text into an element: readers are told it is editable, or it publishes its text.</summary>
    /// <param name="node">The element.</param>
    /// <returns><see langword="true"/> when it takes text.</returns>
    internal static bool TakesText(AccessibleNode node) => (node.States & AccessibleStates.Editable) != 0 || node.Text is not null;

    /// <summary>Gets the text field that holds the text of a control, when the toolkit keeps one for it.</summary>
    /// <param name="element">The control.</param>
    /// <returns>The field: a text field itself, a number box's editor, or <see langword="null"/> for anything else.</returns>
    internal static TextField? EditorOf(IElement? element) => element switch
    {
        TextField field => field,
        NumberBox number => number.Editor,
        _ => null,
    };

    /// <summary>
    /// Chooses an item of a drop-down list by its words, as a person does: a click on the box opens the list, the wheel brings the
    /// item's row into sight, and a click on the row chooses it. Each try does the next of these.
    /// </summary>
    /// <param name="locator">The locator.</param>
    /// <param name="memo">What the step remembers.</param>
    /// <param name="item">The item's words.</param>
    /// <returns>How the try ended.</returns>
    /// <exception cref="InvalidOperationException">The element is not a drop-down list.</exception>
    internal static UiOutcome Select(UiLocator locator, UiStepMemo memo, string item)
    {
        if (Usable(locator, memo) is not { } node)
        {
            return UiOutcome.Retry;
        }

        if (locator.Page.Tree.ElementOf(node.Id) is not ComboBox combo)
        {
            throw new InvalidOperationException($"{UiTreeOutline.Describe(node)} is not a drop-down list, so no item of it can be chosen.");
        }

        var index = IndexOf(combo.Items, item);
        if (index < 0)
        {
            memo.Reason = $"it has no item \"{item}\"";
            return UiOutcome.Retry;
        }

        var page = locator.Page;
        var host = page.Window.Host;
        if (!ReferenceEquals(host.OpenList, combo))
        {
            if (combo.SelectedIndex == index)
            {
                return UiOutcome.Done;
            }

            // A click on the box opens its list; the tries after it find the row and click that.
            if (Click(locator, memo, PointerButtons.Left, KeyModifiers.None) == UiOutcome.Acted)
            {
                memo.Reason = "its list has not opened yet";
            }

            return UiOutcome.Retry;
        }

        var window = page.Platform;
        if (ElementDropDowns.RowBounds(host, combo, index) is not { } row)
        {
            // The wheel turns the list under the pointer, so the pointer goes over the list first.
            page.Pointer = MiddleOf(ElementDropDowns.BoundsOf(host, combo));
            window.SendPointerMove(new(page.Pointer.X, page.Pointer.Y, PointerButtons.None, KeyModifiers.None));
            window.SendScroll(new(0, ElementDropDowns.NotchesToShow(host, combo, index), KeyModifiers.None));
            memo.Reason = "its list is scrolling to the item";
            return UiOutcome.Retry;
        }

        page.Pointer = MiddleOf(row);
        window.SendPointerMove(new(page.Pointer.X, page.Pointer.Y, PointerButtons.None, KeyModifiers.None));
        window.SendPointerDown(new(page.Pointer.X, page.Pointer.Y, PointerButtons.Left, KeyModifiers.None));
        window.SendPointerUp(new(page.Pointer.X, page.Pointer.Y, PointerButtons.Left, KeyModifiers.None));
        memo.Reason = "the item was clicked and is not chosen";
        return UiOutcome.Retry;
    }

    /// <summary>Finds an item by its whole words in the same capitals.</summary>
    /// <param name="items">The items.</param>
    /// <param name="item">The words.</param>
    /// <returns>The item's place, or -1 when there is none.</returns>
    internal static int IndexOf(IReadOnlyList<string> items, string item)
    {
        for (var i = 0; i < items.Count; i++)
        {
            if (string.Equals(items[i], item, StringComparison.Ordinal))
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>Clicks a check box, switch or radio button unless it is already marked as asked, then waits for its mark to follow.</summary>
    /// <param name="locator">The locator.</param>
    /// <param name="memo">What the step remembers.</param>
    /// <param name="on">Whether it is to be marked.</param>
    /// <returns>How the try ended.</returns>
    internal static UiOutcome SetChecked(UiLocator locator, UiStepMemo memo, bool on)
    {
        if (One(locator, memo) is not { } node)
        {
            return UiOutcome.Retry;
        }

        if (((node.States & AccessibleStates.Checked) != 0) == on)
        {
            return UiOutcome.Done;
        }

        // One click is all a person would give it; the tries after it only look for the mark to follow.
        if (!memo.HasPressed && Click(locator, memo, PointerButtons.Left, KeyModifiers.None) == UiOutcome.Acted)
        {
            memo.HasPressed = true;
        }

        if (memo.HasPressed)
        {
            memo.Reason = "its mark did not change when it was clicked";
        }

        return UiOutcome.Retry;
    }

    /// <summary>Sets the number of an element whose value is a range, such as a slider.</summary>
    /// <param name="locator">The locator.</param>
    /// <param name="memo">What the step remembers.</param>
    /// <param name="value">The number.</param>
    /// <returns>How the try ended.</returns>
    /// <exception cref="InvalidOperationException">The element's value is not a range.</exception>
    internal static UiOutcome SetValue(UiLocator locator, UiStepMemo memo, double value)
    {
        if (Usable(locator, memo) is not { } node)
        {
            return UiOutcome.Retry;
        }

        if (node.Value is not { IsRange: true })
        {
            throw new InvalidOperationException($"{UiTreeOutline.Describe(node)} has no range of numbers, so its value cannot be set.");
        }

        if (locator.Page.Tree.SetValue(node.Id, value))
        {
            return UiOutcome.Acted;
        }

        memo.Reason = "it did not take the value";
        return UiOutcome.Retry;
    }

    /// <summary>Presses a key and lets it go.</summary>
    /// <param name="window">The window.</param>
    /// <param name="key">The key.</param>
    /// <param name="held">The modifier keys held.</param>
    internal static void SendKey(DrivenWindow window, Key key, KeyModifiers held)
    {
        window.SendKeyDown(new(key, held));
        window.SendKeyUp(new(key, held));
    }

    /// <summary>Types each character of a text.</summary>
    /// <param name="window">The window.</param>
    /// <param name="text">The text.</param>
    internal static void SendText(DrivenWindow window, string text)
    {
        foreach (var rune in text.EnumerateRunes())
        {
            window.SendText(new(rune, KeyModifiers.None));
        }
    }

    /// <summary>Says why the pointer cannot use an element at its middle.</summary>
    /// <param name="tree">The tree the element is in.</param>
    /// <param name="area">The window's drawing area on the screen, which is where the tree says its elements are.</param>
    /// <param name="node">The element.</param>
    /// <param name="moving">Whether the element was somewhere else at the last try while the window is moving things.</param>
    /// <param name="inputRoot">The number of the element that takes the pointer now, such as an open dialog, or -1 while a menu or list is open.</param>
    /// <param name="scratch">The lists the walk up the tree uses.</param>
    /// <returns>The reason, or <see langword="null"/> when it can.</returns>
    internal static string? Blocked(IAccessibleTree tree, in AccessibleBounds area, AccessibleNode node, bool moving, int inputRoot, UiSearchScratch scratch)
    {
        var bounds = node.Bounds;
        if (bounds.Width <= 0 || bounds.Height <= 0)
        {
            return "it has no size";
        }

        if (moving)
        {
            return "it is moving";
        }

        var at = MiddleOf(bounds);
        return (uint)(at.X - area.X) >= (uint)area.Width || (uint)(at.Y - area.Y) >= (uint)area.Height
            ? "it is outside the window"
            : Covered(tree, node, tree.HitTest(at.X, at.Y), inputRoot, scratch);
    }

    /// <summary>Says what keeps the pointer from an element, given the element the pointer reaches at its middle.</summary>
    /// <param name="tree">The tree the element is in.</param>
    /// <param name="node">The element.</param>
    /// <param name="hit">The number of the element the pointer reaches there.</param>
    /// <param name="inputRoot">The number of the element that takes the pointer now, such as an open dialog, or -1 while a menu or list is open.</param>
    /// <param name="scratch">The lists the walk up the tree uses.</param>
    /// <returns>The reason, or <see langword="null"/> when nothing does.</returns>
    internal static string? Covered(IAccessibleTree tree, AccessibleNode node, int hit, int inputRoot, UiSearchScratch scratch)
    {
        if (UiTreeSearch.IsWithin(tree, hit, node.Id, scratch))
        {
            return null;
        }

        if (tree.Get(hit) is not { } over)
        {
            return "nothing takes the pointer there";
        }

        if (over.Role != AccessibleRole.Window)
        {
            return $"{UiTreeOutline.Describe(over)} is in the way";
        }

        // The pointer reaches the window's own surface there: the element is one that takes no pointer itself, such as a label,
        // unless something open over the window keeps the pointer from what lies outside it.
        return UiTreeSearch.IsWithin(tree, node.Id, inputRoot, scratch) ? null : "a dialog, popup or menu is open over it";
    }

    /// <summary>Finds the one element a locator names and checks that it is enabled.</summary>
    /// <param name="locator">The locator.</param>
    /// <param name="memo">Told why the element cannot be used.</param>
    /// <returns>The element, or <see langword="null"/> when it cannot be used yet.</returns>
    private static AccessibleNode? Usable(UiLocator locator, UiStepMemo memo)
    {
        if (One(locator, memo) is not { } node)
        {
            return null;
        }

        if ((node.States & AccessibleStates.Enabled) != 0)
        {
            return node;
        }

        memo.Reason = "it is disabled";
        return null;
    }

    /// <summary>Types over what is selected, or deletes it when there is nothing to type.</summary>
    /// <param name="window">The window.</param>
    /// <param name="text">The text.</param>
    /// <param name="hasSelection">Whether anything is selected.</param>
    private static void Replace(DrivenWindow window, string text, bool hasSelection)
    {
        if (text.Length > 0)
        {
            SendText(window, text);
        }
        else if (hasSelection)
        {
            SendKey(window, Key.Delete, KeyModifiers.None);
        }
    }

    /// <summary>Gives an element the keyboard unless it has it.</summary>
    /// <param name="page">The page.</param>
    /// <param name="node">The element.</param>
    /// <param name="memo">Told when the element does not take the keyboard.</param>
    /// <returns><see langword="true"/> when the element has the keyboard.</returns>
    private static bool TakeKeyboard(UiPage page, AccessibleNode node, UiStepMemo memo)
    {
        if ((node.States & AccessibleStates.Focused) != 0 || page.Tree.Focus(node.Id))
        {
            return true;
        }

        memo.Reason = "it does not take the keyboard";
        return false;
    }

    /// <summary>
    /// Finds where the pointer goes to use an element: the middle of it, once it is scrolled into view, enabled, no longer moving,
    /// inside the window and not under something else.
    /// </summary>
    /// <param name="locator">The locator.</param>
    /// <param name="memo">Told why the element cannot take the pointer.</param>
    /// <returns>The place in the window, or <see langword="null"/> when the element cannot take the pointer yet.</returns>
    private static ScreenPoint? Aim(UiLocator locator, UiStepMemo memo)
    {
        if (Usable(locator, memo) is not { } node)
        {
            return null;
        }

        var page = locator.Page;
        if (page.Tree.ElementOf(node.Id) is { } element && ScrollIntoView(page, element))
        {
            return Refuse(memo, "it is scrolling into view");
        }

        var host = page.Window.Host;
        if (host.OpenList is { } open && page.Tree.IdOf(open) != node.Id)
        {
            // A press anywhere but on the list's own box only closes the list.
            return Refuse(memo, "a drop-down list is open over the window");
        }

        var bounds = node.Bounds;
        var moved = memo.SeenId != node.Id || memo.SeenBounds != bounds;
        memo.SeenId = node.Id;
        memo.SeenBounds = bounds;
        var inputRoot = host.IsMenuOpen ? -1 : page.Tree.IdOf(host.InputRoot);

        // The tree says where an element is on the screen, as a screen reader needs, and the pointer's place is counted from the
        // window's own corner.
        var origin = page.Platform.ScreenOrigin;
        var size = page.Platform.ClientSize;
        if (Blocked(page.Tree, new(origin.X, origin.Y, size.Width, size.Height), node, moved && host.IsAnimating, inputRoot, page.Scratch) is { } reason)
        {
            return Refuse(memo, reason);
        }

        var middle = MiddleOf(bounds);
        return new ScreenPoint(middle.X - origin.X, middle.Y - origin.Y);
    }

    /// <summary>Scrolls the views round a control so the control shows.</summary>
    /// <param name="page">The page.</param>
    /// <param name="element">The control.</param>
    /// <returns><see langword="true"/> when something scrolled, so the control's place is known only after the next frame.</returns>
    private static bool ScrollIntoView(UiPage page, IElement element)
    {
        var host = page.Window.Host;
        var waiting = page.Platform.IsFramePending;
        ElementScrolling.IntoView(host, element);
        return host.NeedsLayout || (!waiting && page.Platform.IsFramePending);
    }

    /// <summary>Gets the middle of an element.</summary>
    /// <param name="bounds">The element's box.</param>
    /// <returns>The place.</returns>
    private static ScreenPoint MiddleOf(AccessibleBounds bounds) => new(bounds.X + (bounds.Width >> 1), bounds.Y + (bounds.Height >> 1));

    /// <summary>Gets the middle of a box the controls laid out.</summary>
    /// <param name="box">The box.</param>
    /// <returns>The place.</returns>
    private static ScreenPoint MiddleOf(in LayoutRect box) => new((int)(box.X + (box.Width * Half)), (int)(box.Y + (box.Height * Half)));

    /// <summary>Records why a try cannot go ahead.</summary>
    /// <param name="memo">The step's memory.</param>
    /// <param name="reason">The reason.</param>
    /// <returns><see langword="null"/>.</returns>
    private static ScreenPoint? Refuse(UiStepMemo memo, string reason)
    {
        memo.Reason = reason;
        return null;
    }
}
