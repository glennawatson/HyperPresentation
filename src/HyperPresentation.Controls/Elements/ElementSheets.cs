// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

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

    /// <summary>A scroll change too small to see.</summary>
    private const double Still = 0.01;

    /// <summary>How far, in device pixels, the pointer may move between press and release for a click.</summary>
    private const double ClickSlop = 4;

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

        if (view.PendingArea is { } area && layout.Count > 0)
        {
            view.PendingArea = null;
            FillWith(host.Look, view, area);
        }

        Clamp(view);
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
        view.Zoomed(Math.Min(bounds.Width / area.Width, bounds.Height / area.Height) / perZoom);
        Arrange(look, view);
        var box = view.Layout.BoundsOf(area.Sheet);
        var scale = view.Layout.Options.Scale;
        view.ScrollX = box.X + ((area.X + (area.Width * Half)) * scale) - (bounds.Width * Half);
        view.ScrollY = box.Y + ((area.Y + (area.Height * Half)) * scale) - (bounds.Height * Half);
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
        if (sheet < 0)
        {
            return new(-1, 0, 0);
        }

        var box = layout.BoundsOf(sheet);
        var scale = layout.Options.Scale;
        return new(sheet, (lx - box.X) / scale, (ly - box.Y) / scale);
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

        var box = layout.BoundsOf(sheet);
        return new(sheet, box with { X = box.X + view.Bounds.X - Math.Round(view.ScrollX), Y = box.Y + view.Bounds.Y - Math.Round(view.ScrollY) }, layout.Options.Scale);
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

        var box = layout.BoundsOf(point.Sheet);
        var scale = layout.Options.Scale;
        var bounds = view.Bounds;
        var x = box.X + (point.X * scale);
        var y = box.Y + (point.Y * scale);
        if (x < view.ScrollX || x > view.ScrollX + bounds.Width)
        {
            view.ScrollX = x - (bounds.Width * Half);
        }

        view.ScrollY = y - (bounds.Height * RevealShare);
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

    /// <summary>Offers an input event to the view it is aimed at before the tree sees it.</summary>
    /// <param name="host">The host.</param>
    /// <param name="windowEvent">The event.</param>
    /// <returns><see langword="true"/> when the view used it.</returns>
    public static bool Offer(ElementHost host, in WindowEvent windowEvent)
    {
        if (host.IsMenuOpen || host.OpenList is not null || Target(host, windowEvent) is not { } view || !ElementInput.IsUsable(view))
        {
            return false;
        }

        return Route(host, view, windowEvent);
    }

    /// <summary>Scrolls a view by the wheel, across with Shift held or a sideways wheel, or zooms around the pointer with Control held.</summary>
    /// <param name="host">The host.</param>
    /// <param name="view">The view.</param>
    /// <param name="windowEvent">The wheel's event.</param>
    /// <returns><see langword="true"/> when the view used it.</returns>
    public static bool Wheel(ElementHost host, SheetView view, in WindowEvent windowEvent)
    {
        var held = windowEvent.Held;
        if ((held & KeyModifiers.Control) != 0)
        {
            var pointer = host.PointerAt;
            WheelZoom(host, view, windowEvent.Y, pointer.X - view.Bounds.X, pointer.Y - view.Bounds.Y);
            return true;
        }

        var step = host.Look.Metrics.RowHeight * RowsPerNotch / (double)WindowEvent.ScrollNotch;
        var across = (held & KeyModifiers.Shift) != 0 || (view.Layout.IsRow && view.Layout.ExtentHeight <= view.Bounds.Height);
        return across
            ? ScrollBy(view, -windowEvent.Y * step, 0)
            : ScrollBy(view, -windowEvent.X * step, -windowEvent.Y * step);
    }

    /// <summary>Starts or extends a zoom by the wheel, holding a point of the view still.</summary>
    /// <param name="host">The host.</param>
    /// <param name="view">The view.</param>
    /// <param name="amount">The wheel's movement: 120 a notch, positive to zoom in.</param>
    /// <param name="anchorX">The point across the view held still.</param>
    /// <param name="anchorY">The point down the view held still.</param>
    public static void WheelZoom(ElementHost host, SheetView view, int amount, double anchorX, double anchorY)
    {
        var ease = view.Ease;
        var target = Math.Clamp((ease.IsRunning ? ease.To : view.Zoom) * Math.Pow(NotchZoom, amount / (double)WindowEvent.ScrollNotch), SheetView.MinZoom, SheetView.MaxZoom);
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
                return ScrollBy(view, 0, -view.ScrollY);
            }

            case Core.Input.Key.End:
            {
                return ScrollBy(view, 0, view.Layout.ExtentHeight - view.ScrollY);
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
    public static bool ScrollBy(SheetView view, double across, double down)
    {
        var x = view.ScrollX;
        var y = view.ScrollY;
        view.ScrollX += across;
        view.ScrollY += down;
        Clamp(view);
        if (Math.Abs(view.ScrollX - x) < Still && Math.Abs(view.ScrollY - y) < Still)
        {
            return false;
        }

        Moved(view);
        return true;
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

    /// <summary>Gives an event to the part of a view that handles its kind.</summary>
    /// <param name="host">The host.</param>
    /// <param name="view">The view the event is aimed at.</param>
    /// <param name="windowEvent">The event: a key press, the wheel, or the pointer's press, move or release.</param>
    /// <returns><see langword="true"/> when the view used it.</returns>
    private static bool Route(ElementHost host, SheetView view, in WindowEvent windowEvent)
    {
        // Target finds a view only for a key press, the wheel and the pointer's press, move and release, so what is left is a release.
        var kind = windowEvent.Kind;
        if (kind == WindowEventKind.KeyDown)
        {
            return view.Overlay?.Handle(windowEvent, new(-1, 0, 0)) == true || Key(host, view, windowEvent.Key, windowEvent.Held);
        }

        if (kind == WindowEventKind.Scrolled)
        {
            return Wheel(host, view, windowEvent);
        }

        if (kind == WindowEventKind.PointerDown)
        {
            return Press(host, view, windowEvent);
        }

        return kind == WindowEventKind.PointerMoved ? Move(host, view, windowEvent) : Release(host, view, windowEvent);
    }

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
            layout.Measure(source, view.Arrangement);
        }

        if (view.Fit != SheetFit.None && layout.Count > 0)
        {
            view.Follow(FitZoom(look, view, bounds));
        }

        var metrics = look.Metrics;
        var options = new SheetLayoutOptions(view.Arrangement, ScaleOf(look, view.Zoom), metrics.Spacing, metrics.Margin, bounds.Width) { IsRightToLeft = view.IsRightToLeft };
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
        return layout.IsStale || !ReferenceEquals(layout.Source, view.Source) || layout.Options.Arrangement != view.Arrangement;
    }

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
        var sheet = view.Layout.NearestTo(x, y);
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
        var single = view.Arrangement is SheetArrangement.Row or SheetArrangement.Wrapped;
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

        view.ScrollY = lead;
    }

    /// <summary>Keeps a view's scroll within its sheets.</summary>
    /// <param name="view">The view.</param>
    private static void Clamp(SheetView view)
    {
        var bounds = view.Bounds;
        var layout = view.Layout;
        view.ScrollX = Math.Clamp(double.IsFinite(view.ScrollX) ? view.ScrollX : 0, 0, Math.Max(0, layout.ExtentWidth - bounds.Width));
        view.ScrollY = Math.Clamp(double.IsFinite(view.ScrollY) ? view.ScrollY : 0, 0, Math.Max(0, layout.ExtentHeight - bounds.Height));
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

    /// <summary>Starts a drag of a scroll bar or of the sheets, or gives the press to the overlay.</summary>
    /// <param name="host">The host.</param>
    /// <param name="view">The view.</param>
    /// <param name="windowEvent">The press.</param>
    /// <returns><see langword="true"/> when the view used it.</returns>
    private static bool Press(ElementHost host, SheetView view, in WindowEvent windowEvent)
    {
        var x = windowEvent.X;
        var y = windowEvent.Y;
        var look = host.Look;
        var down = BarDown(look, view);
        var across = BarAcross(look, view);
        if (down.Width > 0 && down.Contains(x, y))
        {
            StartBarDrag(look, view, down, y, SheetDrag.Down);
        }
        else if (across.Width > 0 && across.Contains(x, y))
        {
            StartBarDrag(look, view, across, x, SheetDrag.Across);
        }
        else if (view.Overlay?.Handle(windowEvent, PointAt(view, x, y)) != true)
        {
            var choosing = view.PointerMode == SheetPointerMode.Choose;
            view.Dragging = choosing ? SheetDrag.Choose : SheetDrag.Sheets;
            view.ChooseStart = choosing ? PointAt(view, x, y) : default;
        }

        view.DragX = x;
        view.DragY = y;
        view.DragScrollX = view.ScrollX;
        view.DragScrollY = view.ScrollY;
        host.Pressed = view;
        if (host.Focused != view)
        {
            host.Focus(view);
            host.FocusVisible = false;
        }

        view.Invalidate(false);
        return true;
    }

    /// <summary>Starts dragging a scroll bar's thumb, or pages towards a press beside it.</summary>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    /// <param name="bar">The bar.</param>
    /// <param name="at">Where along the bar it was pressed.</param>
    /// <param name="part">Which bar it is, as a drag names it.</param>
    private static void StartBarDrag(ControlLook look, SheetView view, in LayoutRect bar, double at, SheetDrag part)
    {
        var thumb = Thumb(look, view, bar, part);
        var start = part == SheetDrag.Down ? thumb.Y : thumb.X;
        var end = part == SheetDrag.Down ? thumb.Bottom : thumb.Right;
        if (at < start || at > end)
        {
            var page = part == SheetDrag.Down ? view.Bounds.Height : view.Bounds.Width;
            var by = at < start ? -page : page;
            _ = part == SheetDrag.Down ? ScrollBy(view, 0, by) : ScrollBy(view, by, 0);
        }

        view.Dragging = part;
    }

    /// <summary>Follows a drag of a scroll bar or the sheets, or offers the move to the overlay.</summary>
    /// <param name="host">The host.</param>
    /// <param name="view">The view.</param>
    /// <param name="windowEvent">The move.</param>
    /// <returns><see langword="true"/> while the view drags; a move it only watches still reaches the tree.</returns>
    private static bool Move(ElementHost host, SheetView view, in WindowEvent windowEvent)
    {
        var look = host.Look;
        var layout = view.Layout;
        var bounds = view.Bounds;
        switch (view.Dragging)
        {
            case SheetDrag.Sheets:
            {
                view.ScrollX = view.DragScrollX - (windowEvent.X - view.DragX);
                view.ScrollY = view.DragScrollY - (windowEvent.Y - view.DragY);
                Moved(view);
                return true;
            }

            case SheetDrag.Choose:
            {
                view.Chose(new(view.ChooseStart, PointAt(view, windowEvent.X, windowEvent.Y), false));
                return true;
            }

            case SheetDrag.Down:
            {
                var bar = BarDown(look, view);
                var thumb = Thumb(look, view, bar, SheetDrag.Down);
                var travel = Math.Max(1, bar.Height - thumb.Height);
                view.ScrollY = view.DragScrollY + ((windowEvent.Y - view.DragY) * (layout.ExtentHeight - bounds.Height) / travel);
                Moved(view);
                return true;
            }

            case SheetDrag.Across:
            {
                var bar = BarAcross(look, view);
                var thumb = Thumb(look, view, bar, SheetDrag.Across);
                var travel = Math.Max(1, bar.Width - thumb.Width);
                view.ScrollX = view.DragScrollX + ((windowEvent.X - view.DragX) * (layout.ExtentWidth - bounds.Width) / travel);
                Moved(view);
                return true;
            }

            default:
            {
                _ = view.Overlay?.Handle(windowEvent, PointAt(view, windowEvent.X, windowEvent.Y));
                return false;
            }
        }
    }

    /// <summary>Ends a drag, or gives the release to the overlay.</summary>
    /// <param name="host">The host.</param>
    /// <param name="view">The view.</param>
    /// <param name="windowEvent">The release.</param>
    /// <returns><see langword="true"/> when the view used it.</returns>
    private static bool Release(ElementHost host, SheetView view, in WindowEvent windowEvent)
    {
        if (host.Pressed == view)
        {
            host.Pressed = null;
        }

        if (view.Dragging != SheetDrag.None)
        {
            // A drag of or over the sheets that never left the press is a click on the point under it; a drag that chose ends its span.
            var dragged = view.Dragging;
            var still = Math.Abs(windowEvent.X - view.DragX) <= ClickSlop && Math.Abs(windowEvent.Y - view.DragY) <= ClickSlop;
            var at = PointAt(view, windowEvent.X, windowEvent.Y);
            view.Dragging = SheetDrag.None;
            view.Invalidate(false);
            Ended(view, dragged, still, at);
            return true;
        }

        _ = view.Overlay?.Handle(windowEvent, PointAt(view, windowEvent.X, windowEvent.Y));
        return true;
    }

    /// <summary>Signals what a drag of or over the sheets came to: a click where it never moved, or the finished span it chose.</summary>
    /// <param name="view">The view.</param>
    /// <param name="dragged">What the drag moved.</param>
    /// <param name="still">Whether the pointer stayed where it was pressed.</param>
    /// <param name="at">The point under the release.</param>
    private static void Ended(SheetView view, SheetDrag dragged, bool still, SheetPoint at)
    {
        if (dragged is not (SheetDrag.Sheets or SheetDrag.Choose))
        {
            return;
        }

        if (still)
        {
            view.Clicked(at);
            return;
        }

        if (dragged == SheetDrag.Choose)
        {
            view.Chose(new(view.ChooseStart, at, true));
        }
    }

    /// <summary>Gets a scroll bar's thumb.</summary>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    /// <param name="bar">The bar.</param>
    /// <param name="part">Which bar.</param>
    /// <returns>The thumb.</returns>
    private static LayoutRect Thumb(ControlLook look, SheetView view, in LayoutRect bar, SheetDrag part)
    {
        var layout = view.Layout;
        return part == SheetDrag.Down
            ? ScrollPainter.ThumbBounds(look, bar, view.ScrollY / Math.Max(1, layout.ExtentHeight), view.Bounds.Height / Math.Max(1, layout.ExtentHeight))
            : ScrollPainter.ThumbBounds(look, bar, view.ScrollX / Math.Max(1, layout.ExtentWidth), view.Bounds.Width / Math.Max(1, layout.ExtentWidth));
    }

    /// <summary>Finds the view an event is aimed at.</summary>
    /// <param name="host">The host.</param>
    /// <param name="windowEvent">The event.</param>
    /// <returns>The view, or <see langword="null"/>.</returns>
    private static SheetView? Target(ElementHost host, in WindowEvent windowEvent) => windowEvent.Kind switch
    {
        WindowEventKind.KeyDown => host.Focused as SheetView,
        WindowEventKind.PointerMoved or WindowEventKind.PointerUp => host.Pressed as SheetView ?? ElementInput.HitTest(host, windowEvent.X, windowEvent.Y) as SheetView,

        // A right press is left to the tree, which opens the context menu.
        WindowEventKind.PointerDown when (windowEvent.Buttons & PointerButtons.Right) == 0 => ElementInput.HitTest(host, windowEvent.X, windowEvent.Y) as SheetView,
        WindowEventKind.Scrolled => ElementInput.HitTest(host, host.PointerAt.X, host.PointerAt.Y) as SheetView,
        _ => null,
    };
}
