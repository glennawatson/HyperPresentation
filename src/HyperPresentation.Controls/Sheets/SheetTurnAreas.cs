// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Sheets;

/// <summary>Works out which parts of a view a turn has not reached yet, and how far a sliding sheet still has to travel.</summary>
internal static class SheetTurnAreas
{
    /// <summary>The most areas an effect leaves uncovered: the cells of a dissolve.</summary>
    internal const int MostAreas = CellColumns * CellRows;

    /// <summary>The columns of cells a dissolve or glitter is made of.</summary>
    private const int CellColumns = 16;

    /// <summary>The rows of cells a dissolve or glitter is made of.</summary>
    private const int CellRows = 12;

    /// <summary>The multiplier that scrambles a cell's number into its place in the order cells open.</summary>
    private const uint Scramble = 2_654_435_761U;

    /// <summary>The bits the scrambled number is shifted down by, leaving its best mixed bits.</summary>
    private const int ScrambleShift = 8;

    /// <summary>The mask of the bits kept after the shift.</summary>
    private const uint ScrambleMask = 0xFFFFFF;

    /// <summary>The share of the time the cells open over; the rest is left so every cell has opened before the effect ends.</summary>
    private const double OpenSpread = 0.9;

    /// <summary>The share of a glitter cell's opening time that comes from where it is and not from chance.</summary>
    private const double GlitterSweep = 0.5;

    /// <summary>The strips blinds are made of.</summary>
    private const int BlindStrips = 8;

    /// <summary>The bands above and below a growing box, and the sides beside it.</summary>
    private const int BoxBands = 2;

    /// <summary>Half, for the middle of an area.</summary>
    private const double Half = 0.5;

    /// <summary>Degrees in a quarter turn.</summary>
    private const int QuarterTurn = 90;

    /// <summary>Degrees in a full turn.</summary>
    private const int FullTurn = 360;

    /// <summary>The way from left to right.</summary>
    private const int Rightwards = 0;

    /// <summary>The way from the bottom to the top, in quarter turns.</summary>
    private const int Upwards = 1;

    /// <summary>The way from right to left, in quarter turns.</summary>
    private const int Leftwards = 2;

    /// <summary>The constant of the smooth step curve.</summary>
    private const double SmoothBase = 3;

    /// <summary>The slope of the smooth step curve.</summary>
    private const double SmoothSlope = 2;

    /// <summary>Eases a share of the time so a turn starts and ends gently.</summary>
    /// <param name="share">The share, from 0 to 1.</param>
    /// <returns>How far the turn has played.</returns>
    internal static double Eased(double share) => share * share * (SmoothBase - (SmoothSlope * share));

    /// <summary>Gets how far a sliding sheet is from its place.</summary>
    /// <param name="direction">The way it slides, in degrees anticlockwise from left to right.</param>
    /// <param name="left">The share of the way still to go.</param>
    /// <param name="view">The view.</param>
    /// <returns>The shift.</returns>
    internal static SheetShift Slide(int direction, double left, in LayoutRect view) => Quarter(direction) switch
    {
        Rightwards => new(-view.Width * left, 0, 0, 0, 0),
        Upwards => new(0, view.Height * left, 0, 0, 0),
        Leftwards => new(view.Width * left, 0, 0, 0, 0),
        _ => new(0, -view.Height * left, 0, 0, 0),
    };

    /// <summary>Gets the areas of the view a revealing effect has not reached.</summary>
    /// <param name="run">The turn playing.</param>
    /// <param name="view">The view.</param>
    /// <param name="areas">Receives the areas; <see cref="MostAreas"/> long.</param>
    /// <returns>How many areas were written; none for an effect that reveals nothing.</returns>
    internal static int Unreached(in SheetTurnRun run, in LayoutRect view, Span<LayoutRect> areas)
    {
        switch (run.Turn.Effect)
        {
            case SheetTurnEffect.Wipe:
            {
                areas[0] = Wipe(view, run.Turn.Direction, run.Progress);
                return 1;
            }

            case SheetTurnEffect.Split:
            {
                return Split(view, run.Turn, run.Progress, areas);
            }

            case SheetTurnEffect.Blinds:
            {
                return Blinds(view, run.Turn.IsVertical, run.Progress, areas);
            }

            case SheetTurnEffect.Dissolve:
            {
                return Cells(view, run.Progress, 0, areas);
            }

            case SheetTurnEffect.Glitter:
            {
                return Cells(view, run.Progress, GlitterSweep, areas);
            }

            case SheetTurnEffect.Box:
            {
                return Box(view, run.Turn.IsInward, run.Progress, areas);
            }

            default:
            {
                return 0;
            }
        }
    }

    /// <summary>Gets the nearest of the four straight ways, in quarter turns anticlockwise from left to right.</summary>
    /// <param name="degrees">The way in degrees.</param>
    /// <returns>The quarter turns, from 0 to 3.</returns>
    private static int Quarter(int degrees) => (((degrees % FullTurn) + FullTurn + (QuarterTurn >> 1)) % FullTurn) / QuarterTurn;

    /// <summary>Gets the part a wipe has not reached.</summary>
    /// <param name="view">The view.</param>
    /// <param name="direction">The way it sweeps, in degrees.</param>
    /// <param name="progress">How far it has gone.</param>
    /// <returns>The area.</returns>
    private static LayoutRect Wipe(in LayoutRect view, int direction, double progress) => Quarter(direction) switch
    {
        Rightwards => new(view.X + (view.Width * progress), view.Y, view.Width * (1 - progress), view.Height),
        Upwards => new(view.X, view.Y, view.Width, view.Height * (1 - progress)),
        Leftwards => new(view.X, view.Y, view.Width * (1 - progress), view.Height),
        _ => new(view.X, view.Y + (view.Height * progress), view.Width, view.Height * (1 - progress)),
    };

    /// <summary>Gets what a split has not reached: the middle while its lines close in, or the two sides while they open out.</summary>
    /// <param name="view">The view.</param>
    /// <param name="turn">The turn.</param>
    /// <param name="progress">How far it has gone.</param>
    /// <param name="areas">Receives the areas.</param>
    /// <returns>How many areas were written.</returns>
    private static int Split(in LayoutRect view, in SheetTurn turn, double progress, Span<LayoutRect> areas)
    {
        var rest = 1 - progress;
        var across = turn.IsVertical ? view.Width : 0;
        var down = turn.IsVertical ? 0 : view.Height;
        var width = view.Width - across;
        var height = view.Height - down;
        if (turn.IsInward)
        {
            areas[0] = new(view.X + (across * progress * Half), view.Y + (down * progress * Half), width + (across * rest), height + (down * rest));
            return 1;
        }

        var side = rest * Half;
        areas[0] = new(view.X, view.Y, width + (across * side), height + (down * side));
        areas[1] = new(view.X + (across * (1 - side)), view.Y + (down * (1 - side)), width + (across * side), height + (down * side));
        return 1 + 1;
    }

    /// <summary>Gets what blinds have not reached: each strip opens from its start.</summary>
    /// <param name="view">The view.</param>
    /// <param name="upright">Whether the strips stand upright.</param>
    /// <param name="progress">How far they have opened.</param>
    /// <param name="areas">Receives the areas.</param>
    /// <returns>How many areas were written.</returns>
    private static int Blinds(in LayoutRect view, bool upright, double progress, Span<LayoutRect> areas)
    {
        var rest = 1 - progress;
        for (var i = 0; i < BlindStrips; i++)
        {
            if (upright)
            {
                var strip = view.Width / BlindStrips;
                areas[i] = new(view.X + (strip * (i + progress)), view.Y, strip * rest, view.Height);
            }
            else
            {
                var strip = view.Height / BlindStrips;
                areas[i] = new(view.X, view.Y + (strip * (i + progress)), view.Width, strip * rest);
            }
        }

        return BlindStrips;
    }

    /// <summary>Gets what a box has not reached: the frame around a growing box, or the box left as a frame closes in.</summary>
    /// <param name="view">The view.</param>
    /// <param name="inward">Whether it closes in from the edges.</param>
    /// <param name="progress">How far it has gone.</param>
    /// <param name="areas">Receives the areas.</param>
    /// <returns>How many areas were written.</returns>
    private static int Box(in LayoutRect view, bool inward, double progress, Span<LayoutRect> areas)
    {
        var share = (inward ? progress : 1 - progress) * Half;
        var inner = new LayoutRect(view.X + (view.Width * share), view.Y + (view.Height * share), view.Width * (1 - share - share), view.Height * (1 - share - share));
        if (inward)
        {
            areas[0] = inner;
            return 1;
        }

        // Two bands lie above and below the box, and two sides beside it.
        var sides = areas[BoxBands..];
        areas[0] = new(view.X, view.Y, view.Width, inner.Y - view.Y);
        areas[1] = new(view.X, inner.Bottom, view.Width, view.Bottom - inner.Bottom);
        sides[0] = new(view.X, inner.Y, inner.X - view.X, inner.Height);
        sides[1] = new(inner.Right, inner.Y, view.Right - inner.Right, inner.Height);
        return BoxBands + BoxBands;
    }

    /// <summary>
    /// Gets the cells a dissolve or glitter has not opened. Each opens at a time set by its number, scrambled so they open in no
    /// pattern; a glitter mixes in how far along the view the cell is, so the opening sweeps across with sparkle ahead of it.
    /// </summary>
    /// <param name="view">The view.</param>
    /// <param name="progress">How far the effect has played.</param>
    /// <param name="sweep">The share of the opening time that comes from the cell's place.</param>
    /// <param name="areas">Receives the cells.</param>
    /// <returns>How many areas were written.</returns>
    private static int Cells(in LayoutRect view, double progress, double sweep, Span<LayoutRect> areas)
    {
        var width = view.Width / CellColumns;
        var height = view.Height / CellRows;
        var count = 0;
        for (var cell = 0; cell < MostAreas; cell++)
        {
            var row = cell / CellColumns;
            var column = cell % CellColumns;
            var chance = (double)((((uint)cell * Scramble) >> ScrambleShift) & ScrambleMask) / (ScrambleMask + 1);
            var place = (column + row) / (double)(CellColumns + CellRows);
            if (((chance * (1 - sweep)) + (place * sweep)) * OpenSpread < progress)
            {
                continue;
            }

            areas[count] = new(view.X + (width * column), view.Y + (height * row), width, height);
            count++;
        }

        return count;
    }
}
