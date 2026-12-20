// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Sheets;
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Lays out, scrolls and zooms a <see cref="SheetView"/>: the layout follows the zoom, the fit and the width with the point held
/// still; the wheel, the keys, the scroll bars and a drag scroll; Control with the wheel or the keys zooms, easing over a few frames
/// unless motion is reduced.
/// </summary>
public static class ElementSheets
{
    /// <summary>A scroll change too small to see.</summary>
    public static readonly double Still = 0.01;

    /// <summary>Device pixels per point at a zoom of one and a display scale of one.</summary>
    private const double PixelsPerPoint = 96.0 / 72.0;

    /// <summary>How long a wheel zoom eases, in seconds.</summary>
    private const double EaseSeconds = 0.16;

    /// <summary>The zoom one notch of the wheel multiplies by.</summary>
    private const double NotchZoom = 1.1;

    /// <summary>The zoom a key multiplies by.</summary>
    private const double KeyZoom = 1.25;

    /// <summary>The rows one notch of the wheel scrolls.</summary>
    private const int RowsPerNotch = 3;

    /// <summary>The rows an arrow key scrolls.</summary>
    private const int RowsPerArrow = 2;

    /// <summary>Where down the view a revealed point is put, as a share of its height.</summary>
    private const double RevealShare = 1.0 / 3.0;

    /// <summary>Half of a whole.</summary>
    private const double Half = 0.5;

    /// <summary>The rows of text a view asks room for when it is given no size.</summary>
    private const int AskedRows = 12;

    /// <summary>Gets the device pixels per sheet unit a view draws at.</summary>
    /// <param name="look">The look.</param>
    /// <param name="zoom">The zoom.</param>
    /// <returns>The scale.</returns>
    public static float ScaleOf(ControlLook look, double zoom)
    {
        ArgumentNullException.ThrowIfNull(look);
        return (float)Math.Min(zoom * PixelsPerPoint * look.Metrics.DisplayScale, TileGrid.MaxScale);
    }

    /// <summary>
    /// Brings a view's layout up to date: steps a zoom easing, follows the fit, lays the sheets out again with the point held still
    /// when anything changed, and scrolls to a sheet code asked for.
    /// </summary>
    /// <param name="host">The host.</param>
    /// <param name="view">The view.</param>
    public static void Settle(ElementHost host, SheetView view)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(view);
        StepEase(host, view);
        Arrange(host.Look, view);
        view.AnchorX = double.NaN;
        view.AnchorY = double.NaN;
        var layout = view.Layout;
        if (view.PendingSheet >= 0 && layout.Count > 0)
        {
            // A sheet past the document's end goes to its last sheet, and the view says it is there.
            var sheet = Math.Min(view.PendingSheet, layout.Count - 1);
            GoTo(view, sheet);
            view.PendingSheet = -1;
            view.Arrived(sheet);
        }

        if (view.PendingGoal is { } goal && layout.Count > 0)
        {
            view.PendingGoal = null;
            SheetGoals.Go(view, goal);
        }

        if (view.PendingArea is { } area && layout.Count > 0)
        {
            view.PendingArea = null;
            FillWith(host.Look, view, area);
        }

        Clamp(view);
        SheetTravels.Step(host, view);
        view.At(SheetGoals.SpotOf(view));
    }

    /// <summary>Zooms a view so an area fills it, lays the sheets out again for the zoom, and scrolls the area to the middle.</summary>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    /// <param name="area">The area.</param>
    public static void FillWith(ControlLook look, SheetView view, SheetArea area)
    {
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(view);
        var bounds = view.Bounds;
        if (!area.IsUsable || area.Sheet >= view.Layout.Count || bounds.Width <= 0 || bounds.Height <= 0)
        {
            return;
        }

        var perZoom = PixelsPerPoint * look.Metrics.DisplayScale;
        view.Fit = SheetFit.None;
        var shown = SheetRotations.Turned(new((float)area.Width, (float)area.Height), view.Rotation);
        view.Zoomed(Math.Min(bounds.Width / shown.Width, bounds.Height / shown.Height) / perZoom);
        Arrange(look, view);
        var place = view.Layout.PlaceOf(area.Sheet).ToWindow(new(area.X, area.Y, area.Width, area.Height));
        view.ScrollX = place.X + ((place.Width - bounds.Width) * Half);
        view.ScrollY = place.Y + ((place.Height - bounds.Height) * Half);
        Moved(view);
    }

    /// <summary>Gets the point on a sheet under a window point.</summary>
    /// <param name="view">The view.</param>
    /// <param name="x">The window point's x.</param>
    /// <param name="y">The window point's y.</param>
    /// <returns>The point, on sheet -1 when no sheet is under it.</returns>
    public static SheetPoint PointAt(SheetView view, double x, double y)
    {
        ArgumentNullException.ThrowIfNull(view);
        var layout = view.Layout;
        var lx = x - view.Bounds.X + view.ScrollX;
        var ly = y - view.Bounds.Y + view.ScrollY;
        var sheet = layout.HitTest(lx, ly);
        return sheet < 0 ? new(-1, 0, 0) : layout.PlaceOf(sheet).ToSheet(lx, ly);
    }

    /// <summary>Gets the point on the sheet nearest a window point, which may be past the sheet's edges, as a drag beyond them needs.</summary>
    /// <param name="view">The view.</param>
    /// <param name="x">The window point's x.</param>
    /// <param name="y">The window point's y.</param>
    /// <returns>The point, on sheet -1 when the view has none.</returns>
    public static SheetPoint PointNear(SheetView view, double x, double y)
    {
        ArgumentNullException.ThrowIfNull(view);
        var layout = view.Layout;
        var lx = x - view.Bounds.X + view.ScrollX;
        var ly = y - view.Bounds.Y + view.ScrollY;
        var sheet = layout.IsPaged ? layout.NearestTo(lx, view.ScrollY + (view.Bounds.Height * Half)) : layout.NearestTo(lx, ly);
        return sheet < 0 ? new(-1, 0, 0) : layout.PlaceOf(sheet).ToSheet(lx, ly);
    }

    /// <summary>Gets where a sheet is in the window now.</summary>
    /// <param name="view">The view.</param>
    /// <param name="sheet">The sheet.</param>
    /// <returns>Its place, with an empty box when it is not laid out.</returns>
    public static SheetPlace PlaceOf(SheetView view, int sheet)
    {
        ArgumentNullException.ThrowIfNull(view);
        var layout = view.Layout;
        if ((uint)sheet >= (uint)layout.Count)
        {
            return new(sheet, default, layout.Options.Scale);
        }

        var place = layout.PlaceOf(sheet);
        var box = place.Bounds;
        return place with { Bounds = box with { X = box.X + view.Bounds.X - Math.Round(view.ScrollX), Y = box.Y + view.Bounds.Y - Math.Round(view.ScrollY) } };
    }

    /// <summary>Scrolls so a point on a sheet shows, a third of the way down the view, as a search result or a link's target does.</summary>
    /// <param name="host">The host.</param>
    /// <param name="view">The view.</param>
    /// <param name="point">The point.</param>
    public static void Reveal(ElementHost host, SheetView view, SheetPoint point)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(view);
        Settle(host, view);
        var layout = view.Layout;
        if ((uint)point.Sheet >= (uint)layout.Count)
        {
            return;
        }

        var place = layout.PlaceOf(point.Sheet).ToWindow(point.X, point.Y);
        var bounds = view.Bounds;
        if (place.X < view.ScrollX || place.X > view.ScrollX + bounds.Width)
        {
            view.ScrollX = place.X - (bounds.Width * Half);
        }

        view.ScrollY = place.Y - (bounds.Height * RevealShare);
        KeepOnSheet(view, point.Sheet);
        Moved(view);
    }

    /// <summary>Measures a view: a modest box that grows with its share of a panel.</summary>
    /// <param name="look">The look.</param>
    /// <returns>The size.</returns>
    public static ControlSize Measure(ControlLook look) =>
        new(look.Metrics.ButtonMinWidth * (AskedRows >> 1), look.Metrics.RowHeight * AskedRows);

    /// <summary>Gets the scroll bar down a view, or an empty box when the sheets fit down it.</summary>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    /// <returns>The bar.</returns>
    public static LayoutRect BarDown(ControlLook look, SheetView view)
    {
        var bounds = view.Bounds;
        if (view.Layout.ExtentHeight <= bounds.Height)
        {
            return default;
        }

        var width = look.Metrics.ScrollBarWidth;
        var across = view.Layout.ExtentWidth > bounds.Width ? width : 0;
        return new(bounds.Right - width, bounds.Y, width, Math.Max(0, bounds.Height - across));
    }

    /// <summary>Gets the scroll bar across a view, or an empty box when the sheets fit across it.</summary>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    /// <returns>The bar.</returns>
    public static LayoutRect BarAcross(ControlLook look, SheetView view)
    {
        var bounds = view.Bounds;
        if (view.Layout.ExtentWidth <= bounds.Width)
        {
            return default;
        }

        var width = look.Metrics.ScrollBarWidth;
        var down = view.Layout.ExtentHeight > bounds.Height ? width : 0;
        return new(bounds.X, bounds.Bottom - width, Math.Max(0, bounds.Width - down), width);
    }

    /// <summary>Gives a key going down to the view with the keyboard: its overlay first, then its own keys.</summary>
    /// <param name="host">The host.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when the view used it.</returns>
    public static bool KeyDown(ElementHost host, in KeyInput key) =>
        Usable(host, host.Focused) is { } view
        && (view.Overlay?.KeyDown(in key) == true || SheetPointer.SpaceDown(view, in key) || Key(host, view, key.Key, key.Held));

    /// <summary>Gives a key coming up to the view with the keyboard.</summary>
    /// <param name="host">The host.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when the view used it.</returns>
    public static bool KeyUp(ElementHost host, in KeyInput key) => Usable(host, host.Focused) is { } view && SheetPointer.SpaceUp(host, view, in key);

    /// <summary>Gives a press to the view under the pointer. A right press is left to the tree, which opens the context menu.</summary>
    /// <param name="host">The host.</param>
    /// <param name="pointer">The pointer.</param>
    /// <returns><see langword="true"/> when the view used it.</returns>
    public static bool PointerDown(ElementHost host, in PointerInput pointer) =>
        (pointer.Buttons & PointerButtons.Right) == 0
        && Usable(host, ElementInput.HitTest(host, pointer.X, pointer.Y)) is { } view
        && SheetPointer.Press(host, view, in pointer);

    /// <summary>Gives a move to the view that holds the pointer, or else the one under it.</summary>
    /// <param name="host">The host.</param>
    /// <param name="pointer">The pointer.</param>
    /// <returns><see langword="true"/> while the view drags.</returns>
    public static bool PointerMoved(ElementHost host, in PointerInput pointer) =>
        HeldOrUnder(host, in pointer) is { } view && SheetPointer.Move(host, view, in pointer);

    /// <summary>Gives a release to the view that holds the pointer, or else the one under it.</summary>
    /// <param name="host">The host.</param>
    /// <param name="pointer">The pointer.</param>
    /// <returns><see langword="true"/> when the view used it.</returns>
    public static bool PointerUp(ElementHost host, in PointerInput pointer) =>
        HeldOrUnder(host, in pointer) is { } view && SheetPointer.Release(host, view, in pointer);

    /// <summary>Scrolls or zooms the view under the pointer.</summary>
    /// <param name="host">The host.</param>
    /// <param name="scroll">How far it scrolled.</param>
    /// <returns><see langword="true"/> when the view used it.</returns>
    public static bool Scrolled(ElementHost host, in ScrollInput scroll) =>
        Usable(host, ElementInput.HitTest(host, host.PointerAt.X, host.PointerAt.Y)) is { } view && Wheel(host, view, in scroll);

    /// <summary>Scrolls a view by the wheel, across with Shift held or a sideways wheel, or zooms around the pointer with Control held.</summary>
    /// <param name="host">The host.</param>
    /// <param name="view">The view.</param>
    /// <param name="scroll">How far it scrolled.</param>
    /// <returns><see langword="true"/> when the view used it.</returns>
    public static bool Wheel(ElementHost host, SheetView view, in ScrollInput scroll)
    {
        var held = scroll.Held;
        if ((held & KeyModifiers.Control) != 0)
        {
            var pointer = host.PointerAt;
            WheelZoom(host, view, scroll.Up, pointer.X - view.Bounds.X, pointer.Y - view.Bounds.Y);
            return true;
        }

        var step = host.Look.Metrics.RowHeight * (double)RowsPerNotch;
        var across = (held & KeyModifiers.Shift) != 0 || (view.Layout.IsRow && view.Layout.ExtentHeight <= view.Bounds.Height);
        return across
            ? ScrollBy(view, -scroll.Up * step, 0)
            : ScrollBy(view, -scroll.Left * step, -scroll.Up * step, step);
    }

    /// <summary>Starts or extends a zoom by the wheel, holding a point of the view still.</summary>
    /// <param name="host">The host.</param>
    /// <param name="view">The view.</param>
    /// <param name="notches">The wheel's notches, positive to zoom in.</param>
    /// <param name="anchorX">The point across the view held still.</param>
    /// <param name="anchorY">The point down the view held still.</param>
    public static void WheelZoom(ElementHost host, SheetView view, double notches, double anchorX, double anchorY)
    {
        var ease = view.Ease;
        var target = Math.Clamp((ease.IsRunning ? ease.To : view.Zoom) * Math.Pow(NotchZoom, notches), SheetView.MinZoom, SheetView.MaxZoom);
        view.Fit = SheetFit.None;
        if (host.Look.ReduceMotion)
        {
            view.AnchorX = anchorX;
            view.AnchorY = anchorY;
            view.Zoomed(target);
            Settle(host, view);
            Moved(view);
            return;
        }

        view.Ease = new(true, view.Zoom, target, host.Time.GetTimestamp(), anchorX, anchorY);
        view.Invalidate(false);
    }

    /// <summary>Lets a view use a key: the arrows, the page keys, Space, Home and End scroll, and Control with Plus, Minus and 0 zoom.</summary>
    /// <param name="host">The host.</param>
    /// <param name="view">The view.</param>
    /// <param name="key">The key.</param>
    /// <param name="held">The modifiers held.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    public static bool Key(ElementHost host, SheetView view, Key key, KeyModifiers held)
    {
        if ((held & KeyModifiers.Control) != 0)
        {
            return KeyZoomTo(view, key);
        }

        var bounds = view.Bounds;
        var line = (double)host.Look.Metrics.RowHeight * RowsPerArrow;
        var page = Math.Max(line, bounds.Height - host.Look.Metrics.RowHeight);
        var back = (held & KeyModifiers.Shift) != 0;
        switch (key)
        {
            case Core.Input.Key.Up:
            {
                return ScrollBy(view, 0, -line);
            }

            case Core.Input.Key.Down:
            {
                return ScrollBy(view, 0, line);
            }

            case Core.Input.Key.PageUp:
            {
                return ScrollBy(view, 0, -page);
            }

            case Core.Input.Key.PageDown:
            {
                return ScrollBy(view, 0, page);
            }

            case Core.Input.Key.Space:
            {
                return ScrollBy(view, 0, back ? -page : page);
            }

            case Core.Input.Key.Home:
            {
                return JumpTo(view, 0);
            }

            case Core.Input.Key.End:
            {
                return JumpTo(view, view.Layout.ExtentHeight);
            }

            case Core.Input.Key.Left or Core.Input.Key.Right:
            {
                return Sideways(view, key == Core.Input.Key.Right ? 1 : -1, line);
            }

            default:
            {
                return false;
            }
        }
    }

    /// <summary>Scrolls a view, keeps it within the sheets, and records the sheet reached.</summary>
    /// <param name="view">The view.</param>
    /// <param name="across">How far right.</param>
    /// <param name="down">How far down.</param>
    /// <returns><see langword="true"/> when it scrolled.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public static bool ScrollBy(SheetView view, double across, double down) => ScrollBy(view, across, down, 0);

    /// <summary>
    /// Scrolls a view, keeps it within the sheets, and records the sheet reached. While one row shows at a time the view stays on it until
    /// it is scrolled past its edge, and then turns to the next.
    /// </summary>
    /// <param name="view">The view.</param>
    /// <param name="across">How far right.</param>
    /// <param name="down">How far down.</param>
    /// <param name="turnAfter">How far past the edge of a row shown alone it must be scrolled before it turns, so a touchpad turns one at a time.</param>
    /// <returns><see langword="true"/> when the scroll was used.</returns>
    public static bool ScrollBy(SheetView view, double across, double down, double turnAfter)
    {
        ArgumentNullException.ThrowIfNull(view);
        var x = view.ScrollX;
        var y = view.ScrollY;
        var row = SlotShown(view);
        view.ScrollX += across;
        view.ScrollY += down;
        KeepOnRow(view, row);
        Clamp(view);
        if (Math.Abs(view.ScrollX - x) >= Still || Math.Abs(view.ScrollY - y) >= Still)
        {
            view.Travel = view.Travel with { Push = 0 };
            Moved(view);
            return true;
        }

        return row >= 0 && Math.Abs(down) > 0 && TurnBy(view, row, down, turnAfter);
    }

    /// <summary>Gets the row a view shows alone.</summary>
    /// <param name="view">The view.</param>
    /// <returns>The row, or -1 when every row shows.</returns>
    public static int SlotShown(SheetView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        return view.Layout.SlotAt(view.ScrollY + (view.Bounds.Height * Half));
    }

    /// <summary>Records the sheet in the middle of the view as reached by the user, and asks for a frame.</summary>
    /// <param name="view">The view.</param>
    public static void Moved(SheetView view)
    {
        Clamp(view);
        var bounds = view.Bounds;
        view.Reached(view.Layout.NearestTo(view.ScrollX + (bounds.Width * Half), view.ScrollY + (bounds.Height * Half)));
        view.Invalidate(false);
    }

    /// <summary>Keeps a view on the row a sheet is in, while one row shows at a time.</summary>
    /// <param name="view">The view.</param>
    /// <param name="sheet">The sheet.</param>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public static void KeepOnSheet(SheetView view, int sheet) => KeepOnRow(view, view.Layout.IsPaged ? view.Layout.RowOfSheet(sheet) : -1);

    /// <summary>Gets the view an element is, unless it cannot be used or an open menu or list has the input.</summary>
    /// <param name="host">The host.</param>
    /// <param name="element">The element, or <see langword="null"/>.</param>
    /// <returns>The view, or <see langword="null"/>.</returns>
    private static SheetView? Usable(ElementHost host, IElement? element) =>
        !host.IsMenuOpen && host.OpenList is null && element is SheetView view && ElementInput.IsUsable(view) ? view : null;

    /// <summary>Gets the view that holds the pointer, or else the one under it.</summary>
    /// <param name="host">The host.</param>
    /// <param name="pointer">The pointer.</param>
    /// <returns>The view, or <see langword="null"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static SheetView? HeldOrUnder(ElementHost host, in PointerInput pointer) =>
        Usable(host, host.Pressed as SheetView ?? ElementInput.HitTest(host, pointer.X, pointer.Y));

    /// <summary>Moves a zoom easing one frame on, and settles it at its target once its time is up.</summary>
    /// <param name="host">The host.</param>
    /// <param name="view">The view.</param>
    private static void StepEase(ElementHost host, SheetView view)
    {
        var ease = view.Ease;
        if (!ease.IsRunning)
        {
            return;
        }

        var progress = Math.Clamp(host.Time.GetElapsedTime(ease.Started).TotalSeconds / EaseSeconds, 0, 1);
        var left = 1 - progress;
        var eased = 1 - (left * left * left);
        view.AnchorX = ease.AnchorX;
        view.AnchorY = ease.AnchorY;
        if (progress >= 1)
        {
            view.Ease = ease with { IsRunning = false };
            view.Zoomed(ease.To);
            return;
        }

        view.Follow(ease.From + ((ease.To - ease.From) * eased));
        host.IsAnimating = true;
    }

    /// <summary>Lays a view's sheets out again when the source, the arrangement, the zoom or the width changed, holding the anchored point still.</summary>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    private static void Arrange(ControlLook look, SheetView view)
    {
        var layout = view.Layout;
        var source = view.Source;
        var bounds = view.Bounds;
        var anchored = ReferenceEquals(layout.Source, source) && layout.Count > 0;
        var hold = anchored ? HoldOf(view, bounds) : default;
        if (NeedsMeasure(view))
        {
            layout.Measure(source, ArrangementOf(view), view.Rotation);
        }

        if (view.Fit != SheetFit.None && layout.Count > 0)
        {
            view.Follow(FitZoom(look, view, bounds));
        }

        var metrics = look.Metrics;
        var options = new SheetLayoutOptions(ArrangementOf(view), ScaleOf(look, view.Zoom), metrics.Spacing, metrics.Margin, bounds.Width)
        {
            IsRightToLeft = view.IsRightToLeft,
            IsPaged = view.IsPaged,
            Rotation = view.Rotation,
            ViewportHeight = view.IsPaged ? bounds.Height : 0,
        };
        if (layout.Matches(source, options))
        {
            return;
        }

        layout.Arrange(source, options);
        if (anchored && hold.Sheet < layout.Count)
        {
            Restore(view, hold);
        }
    }

    /// <summary>Gets whether a view's sheets must be measured again: the layout is stale, or the source or the arrangement changed.</summary>
    /// <param name="view">The view.</param>
    /// <returns><see langword="true"/> when they must.</returns>
    private static bool NeedsMeasure(SheetView view)
    {
        var layout = view.Layout;
        return layout.IsStale || !ReferenceEquals(layout.Source, view.Source) || layout.Options.Arrangement != ArrangementOf(view) || layout.Options.Rotation != view.Rotation;
    }

    /// <summary>Gets how a view's sheets are set out: a row that shows one at a time is a column, as each sheet has the view to itself.</summary>
    /// <param name="view">The view.</param>
    /// <returns>The arrangement.</returns>
    private static SheetArrangement ArrangementOf(SheetView view) =>
        view.IsPaged && view.Arrangement is SheetArrangement.Row or SheetArrangement.Wrapped ? SheetArrangement.Column : view.Arrangement;

    /// <summary>Finds the point of a sheet that sits at the view's anchor, to hold it there as the layout changes.</summary>
    /// <param name="view">The view.</param>
    /// <param name="bounds">The view's box.</param>
    /// <returns>The point, as a share of the sheet's box, with the anchor.</returns>
    private static SheetHold HoldOf(SheetView view, in LayoutRect bounds)
    {
        var anchorX = double.IsNaN(view.AnchorX) ? bounds.Width * Half : view.AnchorX;
        var anchorY = double.IsNaN(view.AnchorY) ? bounds.Height * Half : view.AnchorY;
        var x = view.ScrollX + anchorX;
        var y = view.ScrollY + anchorY;

        // Beside a row shown alone there is only empty slot, so its own sheet is held wherever the anchor is.
        var sheet = view.Layout.NearestTo(x, view.Layout.IsPaged ? view.ScrollY + (bounds.Height * Half) : y);
        var box = view.Layout.BoundsOf(sheet);
        return new(sheet, (x - box.X) / Math.Max(1, box.Width), (y - box.Y) / Math.Max(1, box.Height), anchorX, anchorY);
    }

    /// <summary>Scrolls so a held point of a sheet sits at its anchor again.</summary>
    /// <param name="view">The view.</param>
    /// <param name="hold">The held point.</param>
    private static void Restore(SheetView view, in SheetHold hold)
    {
        var box = view.Layout.BoundsOf(hold.Sheet);
        view.ScrollX = box.X + (hold.ShareX * box.Width) - hold.AnchorX;
        view.ScrollY = box.Y + (hold.ShareY * box.Height) - hold.AnchorY;
        KeepOnSheet(view, hold.Sheet);
    }

    /// <summary>Gets the zoom a fit asks for.</summary>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    /// <param name="bounds">The view's box.</param>
    /// <returns>The zoom.</returns>
    private static double FitZoom(ControlLook look, SheetView view, in LayoutRect bounds)
    {
        var layout = view.Layout;
        var metrics = look.Metrics;
        var unit = PixelsPerPoint * metrics.DisplayScale;

        // A row that scrolls across, or that breaks where the view ends, has no width of its own to fit, so one sheet is fitted.
        var single = ArrangementOf(view) is SheetArrangement.Row or SheetArrangement.Wrapped;
        var gaps = single ? 0 : metrics.Spacing * Math.Max(0, layout.MostInRow - 1);
        var widest = single ? layout.WidestSheet : layout.WidestRow;
        var room = bounds.Width - metrics.Margin - metrics.Margin - gaps - metrics.ScrollBarWidth;
        var across = widest > 0 ? room / (widest * unit) : view.Zoom;
        return view.Fit == SheetFit.Width || layout.TallestSheet <= 0
            ? across
            : Math.Min(across, (bounds.Height - metrics.Margin - metrics.Margin) / (layout.TallestSheet * unit));
    }

    /// <summary>Scrolls so a sheet starts at the view's edge along the way the sheets run.</summary>
    /// <param name="view">The view.</param>
    /// <param name="sheet">The sheet.</param>
    private static void GoTo(SheetView view, int sheet)
    {
        var layout = view.Layout;
        var lead = layout.LeadOf(sheet) - layout.Options.Margin;
        if (layout.IsRow)
        {
            view.ScrollX = layout.Options.IsRightToLeft ? layout.BoundsOf(sheet).Right + layout.Options.Margin - view.Bounds.Width : lead;
            return;
        }

        view.ScrollY = layout.IsPaged ? layout.SlotOf(layout.RowOfSheet(sheet)).Y : lead;
    }

    /// <summary>Scrolls to a height, and records the sheet reached.</summary>
    /// <param name="view">The view.</param>
    /// <param name="y">The height.</param>
    /// <returns><see langword="true"/> when the view moved.</returns>
    private static bool JumpTo(SheetView view, double y)
    {
        var before = view.ScrollY;
        view.ScrollY = y;
        Clamp(view);
        if (Math.Abs(view.ScrollY - before) < Still)
        {
            return false;
        }

        Moved(view);
        return true;
    }

    /// <summary>Turns a view to the row beside the one it shows alone, once it is scrolled far enough past the edge.</summary>
    /// <param name="view">The view.</param>
    /// <param name="row">The row shown.</param>
    /// <param name="down">How far it was scrolled: the next row's start follows it, and the end of the one before comes back.</param>
    /// <param name="turnAfter">How far past the edge it must be scrolled.</param>
    /// <returns><see langword="true"/> when there is a row to turn to.</returns>
    private static bool TurnBy(SheetView view, int row, double down, double turnAfter)
    {
        var next = row + Math.Sign(down);
        if ((uint)next >= (uint)view.Layout.RowCount)
        {
            return false;
        }

        var last = view.Travel.Push;
        var push = Math.Sign(last) == -Math.Sign(down) ? down : last + down;
        if (Math.Abs(push) + Still < turnAfter)
        {
            view.Travel = view.Travel with { Push = push };
            return true;
        }

        view.Travel = view.Travel with { Push = 0 };
        var slot = view.Layout.SlotOf(next);
        view.ScrollY = down > 0 ? slot.Y : slot.Bottom - view.Bounds.Height;
        Moved(view);
        return true;
    }

    /// <summary>Keeps a view within the slot of the row it shows alone.</summary>
    /// <param name="view">The view.</param>
    /// <param name="row">The row, or -1 when every row shows.</param>
    private static void KeepOnRow(SheetView view, int row)
    {
        if (row < 0)
        {
            return;
        }

        var slot = view.Layout.SlotOf(row);
        view.ScrollY = Math.Clamp(view.ScrollY, slot.Y, Math.Max(slot.Y, slot.Bottom - view.Bounds.Height));
    }

    /// <summary>Keeps a view's scroll within its sheets.</summary>
    /// <param name="view">The view.</param>
    private static void Clamp(SheetView view)
    {
        var bounds = view.Bounds;
        var layout = view.Layout;
        view.ScrollX = Math.Clamp(double.IsFinite(view.ScrollX) ? view.ScrollX : 0, 0, Math.Max(0, layout.ExtentWidth - bounds.Width));
        view.ScrollY = Math.Clamp(double.IsFinite(view.ScrollY) ? view.ScrollY : 0, 0, Math.Max(0, layout.ExtentHeight - bounds.Height));
        KeepOnRow(view, SlotShown(view));
    }

    /// <summary>Zooms by Control with Plus, Minus or 0.</summary>
    /// <param name="view">The view.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when the key zooms.</returns>
    private static bool KeyZoomTo(SheetView view, Key key)
    {
        double? zoom = key switch
        {
            Core.Input.Key.Plus => view.Zoom * KeyZoom,
            Core.Input.Key.Minus => view.Zoom / KeyZoom,
            Core.Input.Key.Digit0 => 1,
            _ => null,
        };

        if (zoom is not { } chosen)
        {
            return false;
        }

        view.Ease = view.Ease with { IsRunning = false };
        view.ZoomTo(chosen);
        return true;
    }

    /// <summary>Scrolls across when the sheets are wider than the view, or else moves a whole sheet.</summary>
    /// <param name="view">The view.</param>
    /// <param name="direction">1 for right, -1 for left.</param>
    /// <param name="line">The distance of a line.</param>
    /// <returns><see langword="true"/> when the view moved.</returns>
    private static bool Sideways(SheetView view, int direction, double line)
    {
        if (view.Layout.ExtentWidth > view.Bounds.Width && !view.Layout.IsRow)
        {
            return ScrollBy(view, direction * line, 0);
        }

        // A view with no sheets has nowhere to go, whatever sheet it last reached.
        var sheet = Math.Clamp(view.CurrentSheet + direction, 0, Math.Max(0, view.Layout.Count - 1));
        if (view.Layout.Count == 0 || sheet == view.CurrentSheet)
        {
            return false;
        }

        GoTo(view, sheet);
        Clamp(view);
        view.Reached(sheet);
        view.Invalidate(false);
        return true;
    }
}
