// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Accessibility;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks a calendar's days as the parts a reader reads.</summary>
public sealed partial class CalendarViewTests
{
    /// <summary>A cell far outside the calendar's grid.</summary>
    private const int FarCell = 100;

    /// <summary>Verifies that the calendar has a part for each cell of its grid, each a table cell.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Parts_AreTheGridsCells()
    {
        IAccessibleParts parts = new CalendarView(CultureInfo.InvariantCulture);

        await Assert.That(parts.PartCount).IsEqualTo(Painting.CalendarPainter.Weeks * CalendarView.DaysInWeek);
        await Assert.That(parts.PartRole).IsEqualTo(AccessibleRole.TableCell);
    }

    /// <summary>Verifies that the focused part follows the keyboard's day.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FocusedPart_FollowsTheKeyboardDay()
    {
        var calendar = new CalendarView(CultureInfo.InvariantCulture);
        calendar.MoveTo(First);

        await Assert.That(((IAccessibleParts)calendar).FocusedPart).IsEqualTo(First.DayNumber - calendar.GridStart.DayNumber);
    }

    /// <summary>Verifies that the keyboard can be moved to a part, and not to one that is not there.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FocusPart_MovesTheKeyboardToTheCell()
    {
        var calendar = new CalendarView(CultureInfo.InvariantCulture);
        calendar.MoveTo(First);
        IAccessibleParts parts = calendar;

        var moved = parts.FocusPart(0);
        var before = parts.FocusPart(-1);
        var after = parts.FocusPart(FarCell);

        await Assert.That(moved).IsTrue();
        await Assert.That(before).IsFalse();
        await Assert.That(after).IsFalse();
        await Assert.That(parts.FocusedPart).IsEqualTo(0);
    }

    /// <summary>Verifies that choosing a part that is not there is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ChoosePart_OutsideTheGrid_IsRefused()
    {
        var calendar = new CalendarView(CultureInfo.InvariantCulture);
        var column = new Column();
        column.Add(calendar);
        using var driver = new ElementDriver(column);
        IAccessibleParts parts = calendar;

        await Assert.That(parts.ChoosePart(driver.Host, -1)).IsFalse();
        await Assert.That(parts.ChoosePart(driver.Host, FarCell)).IsFalse();
        await Assert.That(calendar.SelectedDate).IsNull();
    }

    /// <summary>Verifies that a part names its day in the culture's long form and says when it is marked, chosen or blocked.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DescribePart_NamesTheDayAndItsState()
    {
        var calendar = new CalendarView(CultureInfo.InvariantCulture) { SelectedDate = First, MarkedDates = [Second], BlockedDates = [First.AddDays(1)] };
        var column = new Column();
        column.Add(calendar);
        using var driver = new ElementDriver(column);
        calendar.MoveTo(First);
        var start = calendar.GridStart;
        IAccessibleParts parts = calendar;

        var chosen = parts.DescribePart(driver.Host.Look, First.DayNumber - start.DayNumber);
        var blocked = parts.DescribePart(driver.Host.Look, First.DayNumber - start.DayNumber + 1);
        var marked = parts.DescribePart(driver.Host.Look, Second.DayNumber - start.DayNumber);

        await Assert.That(chosen.Name).IsEqualTo(First.ToString("D", CultureInfo.InvariantCulture));
        await Assert.That(chosen.IsSelected).IsTrue();
        await Assert.That(blocked.IsDisabled).IsTrue();
        await Assert.That(blocked.IsSelected).IsFalse();
        await Assert.That(marked.Description).IsEqualTo(CalendarView.MarkedDescription);
        await Assert.That(marked.IsDisabled).IsFalse();
    }
}
