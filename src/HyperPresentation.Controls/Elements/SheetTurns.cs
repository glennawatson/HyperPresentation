// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Sheets;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Plays a <see cref="SheetView"/>'s turn from one row to the next while one shows at a time: it notices the row change between
/// frames, steps the effect, and draws the row left and the row reached in the order the effect needs. Nothing here allocates.
/// </summary>
internal static class SheetTurns
{
    /// <summary>Starts a turn when the view shows another row than in the last frame, and moves one that plays on.</summary>
    /// <param name="host">The host.</param>
    /// <param name="view">The view, settled for the frame.</param>
    internal static void Step(ElementHost host, SheetView view)
    {
        var layout = view.Layout;
        if (!layout.IsPaged || layout.RowCount == 0)
        {
            view.Shown = default;
            view.Turning = default;
            return;
        }

        var last = view.Shown;
        var row = ElementSheets.SlotShown(view);
        var isSame = ReferenceEquals(last.Source, layout.Source) && last.Options == layout.Options;
        if (!isSame)
        {
            view.Turning = default;
        }
        else if (last.Row != row)
        {
            view.Turning = view.Turn.Plays && !host.Look.ReduceMotion ? new(true, view.Turn, host.Time.GetTimestamp(), last.X, last.Y, 0) : default;
        }

        view.Shown = new(layout.Source, layout.Options, row, view.ScrollX, view.ScrollY);
        var run = view.Turning;
        if (!run.IsRunning)
        {
            return;
        }

        var share = host.Time.GetElapsedTime(run.Started).TotalSeconds / run.Turn.Seconds;
        if (share >= 1)
        {
            view.Turning = default;
            return;
        }

        view.Turning = run with { Progress = SheetTurnAreas.Eased(share) };
        host.IsAnimating = true;
    }

    /// <summary>Draws the frame of a turn that is playing, or the sheets as they are when none is.</summary>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    /// <param name="frame">The frame of the row reached.</param>
    /// <param name="clip">The part of the window the view may draw in.</param>
    /// <param name="backdrop">The colour around the sheets.</param>
    internal static void Draw(ControlLook look, SheetView view, in SheetFrame frame, in LayoutRect clip, uint backdrop)
    {
        var run = view.Turning;
        if (!run.IsRunning)
        {
            ElementSheetPainter.DrawSheets(look, view, frame);
            return;
        }

        var bounds = view.Bounds;
        var leaving = frame with
        {
            Viewport = new(run.LeavingX, run.LeavingY, bounds.Width, bounds.Height),
            OffsetX = bounds.X - Math.Round(run.LeavingX),
            OffsetY = bounds.Y - Math.Round(run.LeavingY),
        };

        switch (run.Turn.Effect)
        {
            case SheetTurnEffect.Fade:
            {
                ElementSheetPainter.DrawShown(look, view, leaving);
                frame.Pass.SetOpacity(run.Progress);
                ElementSheetPainter.DrawSheets(look, view, frame);
                frame.Pass.SetOpacity(1);
                break;
            }

            case SheetTurnEffect.Slide:
            {
                ElementSheetPainter.DrawSheets(look, view, frame with { Shift = Entering(run, bounds, false) });
                break;
            }

            case SheetTurnEffect.Push:
            {
                ElementSheetPainter.DrawShown(look, view, leaving with { Shift = Leaving(run, bounds, false) });
                ElementSheetPainter.DrawSheets(look, view, frame with { Shift = Entering(run, bounds, false) });
                break;
            }

            case SheetTurnEffect.Cover:
            {
                ElementSheetPainter.DrawShown(look, view, leaving);
                ElementSheetPainter.DrawSheets(look, view, frame with { Shift = Entering(run, bounds, true) });
                break;
            }

            case SheetTurnEffect.Uncover:
            {
                ElementSheetPainter.DrawSheets(look, view, frame);
                ElementSheetPainter.DrawShown(look, view, leaving with { Shift = Leaving(run, bounds, true) });
                break;
            }

            default:
            {
                ElementSheetPainter.DrawSheets(look, view, frame);
                Unreached(look, view, leaving, clip, backdrop);
                break;
            }
        }
    }

    /// <summary>Gets where the row reached is drawn while it slides in.</summary>
    /// <param name="run">The turn.</param>
    /// <param name="bounds">The view.</param>
    /// <param name="grows">Whether it grows from the turn's scale to its own size.</param>
    /// <returns>The shift.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private static SheetShift Entering(in SheetTurnRun run, in LayoutRect bounds, bool grows) =>
        Sized(SheetTurnAreas.Slide(run.Turn.Direction, 1 - run.Progress, bounds), bounds, grows ? (run.Turn.Scale - 1) * (1 - run.Progress) : 0);

    /// <summary>Gets where the row left is drawn while it slides out, the way the row reached comes in.</summary>
    /// <param name="run">The turn.</param>
    /// <param name="bounds">The view.</param>
    /// <param name="shrinks">Whether it ends at the turn's scale.</param>
    /// <returns>The shift.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private static SheetShift Leaving(in SheetTurnRun run, in LayoutRect bounds, bool shrinks) =>
        Sized(SheetTurnAreas.Slide(run.Turn.Direction, -run.Progress, bounds), bounds, shrinks ? (run.Turn.Scale - 1) * run.Progress : 0);

    /// <summary>Grows a shift about the middle of the view.</summary>
    /// <param name="shift">The shift.</param>
    /// <param name="bounds">The view.</param>
    /// <param name="grown">How much larger.</param>
    /// <returns>The shift with its size.</returns>
    private static SheetShift Sized(in SheetShift shift, in LayoutRect bounds, double grown) => shift with
    {
        Grown = grown,
        MiddleX = bounds.X + (bounds.Width / Divisors.Half),
        MiddleY = bounds.Y + (bounds.Height / Divisors.Half),
    };

    /// <summary>Draws the row left through the parts of the view the effect has not reached.</summary>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    /// <param name="leaving">The frame of the row left.</param>
    /// <param name="clip">The part of the window the view may draw in.</param>
    /// <param name="backdrop">The colour around the sheets.</param>
    private static void Unreached(ControlLook look, SheetView view, in SheetFrame leaving, in LayoutRect clip, uint backdrop)
    {
        Span<LayoutRect> areas = stackalloc LayoutRect[SheetTurnAreas.MostAreas];
        var count = SheetTurnAreas.Unreached(view.Turning, view.Bounds, areas);
        for (var i = 0; i < count; i++)
        {
            var area = areas[i].Intersect(clip);
            if (area.Width * area.Height <= 0)
            {
                continue;
            }

            leaving.Pass.SetClip(area);
            leaving.Pass.FillRect(area, backdrop);
            ElementSheetPainter.DrawShown(look, view, leaving);
        }

        leaving.Pass.SetClip(clip);
    }
}
