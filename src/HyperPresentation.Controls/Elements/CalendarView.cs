// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Globalization;
using HyperPresentation.Controls.Declarative;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// A month of days to choose a date from, its weeks starting on the culture's first day. The arrows move a day or a week,
/// Page Up and Page Down a month, and Enter or Space chooses; the buttons either side of the month's name turn the page.
/// </summary>
[GeneratedElement(ElementShape.Plain)]
[DebuggerDisplay("CalendarView {Name}: {SelectedDate}")]
public sealed partial class CalendarView
{
    /// <summary>The days in a week.</summary>
    internal const int DaysInWeek = 7;

    /// <summary>Signals each date the user chooses.</summary>
    private readonly Signal<DateOnly> _dateChanged = new();

    /// <summary>Initializes a new instance of the <see cref="CalendarView"/> class on this month, in the current culture.</summary>
    public CalendarView()
        : this(CultureInfo.CurrentCulture)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="CalendarView"/> class on this month.</summary>
    /// <param name="culture">The culture that names the months and days and says which day starts a week.</param>
    public CalendarView(CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(culture);
        Culture = culture;
        var format = culture.DateTimeFormat;
        FirstDay = format.FirstDayOfWeek;
        var names = format.ShortestDayNames;
        Initials = new string[names.Length];
        for (var i = 0; i < names.Length; i++)
        {
            Initials[i] = names[((int)FirstDay + i) % names.Length];
        }

        Current = DateOnly.FromDateTime(TimeProvider.System.GetLocalNow().DateTime);
        Month = Current;
    }

    /// <summary>Gets or sets the chosen date, or <see langword="null"/>. Setting it from code signals nothing.</summary>
    [UserChanges(nameof(DateChanged))]
    public DateOnly? SelectedDate
    {
        get;
        set => SetPaint(ref field, value);
    }

    /// <summary>Gets or sets the month shown; any day in it will do. The first and last months there are show their neighbours, so the six-week grid fits.</summary>
    public DateOnly Month
    {
        get;
        set
        {
            var first = CalendarDates.ShownMonth(value);
            if (SetPaint(ref field, first))
            {
                Title = first.ToString("Y", Culture);
            }
        }
    }

    /// <summary>Gets the dates the user chooses.</summary>
    public IObservable<DateOnly> DateChanged => _dateChanged;

    /// <summary>Gets the culture that names the months and days.</summary>
    internal CultureInfo Culture { get; }

    /// <summary>Gets the day a week starts on.</summary>
    internal DayOfWeek FirstDay { get; }

    /// <summary>Gets the shortest day names in the order the week is shown.</summary>
    internal string[] Initials { get; }

    /// <summary>Gets the month's name and year, made once per month.</summary>
    internal string Title { get; private set; } = string.Empty;

    /// <summary>Gets or sets the day the keyboard is on.</summary>
    internal DateOnly Current { get; set; }

    /// <summary>Gets or sets the day cell under the pointer, from 0 to 41, or -1.</summary>
    internal int HoverCell { get; set; } = -1;

    /// <summary>Gets the first day shown: the start of the week the month starts in.</summary>
    internal DateOnly GridStart
    {
        get
        {
            var offset = ((int)Month.DayOfWeek - (int)FirstDay + DaysInWeek) % DaysInWeek;
            return Month.AddDays(-offset);
        }
    }

    /// <summary>Chooses a date as the user would, showing its month, and signals.</summary>
    /// <param name="date">The date.</param>
    public void Choose(DateOnly date)
    {
        if (!IsEnabled)
        {
            return;
        }

        Current = date;
        Month = date;
        SelectedDate = date;
        _dateChanged.OnNext(date);
    }

    /// <summary>Moves the keyboard's day, turning the page when it leaves the month shown.</summary>
    /// <param name="date">The day.</param>
    internal void MoveTo(DateOnly date)
    {
        Current = date;
        Month = date;
        Invalidate(false);
    }

    /// <summary>Completes the element's change signals once it is disposed.</summary>
    private void Release()
    {
        _dateChanged.OnCompleted();
        _dateChanged.Dispose();
    }
}
