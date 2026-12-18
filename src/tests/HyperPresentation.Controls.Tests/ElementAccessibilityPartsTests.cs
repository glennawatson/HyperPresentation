// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the child nodes a reader gets for the days of a calendar, which any element with parts gets the same way.</summary>
public sealed class ElementAccessibilityPartsTests
{
    /// <summary>The viewport's side.</summary>
    private const int Side = 500;

    /// <summary>The cell of the day the tests choose.</summary>
    private const int ChosenCell = 10;

    /// <summary>The cell of a day the tests block.</summary>
    private const int BlockedCell = 11;

    /// <summary>The cell of a day the tests mark.</summary>
    private const int MarkedCell = 12;

    /// <summary>The cell of an ordinary day.</summary>
    private const int PlainCell = 20;

    /// <summary>The focus reports a calendar gives when its keyboard day moves once: the day first, then the day moved to.</summary>
    private const int FocusReports = 2;

    /// <summary>The day the keyboard starts on.</summary>
    private static readonly DateOnly Start = new(2026, 3, 15);

    /// <summary>Verifies that a calendar's node has a child for each cell, each named for its date, in order, with a place in the set.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Calendar_HasADayNodeForEachCell()
    {
        var calendar = Calendar();
        using var driver = Drive(calendar);
        using var tree = ElementAccessibility.Attach(driver.Host);

        var node = tree.Get(tree.IdOf(calendar))!;
        var day = tree.Get(node.Children[ChosenCell])!;

        await Assert.That(node.Role).IsEqualTo(AccessibleRole.Calendar);
        await Assert.That(node.Children.Length).IsEqualTo(CalendarPainter.Weeks * CalendarView.DaysInWeek);
        await Assert.That(day.Role).IsEqualTo(AccessibleRole.TableCell);
        await Assert.That(day.ParentId).IsEqualTo(node.Id);
        await Assert.That(day.Name).IsEqualTo(calendar.GridStart.AddDays(ChosenCell).ToString("D", CultureInfo.InvariantCulture));
        await Assert.That(day.PositionInSet).IsEqualTo(ChosenCell + 1);
        await Assert.That(day.SetSize).IsEqualTo(CalendarPainter.Weeks * CalendarView.DaysInWeek);
        await Assert.That(day.Children).IsEmpty();
        await Assert.That(day.Actions).IsEquivalentTo(["click"]);
        await Assert.That(tree.Get(node.Children[0])!.Id).IsEqualTo(node.Children[0]);
    }

    /// <summary>Verifies that a day carries its own selected, disabled and marked state, and no other day does.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Days_CarrySelectedDisabledAndMarkedState()
    {
        var calendar = Calendar();
        calendar.IsRange = true;
        calendar.SelectedDate = calendar.GridStart.AddDays(ChosenCell);
        calendar.RangeEnd = calendar.GridStart.AddDays(ChosenCell + 1 + 1);
        calendar.BlockedDates = [calendar.GridStart.AddDays(BlockedCell)];
        calendar.MarkedDates = [calendar.GridStart.AddDays(MarkedCell)];
        using var driver = Drive(calendar);
        using var tree = ElementAccessibility.Attach(driver.Host);
        var children = tree.Get(tree.IdOf(calendar))!.Children;

        var chosen = tree.Get(children[ChosenCell])!;
        var blocked = tree.Get(children[BlockedCell])!;
        var marked = tree.Get(children[MarkedCell])!;
        var plain = tree.Get(children[PlainCell])!;

        await Assert.That(chosen.States & AccessibleStates.Selected).IsEqualTo(AccessibleStates.Selected);
        await Assert.That(blocked.States & AccessibleStates.Selected).IsEqualTo(AccessibleStates.Selected);
        await Assert.That(marked.States & AccessibleStates.Selected).IsEqualTo(AccessibleStates.Selected);
        await Assert.That(plain.States & AccessibleStates.Selected).IsEqualTo(AccessibleStates.None);
        await Assert.That(blocked.States & AccessibleStates.Enabled).IsEqualTo(AccessibleStates.None);
        await Assert.That(blocked.Actions).IsEmpty();
        await Assert.That(plain.States & AccessibleStates.Enabled).IsEqualTo(AccessibleStates.Enabled);
        await Assert.That(plain.States & AccessibleStates.Showing).IsEqualTo(AccessibleStates.Showing);
        await Assert.That(marked.Description).IsEqualTo("marked");
        await Assert.That(plain.Description).IsEmpty();
        await Assert.That(chosen.Bounds.Width).IsGreaterThan(0);
    }

    /// <summary>Verifies that every day of a disabled calendar is disabled.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Days_OfADisabledCalendar_AreDisabled()
    {
        var calendar = Calendar();
        calendar.IsEnabled = false;
        using var driver = Drive(calendar);
        using var tree = ElementAccessibility.Attach(driver.Host);

        var day = tree.Get(tree.Get(tree.IdOf(calendar))!.Children[PlainCell])!;

        await Assert.That(day.States & AccessibleStates.Enabled).IsEqualTo(AccessibleStates.None);
        await Assert.That(tree.DoAction(day.Id, 0)).IsFalse();
        await Assert.That(tree.Focus(day.Id)).IsFalse();
    }

    /// <summary>Verifies that the days of a calendar that is shown are showing, and the days of a hidden calendar are not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Days_OfAHiddenCalendar_AreNotShowing()
    {
        var calendar = Calendar();
        using var driver = Drive(calendar);
        using var tree = ElementAccessibility.Attach(driver.Host);
        var shown = tree.Get(tree.Get(tree.IdOf(calendar))!.Children[PlainCell])!.States;

        calendar.IsVisible = false;
        var hidden = tree.Get(tree.Get(tree.IdOf(calendar))!.Children[PlainCell])!.States;

        using (Assert.Multiple())
        {
            await Assert.That(shown & AccessibleStates.Showing).IsEqualTo(AccessibleStates.Showing);
            await Assert.That(hidden & AccessibleStates.Showing).IsEqualTo(AccessibleStates.None);
        }
    }

    /// <summary>Verifies that a point over a day finds the day's node and a point over the heading finds the calendar.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HitTest_FindsTheDayUnderThePoint()
    {
        var calendar = Calendar();
        using var driver = Drive(calendar);
        using var tree = ElementAccessibility.Attach(driver.Host);
        var cell = CalendarPainter.CellBounds(driver.Host.Look, calendar.Bounds, PlainCell);
        var children = tree.Get(tree.IdOf(calendar))!.Children;

        var onDay = tree.HitTest((int)cell.X + 1, (int)cell.Y + 1);
        var onHeading = tree.HitTest((int)calendar.Bounds.X + 1, (int)calendar.Bounds.Y + 1);

        await Assert.That(onDay).IsEqualTo(children[PlainCell]);
        await Assert.That(onHeading).IsEqualTo(tree.IdOf(calendar));
    }

    /// <summary>Verifies that the default action of a day chooses it, and a blocked day, a wrong action or a gone day refuses.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DoAction_OnADay_ChoosesIt()
    {
        var calendar = Calendar();
        calendar.BlockedDates = [calendar.GridStart.AddDays(BlockedCell)];
        using var driver = Drive(calendar);
        using var tree = ElementAccessibility.Attach(driver.Host);
        var children = tree.Get(tree.IdOf(calendar))!.Children;

        var blocked = tree.DoAction(children[BlockedCell], 0);
        var wrong = tree.DoAction(children[ChosenCell], 1);
        var chosen = tree.DoAction(children[ChosenCell], 0);

        await Assert.That(blocked).IsFalse();
        await Assert.That(wrong).IsFalse();
        await Assert.That(chosen).IsTrue();
        await Assert.That(calendar.SelectedDate).IsEqualTo(calendar.GridStart.AddDays(ChosenCell));
    }

    /// <summary>Verifies that a day chosen from a reader in a picker's calendar gives the picker the date and closes the calendar.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DoAction_OnADayInAPickersCalendar_ClosesIt()
    {
        var picker = new DatePicker(CultureInfo.InvariantCulture);
        var column = new Column();
        column.Add(picker);
        using var driver = new ElementDriver(column, Side, Side);
        using var tree = ElementAccessibility.Attach(driver.Host);
        ElementDates.Open(driver.Host, picker);
        driver.Paint();

        var days = tree.Get(tree.IdOf(picker.Picker))!.Children;
        var chosen = tree.DoAction(days[ChosenCell], 0);

        await Assert.That(chosen).IsTrue();
        await Assert.That(picker.Date).IsEqualTo(picker.Picker.GridStart.AddDays(ChosenCell));
        await Assert.That(driver.Host.Popup).IsNull();
    }

    /// <summary>Verifies that focusing a day focuses the calendar and moves the keyboard there, even on a blocked day.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Focus_OnADay_MovesTheKeyboardThere()
    {
        var calendar = Calendar();
        calendar.BlockedDates = [calendar.GridStart.AddDays(BlockedCell)];
        using var driver = Drive(calendar);
        using var tree = ElementAccessibility.Attach(driver.Host);
        var children = tree.Get(tree.IdOf(calendar))!.Children;

        var focused = tree.Focus(children[PlainCell]);
        var onPlain = tree.FocusedId;
        var onBlocked = tree.Focus(children[BlockedCell]) && tree.FocusedId == children[BlockedCell];

        await Assert.That(focused).IsTrue();
        await Assert.That(driver.Host.Focused).IsEqualTo(calendar);
        await Assert.That(onPlain).IsEqualTo(children[PlainCell]);
        await Assert.That(onBlocked).IsTrue();
        await Assert.That(calendar.Current).IsEqualTo(calendar.GridStart.AddDays(BlockedCell));
    }

    /// <summary>Verifies that the keyboard's day is the focused node and a reader is told each time it moves.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Sync_TellsReadersWhichDayTheKeyboardIsOn()
    {
        var calendar = Calendar();
        using var driver = Drive(calendar);
        using var tree = ElementAccessibility.Attach(driver.Host);
        var told = new List<AccessibleChange>();
        using var watch = tree.Changes.SubscribeSafe(told.Add);
        var children = tree.Get(tree.IdOf(calendar))!.Children;

        driver.Host.Focus(calendar);
        tree.Sync();
        var first = ((IAccessibleParts)calendar).FocusedPart;
        _ = driver.Key(Key.Right);
        tree.Sync();
        tree.Sync();

        var focuses = told.Where(static change => change.Kind == AccessibleChangeKind.Focus).ToArray();
        await Assert.That(focuses.Length).IsEqualTo(FocusReports);
        await Assert.That(focuses[0].NodeId).IsEqualTo(children[first]);
        await Assert.That(focuses[0].Current!.States & AccessibleStates.Focused).IsEqualTo(AccessibleStates.Focused);
        await Assert.That(focuses[1].NodeId).IsEqualTo(children[first + 1]);
        await Assert.That(tree.FocusedId).IsEqualTo(children[first + 1]);
    }

    /// <summary>Verifies that choosing the end of a run in a focused calendar reports the day the keyboard moved to.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Sync_TellsReadersWhenARunIsChosenInAFocusedCalendar()
    {
        var calendar = Calendar();
        calendar.IsRange = true;
        using var driver = Drive(calendar);
        using var tree = ElementAccessibility.Attach(driver.Host);
        var told = new List<AccessibleChange>();
        driver.Host.Focus(calendar);
        tree.Sync();
        using var watch = tree.Changes.SubscribeSafe(told.Add);

        calendar.Choose(Start);
        calendar.Choose(Start.AddDays(1));
        tree.Sync();

        await Assert.That(told.Count).IsEqualTo(1);
        await Assert.That(told[0].Kind).IsEqualTo(AccessibleChangeKind.Focus);
        await Assert.That(told[0].NodeId).IsEqualTo(tree.Get(tree.IdOf(calendar))!.Children[((IAccessibleParts)calendar).FocusedPart]);
    }

    /// <summary>Verifies that the focus is the calendar itself when the keyboard's day is not one of the cells.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FocusedId_WhenTheKeyboardDayIsOffTheGrid_IsTheCalendar()
    {
        var calendar = new CalendarView(CultureInfo.InvariantCulture);
        calendar.MoveTo(DateOnly.MaxValue);
        using var driver = Drive(calendar);
        using var tree = ElementAccessibility.Attach(driver.Host);

        driver.Host.Focus(calendar);

        await Assert.That(((IAccessibleParts)calendar).FocusedPart).IsEqualTo(-1);
        await Assert.That(tree.FocusedId).IsEqualTo(tree.IdOf(calendar));
    }

    /// <summary>Verifies that a calendar taken out of the tree takes its days with it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DetachBranch_ForgetsTheDays()
    {
        var calendar = Calendar();
        using var driver = Drive(calendar);
        using var tree = ElementAccessibility.Attach(driver.Host);
        var day = tree.Get(tree.IdOf(calendar))!.Children[PlainCell];

        tree.DetachBranch(calendar);

        await Assert.That(tree.Get(day)).IsNull();
    }

    /// <summary>Verifies that a tree that is disposed forgets the days.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_ForgetsTheDays()
    {
        var calendar = Calendar();
        using var driver = Drive(calendar);
        var tree = ElementAccessibility.Attach(driver.Host);
        var day = tree.Get(tree.IdOf(calendar))!.Children[PlainCell];

        tree.Dispose();

        await Assert.That(tree.Get(day)).IsNull();
    }

    /// <summary>Makes a calendar on the month the tests are set in.</summary>
    /// <returns>The calendar.</returns>
    private static CalendarView Calendar()
    {
        var calendar = new CalendarView(CultureInfo.InvariantCulture);
        calendar.MoveTo(Start);
        return calendar;
    }

    /// <summary>Puts a calendar in a driven window and draws it once.</summary>
    /// <param name="calendar">The calendar.</param>
    /// <returns>The driver.</returns>
    private static ElementDriver Drive(CalendarView calendar)
    {
        var column = new Column();
        column.Add(calendar);
        var driver = new ElementDriver(column, Side, Side);
        driver.Paint();
        return driver;
    }
}
