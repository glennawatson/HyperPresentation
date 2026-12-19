// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Sheets;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Scrolls a <see cref="SheetView"/> by itself: at the speed the app asks for, gliding or a line at a time while motion is reduced,
/// and past an edge of the view while a drag that chooses is held outside it.
/// </summary>
internal static class SheetTravels
{
    /// <summary>The longest time one frame may cover, so a pause in frames never turns into a jump.</summary>
    private const double LongestFrame = 0.25;

    /// <summary>How fast a drag outside the view scrolls, in view pixels a second for each pixel outside.</summary>
    private const double DragPull = 8;

    /// <summary>The rows a line step scrolls, the same as an arrow key.</summary>
    private const int RowsPerLine = 2;

    /// <summary>Scrolls a view for the time since its last frame, when something scrolls it.</summary>
    /// <param name="host">The host.</param>
    /// <param name="view">The view, laid out.</param>
    internal static void Step(ElementHost host, SheetView view)
    {
        var pull = Pull(host, view);
        var speed = view.ScrollSpeed * host.Look.Metrics.DisplayScale;
        if ((speed <= 0 && pull == default) || view.Layout.Count == 0)
        {
            view.Travel = view.Travel with { IsMoving = false, Owed = 0 };
            return;
        }

        var now = host.Time.GetTimestamp();
        var last = view.Travel;
        var seconds = last.IsMoving ? Math.Min(host.Time.GetElapsedTime(last.At, now).TotalSeconds, LongestFrame) : 0;
        view.Travel = last with { IsMoving = true, At = now };
        host.IsAnimating = true;
        if (pull != default)
        {
            _ = ElementSheets.ScrollBy(view, pull.X * DragPull * seconds, pull.Y * DragPull * seconds);
            view.Chose(new(view.ChooseStart, ElementSheets.PointNear(view, host.PointerAt.X, host.PointerAt.Y), false));
            return;
        }

        Glide(host, view, speed * seconds);
    }

    /// <summary>Scrolls down by the distance owed, whole lines of it while motion is reduced, and stops at the end.</summary>
    /// <param name="host">The host.</param>
    /// <param name="view">The view.</param>
    /// <param name="distance">The distance the frame adds.</param>
    private static void Glide(ElementHost host, SheetView view, double distance)
    {
        var owed = view.Travel.Owed + distance;
        var line = (double)host.Look.Metrics.RowHeight * RowsPerLine;
        var due = host.Look.ReduceMotion ? Math.Floor(owed / line) * line : owed;

        // A distance too small to scroll waits for the next frame, so a fast display never looks like the end of the sheets.
        if (due < ElementSheets.Still)
        {
            view.Travel = view.Travel with { Owed = owed };
            return;
        }

        view.Travel = view.Travel with { Owed = owed - due };
        if (!ElementSheets.ScrollBy(view, 0, due, view.Bounds.Height))
        {
            view.StopScrolling();
        }
    }

    /// <summary>Gets how far outside the view the pointer is while a drag that chooses is held.</summary>
    /// <param name="host">The host.</param>
    /// <param name="view">The view.</param>
    /// <returns>The distances, as the corner of an empty box; zero inside the view.</returns>
    private static LayoutRect Pull(ElementHost host, SheetView view)
    {
        if (view.Dragging != SheetDrag.Choose)
        {
            return default;
        }

        var at = host.PointerAt;
        var bounds = view.Bounds;
        return new(Outside(at.X, bounds.X, bounds.Right), Outside(at.Y, bounds.Y, bounds.Bottom), 0, 0);
    }

    /// <summary>Gets how far a value is outside a range: negative before it, positive after it.</summary>
    /// <param name="value">The value.</param>
    /// <param name="from">The range's start.</param>
    /// <param name="to">The range's end.</param>
    /// <returns>The distance.</returns>
    private static double Outside(double value, double from, double to) => value - Math.Clamp(value, from, Math.Max(from, to));
}
