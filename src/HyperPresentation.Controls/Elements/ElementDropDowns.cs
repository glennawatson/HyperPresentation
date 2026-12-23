// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Text;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Opens, scrolls, draws and closes the list of a combo box. The list shows a screenful of rows and scrolls through the rest, and its
/// highlight stays with the pointer or the keyboard, whichever moved last.
/// </summary>
public static class ElementDropDowns
{
    /// <summary>The most rows a list shows at once, so a long one stays a short distance from its box.</summary>
    private const int MostRows = 12;

    /// <summary>How many rows a notch of the wheel moves.</summary>
    private const int RowsPerNotch = 3;

    /// <summary>The first character that is text rather than a control character.</summary>
    private const uint FirstPrintable = ' ';

    /// <summary>Opens a combo box's list with its chosen item highlighted and in sight.</summary>
    /// <param name="host">The host.</param>
    /// <param name="combo">The combo box.</param>
    public static void Open(ElementHost host, ComboBox combo)
    {
        if (combo.Items.Count == 0)
        {
            return;
        }

        host.OpenList = combo;
        host.ListScroll = default;
        host.ListHighlight = Math.Max(0, combo.SelectedIndex);

        // The chosen item opens in the middle, so the items around it show too.
        ScrollTo(host, combo, host.ListHighlight - (RowsShown(host, combo) >> 1));
        host.Invalidate(false);
    }

    /// <summary>Closes the open list.</summary>
    /// <param name="host">The host.</param>
    public static void Close(ElementHost host)
    {
        host.OpenList = null;
        host.ListHighlight = -1;
        host.ListScroll = default;
        host.Invalidate(false);
    }

    /// <summary>Gets the box of an open list: below the combo box or above it, whichever has room, showing as many rows as fit.</summary>
    /// <param name="host">The host.</param>
    /// <param name="combo">The combo box.</param>
    /// <returns>The list's box, rows inset by a gap on every side.</returns>
    public static LayoutRect BoundsOf(ElementHost host, ComboBox combo)
    {
        var look = host.Look;
        var gap = ElementLayout.ListGap(look);
        var gaps = gap + gap;
        var row = look.Metrics.RowHeight;
        var below = host.Viewport.Bottom - combo.Bounds.Bottom - gap;
        var above = combo.Bounds.Y - gap - host.Viewport.Y;
        var wanted = (Math.Min(combo.Items.Count, MostRows) * row) + gaps;
        var isAbove = wanted > below && above > below;
        var rows = Math.Clamp(((int)(isAbove ? above : below) - gaps) / row, 1, Math.Max(1, Math.Min(combo.Items.Count, MostRows)));
        var height = combo.Items.Count == 0 ? gaps : (rows * row) + gaps;
        var width = combo.Bounds.Width;
        var measured = combo.Items is IMeasuredRows { MeasuredRows: var most } ? most : combo.Items.Count;
        for (var i = 0; i < measured; i++)
        {
            width = Math.Max(width, MenuPainter.MeasureRow(look, new(combo.Items[i], string.Empty, true, false)).Width + gaps);
        }

        width += rows < combo.Items.Count ? look.Metrics.ScrollBarWidth : 0;
        return new(combo.Bounds.X, isAbove ? combo.Bounds.Y - gap - height : combo.Bounds.Bottom + gap, Math.Ceiling(width), height);
    }

    /// <summary>Gets the box of an item's row in a combo box's open list, for code that points at the row as a person does.</summary>
    /// <param name="host">The host.</param>
    /// <param name="combo">The combo box.</param>
    /// <param name="index">The item.</param>
    /// <returns>The row's box, or <see langword="null"/> when the combo box's list is not open or the row is out of sight.</returns>
    public static LayoutRect? RowBounds(ElementHost host, ComboBox combo, int index)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(combo);
        if (!ReferenceEquals(host.OpenList, combo) || index < 0 || index >= combo.Items.Count)
        {
            return null;
        }

        var list = BoundsOf(host, combo);
        var place = index - host.ListScroll.First;
        return place >= 0 && place < RowsShown(host.Look, list) ? RowBox(host.Look, list, BarOf(host.Look, combo, list), place) : null;
    }

    /// <summary>Gets how far to turn the wheel over a combo box's open list to bring an item's row just into sight.</summary>
    /// <param name="host">The host.</param>
    /// <param name="combo">The combo box.</param>
    /// <param name="index">The item.</param>
    /// <returns>The notches, positive up; 0 when the row is in sight, the list is not open or there is no such item.</returns>
    public static double NotchesToShow(ElementHost host, ComboBox combo, int index)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(combo);
        if (!ReferenceEquals(host.OpenList, combo) || index < 0 || index >= combo.Items.Count)
        {
            return 0;
        }

        var first = host.ListScroll.First;
        var last = first + RowsShown(host, combo) - 1;
        double rows = index < first ? first - index : Math.Min(0, last - index);
        return rows / RowsPerNotch;
    }

    /// <summary>Draws the open list of a combo box.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="host">The host.</param>
    /// <param name="combo">The combo box.</param>
    public static void Draw(IFramePass pass, ElementHost host, ComboBox combo)
    {
        var look = host.Look;
        var list = BoundsOf(host, combo);
        var shown = RowsShown(look, list);
        var first = Math.Clamp(host.ListScroll.First, 0, Math.Max(0, combo.Items.Count - shown));
        var bar = BarOf(look, combo, list);
        MenuPainter.Popup(pass, look, list);
        for (var i = first; i < Math.Min(combo.Items.Count, first + shown); i++)
        {
            var state = i == combo.SelectedIndex ? ControlState.Checked : ControlState.None;
            state |= i == host.ListHighlight ? ControlState.Hovered : ControlState.None;
            MenuPainter.Row(pass, look, RowBox(look, list, bar, i - first), new(combo.Items[i], string.Empty, true, false), state);
        }

        ElementEnds.Watch(host, combo, Math.Min(combo.Items.Count, first + shown) - 1, shown, combo.Items.Count, combo.Items.Count);
        if (bar.Width <= 0)
        {
            return;
        }

        double count = combo.Items.Count;
        ScrollPainter.Draw(pass, look, bar, first / count, shown / count, host.ListScroll.IsDragging ? ControlState.Pressed : ControlState.None);
    }

    /// <summary>Finds the next item that starts with a character, going round to the start of the items.</summary>
    /// <param name="items">The items.</param>
    /// <param name="after">The item to look after, or -1.</param>
    /// <param name="character">The character.</param>
    /// <returns>The item, or -1 when none starts with it.</returns>
    public static int FindStart(IReadOnlyList<string> items, int after, Rune character)
    {
        Span<char> typed = stackalloc char[2];
        var length = character.EncodeToUtf16(typed);
        var count = items.Count;
        for (var i = 1; i <= count; i++)
        {
            var index = (Math.Max(after, -1) + i) % count;
            if (items[index].AsSpan().StartsWith(typed[..length], StringComparison.CurrentCultureIgnoreCase))
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>Highlights the row under the pointer, or drags the list by its scroll bar.</summary>
    /// <param name="host">The host.</param>
    /// <param name="combo">The combo box.</param>
    /// <param name="x">The pointer's x.</param>
    /// <param name="y">The pointer's y.</param>
    /// <returns><see langword="true"/> when anything changed.</returns>
    public static bool PointerMoved(ElementHost host, ComboBox combo, double x, double y)
    {
        host.PointerAt = new(x, y, 0, 0);
        if (host.ListScroll.IsDragging)
        {
            DragTo(host, combo, y);
            return true;
        }

        return Highlight(host, RowAt(host, combo, x, y));
    }

    /// <summary>Picks the row under the pointer, takes hold of the scroll bar, or closes the list when the press is outside it.</summary>
    /// <param name="host">The host.</param>
    /// <param name="combo">The combo box.</param>
    /// <param name="x">The pointer's x.</param>
    /// <param name="y">The pointer's y.</param>
    /// <returns><see langword="true"/>, as the press is used either way.</returns>
    public static bool PointerDown(ElementHost host, ComboBox combo, double x, double y)
    {
        if (BarOf(host.Look, combo, BoundsOf(host, combo)).Contains(x, y))
        {
            host.ListScroll = host.ListScroll with { IsDragging = true };
            DragTo(host, combo, y);
            host.Invalidate(false);
            return true;
        }

        var row = RowAt(host, combo, x, y);
        if (row >= 0)
        {
            combo.Choose(row);
        }

        Close(host);
        return true;
    }

    /// <summary>Lets go of the scroll bar.</summary>
    /// <param name="host">The host.</param>
    /// <returns><see langword="true"/>, as the release is used.</returns>
    public static bool Release(ElementHost host)
    {
        host.ListScroll = host.ListScroll with { IsDragging = false };
        host.Invalidate(false);
        return true;
    }

    /// <summary>Handles a key. An open list takes every key.</summary>
    /// <param name="host">The host.</param>
    /// <param name="combo">The combo box.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/>.</returns>
    public static bool Key(ElementHost host, ComboBox combo, Key key)
    {
        if (key is Core.Input.Key.Enter or Core.Input.Key.Space)
        {
            combo.Choose(host.ListHighlight);
            Close(host);
            return true;
        }

        if (key is Core.Input.Key.Escape or Core.Input.Key.Tab || combo.Items.Count == 0)
        {
            Close(host);
            return true;
        }

        if (RowFor(host, combo, key) is { } row)
        {
            MoveTo(host, combo, row);
        }

        return true;
    }

    /// <summary>Goes to the next item that starts with a typed letter.</summary>
    /// <param name="host">The host.</param>
    /// <param name="combo">The combo box.</param>
    /// <param name="code">The character's code point.</param>
    /// <returns><see langword="true"/>, as an open list takes all typing.</returns>
    public static bool Type(ElementHost host, ComboBox combo, uint code)
    {
        var row = code >= FirstPrintable && Rune.IsValid(code) ? FindStart(combo.Items, host.ListHighlight, new(code)) : -1;
        if (row >= 0)
        {
            MoveTo(host, combo, row);
        }

        return true;
    }

    /// <summary>Scrolls the list by the wheel and highlights the row that comes under the pointer. The page behind it stays still.</summary>
    /// <param name="host">The host.</param>
    /// <param name="combo">The combo box.</param>
    /// <param name="notches">The wheel's notches, positive up.</param>
    /// <returns><see langword="true"/>, as the wheel is used either way.</returns>
    public static bool Wheel(ElementHost host, ComboBox combo, double notches)
    {
        var at = host.PointerAt;
        if (!BoundsOf(host, combo).Contains(at.X, at.Y))
        {
            return true;
        }

        var rows = (int)Math.Round(notches * RowsPerNotch);
        ScrollTo(host, combo, host.ListScroll.First - (rows == 0 ? Math.Sign(notches) : rows));
        _ = Highlight(host, RowAt(host, combo, at.X, at.Y));
        return true;
    }

    /// <summary>Gets how many rows a list's box shows.</summary>
    /// <param name="look">The look.</param>
    /// <param name="list">The box.</param>
    /// <returns>The rows.</returns>
    private static int RowsShown(ControlLook look, in LayoutRect list)
    {
        var gap = ElementLayout.ListGap(look);
        return (int)(list.Height - gap - gap) / look.Metrics.RowHeight;
    }

    /// <summary>Gets how many rows the open list shows.</summary>
    /// <param name="host">The host.</param>
    /// <param name="combo">The combo box.</param>
    /// <returns>The rows.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int RowsShown(ElementHost host, ComboBox combo) => RowsShown(host.Look, BoundsOf(host, combo));

    /// <summary>Gets the box of a row of a list.</summary>
    /// <param name="look">The look.</param>
    /// <param name="list">The list's box.</param>
    /// <param name="bar">The list's scroll bar, or an empty box.</param>
    /// <param name="place">The row's place among the rows shown, from 0.</param>
    /// <returns>The row's box.</returns>
    private static LayoutRect RowBox(ControlLook look, in LayoutRect list, in LayoutRect bar, int place)
    {
        var gap = ElementLayout.ListGap(look);
        var row = look.Metrics.RowHeight;
        return new(list.X + gap, list.Y + gap + (place * row), list.Width - gap - gap - bar.Width, row);
    }

    /// <summary>Gets the scroll bar of a list that has more rows than it shows.</summary>
    /// <param name="look">The look.</param>
    /// <param name="combo">The combo box.</param>
    /// <param name="list">The list's box.</param>
    /// <returns>The bar, or an empty box when every row shows.</returns>
    private static LayoutRect BarOf(ControlLook look, ComboBox combo, in LayoutRect list)
    {
        if (RowsShown(look, list) >= combo.Items.Count)
        {
            return default;
        }

        var gap = ElementLayout.ListGap(look);
        var width = look.Metrics.ScrollBarWidth;
        return new(list.Right - gap - width, list.Y + gap, width, list.Height - gap - gap);
    }

    /// <summary>Scrolls the list so a row is the first one shown, or as near to it as the list goes.</summary>
    /// <param name="host">The host.</param>
    /// <param name="combo">The combo box.</param>
    /// <param name="first">The row.</param>
    private static void ScrollTo(ElementHost host, ComboBox combo, int first)
    {
        var next = Math.Clamp(first, 0, Math.Max(0, combo.Items.Count - RowsShown(host, combo)));
        if (next == host.ListScroll.First)
        {
            return;
        }

        host.ListScroll = host.ListScroll with { First = next };
        host.Invalidate(false);
    }

    /// <summary>Moves the highlight with the keyboard, scrolling just far enough to show it.</summary>
    /// <param name="host">The host.</param>
    /// <param name="combo">The combo box.</param>
    /// <param name="row">The row.</param>
    private static void MoveTo(ElementHost host, ComboBox combo, int row)
    {
        var shown = RowsShown(host, combo);
        host.ListHighlight = Math.Clamp(row, 0, combo.Items.Count - 1);
        ScrollTo(host, combo, Math.Clamp(host.ListScroll.First, host.ListHighlight - shown + 1, host.ListHighlight));
        host.Invalidate(false);
    }

    /// <summary>Highlights a row.</summary>
    /// <param name="host">The host.</param>
    /// <param name="row">The row, or -1 for none, which keeps the highlight where it is.</param>
    /// <returns><see langword="true"/> when the highlight moved.</returns>
    private static bool Highlight(ElementHost host, int row)
    {
        if (row < 0 || row == host.ListHighlight)
        {
            return false;
        }

        host.ListHighlight = row;
        host.Invalidate(false);
        return true;
    }

    /// <summary>Scrolls so the middle of the scroll bar's thumb is at the pointer.</summary>
    /// <param name="host">The host.</param>
    /// <param name="combo">The combo box.</param>
    /// <param name="y">The pointer's y.</param>
    private static void DragTo(ElementHost host, ComboBox combo, double y)
    {
        var list = BoundsOf(host, combo);
        var bar = BarOf(host.Look, combo, list);
        var share = bar.Height > 0 ? (y - bar.Y) / bar.Height : 0;
        ScrollTo(host, combo, (int)Math.Round((share * combo.Items.Count) - (RowsShown(host.Look, list) * Ink.Half)));
    }

    /// <summary>Gets the row a key moves the highlight to.</summary>
    /// <param name="host">The host.</param>
    /// <param name="combo">The combo box.</param>
    /// <param name="key">The key.</param>
    /// <returns>The row, which may be past an end, or <see langword="null"/> for a key that does not move it.</returns>
    private static int? RowFor(ElementHost host, ComboBox combo, Key key) => key switch
    {
        Core.Input.Key.Down => host.ListHighlight + 1,
        Core.Input.Key.Up => host.ListHighlight - 1,
        Core.Input.Key.PageDown => host.ListHighlight + RowsShown(host, combo) - 1,
        Core.Input.Key.PageUp => host.ListHighlight - RowsShown(host, combo) + 1,
        Core.Input.Key.Home => 0,
        Core.Input.Key.End => combo.Items.Count - 1,
        _ => null,
    };

    /// <summary>Gets the row under a point.</summary>
    /// <param name="host">The host.</param>
    /// <param name="combo">The combo box.</param>
    /// <param name="x">The point's x.</param>
    /// <param name="y">The point's y.</param>
    /// <returns>The row, or -1 outside the rows.</returns>
    private static int RowAt(ElementHost host, ComboBox combo, double x, double y)
    {
        var list = BoundsOf(host, combo);
        if (!list.Contains(x, y) || BarOf(host.Look, combo, list).Contains(x, y))
        {
            return -1;
        }

        var row = (int)Math.Floor((y - list.Y - ElementLayout.ListGap(host.Look)) / host.Look.Metrics.RowHeight);
        return row >= 0 && row < RowsShown(host.Look, list) && host.ListScroll.First + row < combo.Items.Count ? host.ListScroll.First + row : -1;
    }
}
