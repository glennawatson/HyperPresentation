// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Sheets;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Tests for going to a place on the sheets of a view, and for the place it says it is at.</summary>
public sealed class SheetGoalsTests
{
    /// <summary>The sheets of the source.</summary>
    private const int Sheets = 4;

    /// <summary>A sheet in the middle of the document.</summary>
    private const int Second = 1;

    /// <summary>Half way down a sheet.</summary>
    private const double Half = 0.5;

    /// <summary>The share of the view an area is put down.</summary>
    private const double AreaShare = 1.0 / 3.0;

    /// <summary>Where an area starts down a sheet, in its units.</summary>
    private const double Down = 500;

    /// <summary>Where an area starts across a sheet, past what the view shows when it is zoomed in.</summary>
    private const double Across = 400;

    /// <summary>An area's width and height.</summary>
    private const double Size = 20;

    /// <summary>A zoom at which a sheet is wider than the view.</summary>
    private const double Wide = 2;

    /// <summary>The most a place may differ from what it should be, in pixels.</summary>
    private const double Slack = 1;

    /// <summary>The most a share may differ from what it should be.</summary>
    private const double ShareSlack = 0.001;

    /// <summary>Verifies that a spot goes to the top of the view, that the view says it is there, and that the sheet is the current one with no signal of its own.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Spot_GoesToTheTop()
    {
        using var fixture = Painted();
        var view = fixture.View;
        var spots = new List<SheetSpot>();
        var sheets = 0;
        using var watch = view.SpotChanged.SubscribeSafe(spots.Add);
        using var reached = view.CurrentSheetChanged.SubscribeSafe(_ => sheets++);

        view.Goal = new(1, new(Second, Half));
        fixture.Paint();
        fixture.Paint();

        using (Assert.Multiple())
        {
            await Assert.That(spots).HasSingleItem();
            await Assert.That(spots[0].Sheet).IsEqualTo(Second);
            await Assert.That(spots[0].Down).IsEqualTo(Half).Within(ShareSlack);
            await Assert.That(view.CurrentSheet).IsEqualTo(Second);
            await Assert.That(sheets).IsEqualTo(0);
        }
    }

    /// <summary>Verifies that the same goal is not gone to twice, that another version goes there again, and that one on no sheet or with no real share is safe.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Version_GoesToTheSamePlaceAgain()
    {
        using var fixture = Painted();
        var view = fixture.View;
        var goal = new SheetGoal(1, new(Second, 0));
        view.Goal = goal;
        fixture.Paint();
        var there = view.ScrollY;
        _ = ElementSheets.ScrollBy(view, 0, -there);

        view.Goal = goal;
        fixture.Paint();
        var same = view.ScrollY;
        view.Goal = goal with { Version = goal.Version + 1 };
        fixture.Paint();
        var again = view.ScrollY;
        view.Goal = new(0, new(Sheets, 0));
        fixture.Paint();
        var none = view.ScrollY;
        view.Goal = new(0, new(Second, double.NaN));
        fixture.Paint();

        using (Assert.Multiple())
        {
            await Assert.That(there).IsGreaterThan(0);
            await Assert.That(same).IsEqualTo(0);
            await Assert.That(again).IsEqualTo(there);
            await Assert.That(none).IsEqualTo(there);
            await Assert.That(view.ScrollY).IsEqualTo(there);
        }
    }

    /// <summary>Verifies that an area goes a third of the way down the view and into it across, even on the sheet already shown.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Area_GoesAThirdDown()
    {
        using var fixture = Painted();
        var view = fixture.View;
        view.Zoom = Wide;
        fixture.Paint();

        view.Goal = new(1, default) { Area = new(0, Across, Down, Size, Size) };
        fixture.Paint();
        var at = ElementSheets.PlaceOf(view, 0).ToWindow(Across, Down);

        using (Assert.Multiple())
        {
            await Assert.That(at.Y - view.Bounds.Y).IsEqualTo(view.Bounds.Height * AreaShare).Within(Slack);
            await Assert.That(at.X).IsBetween(view.Bounds.X, view.Bounds.Right);
            await Assert.That(view.Zoom).IsEqualTo(Wide);
        }
    }

    /// <summary>Verifies that a gentle goal leaves the view alone while its area shows, and otherwise scrolls no more than it takes, each way.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Gentle_ScrollsTheLeast()
    {
        using var fixture = Painted();
        var view = fixture.View;
        view.Goal = Gentle(1, Size);
        fixture.Paint();
        var shown = view.ScrollY;
        view.Goal = Gentle(1, Down);
        fixture.Paint();
        var foot = ElementSheets.PlaceOf(view, 0).ToWindow(0, Down + Size).Y;
        var moved = view.ScrollY;
        view.Goal = Gentle(1, 0);
        fixture.Paint();
        var back = view.ScrollY;
        view.Goal = Gentle(1, Down) with { Area = new(0, 0, Size, Size, Down + Down) };
        fixture.Paint();
        var top = ElementSheets.PlaceOf(view, 0).ToWindow(0, Size).Y;

        using (Assert.Multiple())
        {
            await Assert.That(shown).IsEqualTo(0);
            await Assert.That(moved).IsGreaterThan(0);
            await Assert.That(foot).IsLessThanOrEqualTo(view.Bounds.Bottom);
            await Assert.That(back).IsLessThan(moved);
            await Assert.That(top).IsGreaterThanOrEqualTo(view.Bounds.Y);
        }
    }

    /// <summary>Verifies that sheets in a row go to the side they are read from, and keep the current sheet as the place.</summary>
    /// <param name="isRightToLeft">Whether the row reads from right to left.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Row_GoesAcross(bool isRightToLeft)
    {
        using var fixture = Painted();
        var view = fixture.View;
        view.Arrangement = SheetArrangement.Row;
        view.IsRightToLeft = isRightToLeft;
        fixture.Paint();

        view.Goal = new(1, new(Second, 0));
        fixture.Paint();
        var place = ElementSheets.PlaceOf(view, Second).Bounds;
        var margin = view.Layout.Options.Margin;
        var edge = isRightToLeft ? view.Bounds.Right - place.Right : place.X - view.Bounds.X;

        await Assert.That(edge).IsEqualTo(margin).Within(Slack);
        await Assert.That(view.Spot.Sheet).IsEqualTo(Second);
    }

    /// <summary>Verifies that the current one of two sheets side by side is the reader's place, and that a view with no sheets is at none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Spot_IsTheCurrentSheetOfItsRow()
    {
        using var fixture = Painted();
        var view = fixture.View;
        view.Arrangement = SheetArrangement.Spread;
        view.Goal = new(1, new(Second, 0));
        fixture.Paint();
        var beside = view.Spot;
        view.Source = null;
        fixture.Paint();

        await Assert.That(beside.Sheet).IsEqualTo(Second);
        await Assert.That(view.Spot).IsEqualTo(beside);
        await Assert.That(SheetGoals.SpotOf(view).Sheet).IsEqualTo(-1);
    }

    /// <summary>Makes a view of some sheets, painted once.</summary>
    /// <returns>The fixture.</returns>
    private static SheetViewFixture Painted()
    {
        var fixture = new SheetViewFixture(Sheets);
        fixture.Paint();
        return fixture;
    }

    /// <summary>Makes a gentle goal for a small area on the first sheet.</summary>
    /// <param name="version">The version.</param>
    /// <param name="down">Where it starts down the sheet.</param>
    /// <returns>The goal.</returns>
    private static SheetGoal Gentle(int version, double down) => new(version, default) { Area = new(0, 0, down, Size, Size), IsGentle = true };
}
