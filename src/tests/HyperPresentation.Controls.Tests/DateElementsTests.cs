// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks calendars and date pickers.</summary>
public sealed class DateElementsTests
{
    /// <summary>The viewport's width.</summary>
    private const int Width = 640;

    /// <summary>The viewport's height.</summary>
    private const int Height = 480;

    /// <summary>The year the tests are set in.</summary>
    private const int Year = 2026;

    /// <summary>The month the tests are set in.</summary>
    private const int March = 3;

    /// <summary>The day the keyboard starts on.</summary>
    private const int Ides = 15;

    /// <summary>A day of the month two weeks and more on.</summary>
    private const int Thirtieth = 30;

    /// <summary>Gets a culture whose week starts on Monday.</summary>
    private static CultureInfo British => CultureInfo.GetCultureInfo("en-GB");

    /// <summary>Gets the day the keyboard starts on.</summary>
    private static DateOnly Start => new(Year, March, Ides);

    /// <summary>Verifies that a calendar's keys move by days, weeks and months and choose with Enter.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Calendar_KeysMoveAndChoose()
    {
        using var window = new FakeWindow(Width, Height);
        var calendar = new CalendarView(CultureInfo.InvariantCulture);
        calendar.MoveTo(Start);
        using var ui = Open(window, calendar);
        var chosen = new List<DateOnly>();
        using var watch = calendar.DateChanged.SubscribeSafe(chosen.Add);
        ui.Host.Focus(calendar);

        Press(window, Key.Right, KeyModifiers.None);
        Press(window, Key.Down, KeyModifiers.None);
        Press(window, Key.PageDown, KeyModifiers.None);
        Press(window, Key.Enter, KeyModifiers.None);

        await Assert.That(chosen).IsEquivalentTo([Start.AddDays(1 + CalendarView.DaysInWeek).AddMonths(1)]);
        await Assert.That(calendar.Month).IsEqualTo(new(Year, March + 1, 1));
    }

    /// <summary>Verifies that a calendar's week starts on the culture's first day, and its page-turn button and day cells work by pointer.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Calendar_PointerTurnsAndChooses()
    {
        using var window = new FakeWindow(Width, Height);
        var calendar = new CalendarView(British);
        calendar.MoveTo(Start);
        using var ui = Open(window, calendar);
        var look = ui.Host.Look;

        Click(window, CalendarPainter.NextBounds(look, calendar.Bounds));
        Draw(window);
        var turned = calendar.Month;
        Click(window, CalendarPainter.CellBounds(look, calendar.Bounds, 0));

        await Assert.That(calendar.Initials[0]).IsEqualTo(British.DateTimeFormat.ShortestDayNames[1]);
        await Assert.That(turned).IsEqualTo(new(Year, March + 1, 1));
        await Assert.That(calendar.SelectedDate).IsEqualTo(new DateOnly(Year, March, Thirtieth));
    }

    /// <summary>Verifies that a date picker opens its calendar under itself, takes the chosen day, closes and gives the keyboard back.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Picker_OpensChoosesAndCloses()
    {
        using var window = new FakeWindow(Width, Height);
        var picker = new DatePicker(CultureInfo.InvariantCulture) { Date = Start };
        using var ui = Open(window, picker);
        var chosen = new List<DateOnly>();
        using var watch = picker.DateChanged.SubscribeSafe(chosen.Add);

        Click(window, picker.Bounds);
        Draw(window);
        var opened = ui.Host.Popup;
        var below = picker.Picker.Bounds.Y >= picker.Bounds.Bottom;
        Press(window, Key.Right, KeyModifiers.None);
        Press(window, Key.Enter, KeyModifiers.None);

        await Assert.That(opened).IsEqualTo(picker.Picker);
        await Assert.That(below).IsTrue();
        await Assert.That(ui.Host.Popup).IsNull();
        await Assert.That(ui.Host.Focused).IsEqualTo(picker);
        await Assert.That(chosen).IsEquivalentTo([Start.AddDays(1)]);
        await Assert.That(picker.Date).IsEqualTo(Start.AddDays(1));
    }

    /// <summary>Verifies that Escape and a click outside close a picker's calendar and leave its date alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Picker_EscapeAndOutsideClose()
    {
        using var window = new FakeWindow(Width, Height);
        var picker = new DatePicker(CultureInfo.InvariantCulture) { Date = Start };
        using var ui = Open(window, picker);
        ui.Host.Focus(picker);

        Press(window, Key.Down, KeyModifiers.Alt);
        var openedByKey = ui.Host.Popup is not null;
        Press(window, Key.Escape, KeyModifiers.None);
        var closedByEscape = ui.Host.Popup is null;
        Click(window, picker.Bounds);
        Draw(window);
        Click(window, new(Width - 1 - 1, Height - 1 - 1, 1, 1));

        await Assert.That(openedByKey).IsTrue();
        await Assert.That(closedByEscape).IsTrue();
        await Assert.That(ui.Host.Popup).IsNull();
        await Assert.That(picker.Date).IsEqualTo(Start);
    }

    /// <summary>Draws a calendar beside a date picker with its calendar open, today stopped on a fixed day.</summary>
    /// <param name="cancellationToken">Cancels saving the picture.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Gallery_DrawsDates(CancellationToken cancellationToken)
    {
        using var frame = new CpuFrame(Width + Width, Height + Height);
        var calendar = new CalendarView(British) { SelectedDate = Start.AddDays(1 + 1) };
        calendar.MoveTo(Start);
        var picker = new DatePicker(British) { Date = Start };
        var row = new Row { Padding = Ides + 1, Spacing = Ides + 1 };
        row.Add(calendar);
        row.Add(picker);
        var root = new Column();
        root.Add(row);
        using var host = await ElementsGallery.DrawAsync(
            frame,
            Theming.SoftPalettes.Light,
            "elements-dates.png",
            root,
            static host =>
            {
                host.Time = new FixedTime(new(Year, March, Ides, 0, 0, 0, TimeSpan.Zero));
                var open = (DatePicker)((Row)((Column)host.Content).Children[0]).Children[1];
                ElementDates.Open(host, open);
            },
            cancellationToken);

        await Assert.That(host.Popup).IsEqualTo(picker.Picker);
        await Assert.That(picker.Picker.Bounds.Width).IsGreaterThan(0);
    }

    /// <summary>Opens a window on one element in a column.</summary>
    /// <param name="window">The window.</param>
    /// <param name="element">The element.</param>
    /// <returns>The running window.</returns>
    private static Hosting.UiWindow Open(FakeWindow window, Element element)
    {
        var column = new Column();
        column.Add(element);
        var ui = Hosting.UiWindow.Attach(window, column, new("Dates", 0, 0));
        Draw(window);
        return ui;
    }

    /// <summary>Asks the window to draw.</summary>
    /// <param name="window">The window.</param>
    private static void Draw(FakeWindow window) => window.Raise(new(WindowEventKind.Exposed, 0, 0, 0, 0));

    /// <summary>Clicks the middle of a box.</summary>
    /// <param name="window">The window.</param>
    /// <param name="bounds">The box.</param>
    private static void Click(FakeWindow window, in LayoutRect bounds)
    {
        var x = (int)(bounds.X + (bounds.Width / (1 + 1)));
        var y = (int)(bounds.Y + (bounds.Height / (1 + 1)));
        window.Raise(new(WindowEventKind.PointerDown, x, y, (uint)PointerButtons.Left, 0));
        window.Raise(new(WindowEventKind.PointerUp, x, y, (uint)PointerButtons.Left, 0));
    }

    /// <summary>Presses a key.</summary>
    /// <param name="window">The window.</param>
    /// <param name="key">The key.</param>
    /// <param name="held">The modifiers.</param>
    private static void Press(FakeWindow window, Key key, KeyModifiers held) =>
        window.Raise(new(WindowEventKind.KeyDown, 0, 0, (uint)key, (uint)held));
}
