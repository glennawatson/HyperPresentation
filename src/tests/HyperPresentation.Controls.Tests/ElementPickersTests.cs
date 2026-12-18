// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Input;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the pickers of colours, dates and times: keys, clicks, hovering and drawing.</summary>
public sealed class ElementPickersTests
{
    /// <summary>A cell inside the month's grid.</summary>
    private const int DayCell = 10;

    /// <summary>The first day the calendars open on.</summary>
    private static readonly DateOnly Start = new(2026, 3, 15);

    /// <summary>A clock that stands at the first day.</summary>
    private static readonly FixedTime Clock = new(new(2026, 3, 15, 9, 30, 0, TimeSpan.Zero));

    /// <summary>Verifies the colour picker's keys, clicks, hover and the name a reader speaks.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ColorPicker_KeysClicksAndNames()
    {
        var picker = new ColorPicker();
        var empty = new ColorPicker { Colors = [] };
        var column = new Column();
        column.Add(picker);
        column.Add(empty);
        using var driver = new ElementDriver(column);
        var host = driver.Host;
        var chosen = new List<uint>();
        using var watch = picker.SelectedColorChanged.SubscribeSafe(chosen.Add);
        var first = SwatchPainter.Bounds(host.Look, picker.Bounds, 0, picker.Columns);

        _ = ElementColors.Key(picker, Key.End);
        var end = picker.SelectedIndex;
        _ = ElementColors.Key(picker, Key.Left);
        _ = ElementColors.Key(picker, Key.Right);
        _ = ElementColors.Key(picker, Key.Up);
        _ = ElementColors.Key(picker, Key.Down);
        _ = ElementColors.Key(picker, Key.Home);
        var home = picker.SelectedIndex;
        var other = ElementColors.Key(picker, Key.A);
        var none = ElementColors.Key(empty, Key.Home);
        var hovered = ElementColors.Hover(host, picker, first.X + 1, first.Y + 1);
        var again = ElementColors.Hover(host, picker, first.X + 1, first.Y + 1);
        host.Focus(picker);
        picker.SelectedColor = 0;
        driver.Paint();
        picker.Choose(1);
        driver.Paint();
        ElementColors.Click(host, picker, first.X + 1, first.Y + 1);
        picker.IsEnabled = false;
        picker.Choose(1);

        await Assert.That(end).IsEqualTo(ColorPicker.CalmColors.Count - 1);
        await Assert.That(home).IsEqualTo(0);
        await Assert.That(other).IsFalse();
        await Assert.That(none).IsFalse();
        await Assert.That(hovered).IsTrue();
        await Assert.That(again).IsFalse();
        await Assert.That(chosen.Count).IsGreaterThan(0);
        await Assert.That(ElementColors.NameOf(picker)).IsEqualTo(ColorPicker.CalmColorNames[0]);
        await Assert.That(ElementColors.NameOf(empty)).IsEqualTo("#000000");
        await Assert.That(ElementColors.Hex(0xFF3D6FB6)).IsEqualTo("#3D6FB6");
    }

    /// <summary>Verifies a calendar's keys, page-turn buttons, day clicks, hover and drawing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CalendarView_KeysClicksAndHover()
    {
        var calendar = new CalendarView(CultureInfo.InvariantCulture);
        calendar.MoveTo(Start);
        var column = new Column();
        column.Add(calendar);
        using var driver = new ElementDriver(column);
        var host = driver.Host;
        host.Time = Clock;
        var look = host.Look;
        var bounds = calendar.Bounds;
        var previous = CalendarPainter.PreviousBounds(look, bounds);
        var next = CalendarPainter.NextBounds(look, bounds);
        var cell = CalendarPainter.CellBounds(look, bounds, DayCell);

        host.Focus(calendar);
        driver.Paint();
        var keys = new[] { Key.Left, Key.Right, Key.Up, Key.Down, Key.PageUp, Key.PageDown, Key.Home, Key.End };
        var used = keys.Select(key => ElementDates.Key(host, calendar, key)).All(static used => used);
        var other = ElementDates.Key(host, calendar, Key.A);
        var enter = ElementDates.Key(host, calendar, Key.Enter);
        ElementDates.Click(host, calendar, next.X + 1, next.Y + 1);
        var forward = calendar.Current;
        ElementDates.Click(host, calendar, previous.X + 1, previous.Y + 1);
        ElementDates.Click(host, calendar, cell.X + 1, cell.Y + 1);
        ElementDates.Click(host, calendar, bounds.X - 1, bounds.Y - 1);
        var hovered = ElementDates.Hover(host, calendar, cell.X + 1, cell.Y + 1);
        var again = ElementDates.Hover(host, calendar, cell.X + 1, cell.Y + 1);
        driver.Paint();

        await Assert.That(used).IsTrue();
        await Assert.That(other).IsFalse();
        await Assert.That(enter).IsTrue();
        await Assert.That(forward).IsNotEqualTo(Start);
        await Assert.That(calendar.SelectedDate).IsNotNull();
        await Assert.That(hovered).IsTrue();
        await Assert.That(again).IsFalse();
    }

    /// <summary>Verifies a date picker opens its calendar by key, takes a chosen day and refuses when disabled.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DatePicker_OpensAndChooses()
    {
        var picker = new DatePicker(CultureInfo.InvariantCulture);
        var column = new Column();
        column.Add(picker);
        using var driver = new ElementDriver(column);
        var host = driver.Host;
        host.Time = Clock;
        var dates = new List<DateOnly>();
        using var watch = picker.DateChanged.SubscribeSafe(dates.Add);

        var empty = ElementDates.Measure(host.Look, picker);
        driver.Paint();
        var space = ElementDates.Key(host, picker, Key.Space, KeyModifiers.None);
        var popup = host.Popup;
        driver.Paint();
        var inside = ElementDates.Key(host, picker.Picker, Key.Enter);
        picker.Choose(Start);
        driver.Paint();
        host.ClosePopup();
        var altDown = ElementDates.Key(host, picker, Key.Down, KeyModifiers.Alt);
        host.ClosePopup();
        var plainDown = ElementDates.Key(host, picker, Key.Down, KeyModifiers.None);
        picker.IsEnabled = false;
        ElementDates.Open(host, picker);

        await Assert.That(empty.Width).IsGreaterThan(0);
        await Assert.That(space).IsTrue();
        await Assert.That(popup).IsSameReferenceAs(picker.Picker);
        await Assert.That(inside).IsTrue();
        await Assert.That(altDown).IsTrue();
        await Assert.That(plainDown).IsFalse();
        await Assert.That(dates.Count).IsGreaterThan(0);
        await Assert.That(picker.Shown).IsNotEmpty();
    }

    /// <summary>Verifies a time picker's stepper, clicks on its parts, keys and typed digits.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TimePicker_StepsAndTypes()
    {
        var picker = new TimePicker(CultureInfo.InvariantCulture);
        var column = new Column();
        column.Add(picker);
        using var driver = new ElementDriver(column);
        var host = driver.Host;
        host.Time = Clock;
        var look = host.Look;
        var stepper = StepperPainter.Bounds(look, picker.Bounds);

        host.Focus(picker);
        driver.Paint();
        _ = ElementTimes.Key(host, picker, Key.Up);
        _ = ElementTimes.Key(host, picker, Key.Down);
        _ = ElementTimes.Key(host, picker, Key.Right);
        driver.Paint();
        _ = ElementTimes.Key(host, picker, Key.Left);
        driver.Paint();
        var other = ElementTimes.Key(host, picker, Key.A);
        ElementTimes.Click(host, picker, stepper.X + 1, stepper.Y + 1);
        ElementTimes.Click(host, picker, stepper.X + 1, stepper.Bottom - 1);
        ElementTimes.Click(host, picker, picker.Bounds.X + look.Metrics.Spacing, picker.Bounds.Y + 1);
        ElementTimes.Click(host, picker, stepper.X - 1, picker.Bounds.Y + 1);
        var digit = ElementTimes.Type(picker, new('1'));
        var more = ElementTimes.Type(picker, new('2'));
        var letter = ElementTimes.Type(picker, new('x'));
        var arabic = ElementTimes.Type(picker, new(0x0663));

        await Assert.That(other).IsFalse();
        await Assert.That(digit).IsTrue();
        await Assert.That(more).IsTrue();
        await Assert.That(letter).IsFalse();
        await Assert.That(arabic).IsFalse();
        await Assert.That(picker.Time).IsNotNull();
        await Assert.That(ElementTimes.Measure(look).Width).IsGreaterThan(0);
    }
}
