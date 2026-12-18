// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Accessibility;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// A month of days to choose a date from, its weeks starting on the culture's first day. The arrows move a day or a week,
/// Page Up and Page Down a month, and Enter or Space chooses; the buttons either side of the month's name turn the page.
/// With <see cref="IsRange"/> on, a choice starts a run and the next ends it, and Shift with a movement key previews the run.
/// </summary>
[DebuggerDisplay("CalendarView {Name}: {SelectedDate}")]
public sealed partial class CalendarView : IKeyboardElement, IAccessibleParts, IGenerated
{
    /// <summary>The days in a week.</summary>
    /// <remarks>Internal: other elements use it in constant expressions, and a public constant is copied into callers.</remarks>
    internal const int DaysInWeek = 7;

    /// <summary>What a reader is told about a marked day.</summary>
    /// <remarks>Internal: a public constant is copied into callers, so the wording could never change.</remarks>
    internal const string MarkedDescription = "marked";

    /// <summary>Signals each date the user chooses.</summary>
    private readonly Signal<DateOnly> _dateChanged = new();

    /// <summary>Signals each run of days the user finishes choosing.</summary>
    private readonly Signal<DateSpan> _rangeChanged = new();

    /// <summary>The marked days, for a lookup that does not allocate.</summary>
    private readonly HashSet<DateOnly> _marked = [];

    /// <summary>The blocked days, for a lookup that does not allocate.</summary>
    private readonly HashSet<DateOnly> _blocked = [];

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

    /// <summary>
    /// Gets or sets whether the user chooses a run of days: the first choice is its start and the next its end, earlier or later.
    /// <see cref="SelectedDate"/> is the start and <see cref="RangeEnd"/> the end. Turning it off clears the end.
    /// </summary>
    public bool IsRange
    {
        get;
        set
        {
            if (!SetPaint(ref field, value) || value)
            {
                return;
            }

            RangeEnd = null;
            IsPending = false;
        }
    }

    /// <summary>Gets or sets the last day of the chosen run, or <see langword="null"/> while the run has no end. Used only when <see cref="IsRange"/> is on.</summary>
    public DateOnly? RangeEnd
    {
        get;
        set => SetPaint(ref field, value);
    }

    /// <summary>Gets or sets the days drawn bold with a dot under them.</summary>
    public IReadOnlyList<DateOnly> MarkedDates
    {
        get;
        set
        {
            if (SetPaint(ref field, value ?? []))
            {
                Fill(_marked, field);
            }
        }
    } = [];

    /// <summary>Gets or sets the days the user cannot choose; they are drawn faint.</summary>
    public IReadOnlyList<DateOnly> BlockedDates
    {
        get;
        set
        {
            if (SetPaint(ref field, value ?? []))
            {
                Fill(_blocked, field);
            }
        }
    } = [];

    /// <summary>Gets the dates the user chooses.</summary>
    public IObservable<DateOnly> SelectedDateChanged => _dateChanged;

    /// <summary>Gets each run of days the user finishes choosing, earlier day first.</summary>
    public IObservable<DateSpan> RangeChanged => _rangeChanged;

    /// <summary>Gets whether a run has its start and waits for its end.</summary>
    public bool IsPending { get; internal set; }

    /// <summary>Gets the run of days chosen, or <see langword="null"/> until <see cref="IsRange"/> is on and both ends are set.</summary>
    public DateSpan? Range => IsRange && SelectedDate is { } start && RangeEnd is { } end ? DateSpan.Between(start, end) : null;

    /// <summary>Gets the culture that names the months and days.</summary>
    public CultureInfo Culture { get; }

    /// <summary>Gets the day a week starts on.</summary>
    public DayOfWeek FirstDay { get; }

    /// <summary>Gets the shortest day names in the order the week is shown.</summary>
    public string[] Initials { get; }

    /// <summary>Gets the month's name and year, made once per month.</summary>
    [System.ComponentModel.Localizable(true)]
    public string Title { get; private set; } = string.Empty;

    /// <summary>Gets the day the keyboard is on.</summary>
    public DateOnly Current { get; internal set; }

    /// <summary>Gets the day cell under the pointer, from 0 to 41, or -1.</summary>
    public int HoverCell { get; internal set; } = -1;

    /// <summary>Gets the first day shown: the start of the week the month starts in.</summary>
    public DateOnly GridStart
    {
        get
        {
            var offset = ((int)Month.DayOfWeek - (int)FirstDay + DaysInWeek) % DaysInWeek;
            return Month.AddDays(-offset);
        }
    }

    /// <inheritdoc/>
    int IAccessibleParts.PartCount => CalendarPainter.Weeks * DaysInWeek;

    /// <inheritdoc/>
    AccessibleRole IAccessibleParts.PartRole => AccessibleRole.TableCell;

    /// <inheritdoc/>
    int IAccessibleParts.FocusedPart
    {
        get
        {
            var cell = Current.DayNumber - GridStart.DayNumber;
            return cell is >= 0 and < CalendarPainter.Weeks * DaysInWeek ? cell : -1;
        }
    }

    /// <inheritdoc/>
    AccessiblePart IAccessibleParts.DescribePart(ControlLook look, int index)
    {
        var day = GridStart.AddDays(index);
        return new(
            day.ToString("D", Culture),
            IsMarked(day) ? MarkedDescription : string.Empty,
            day == SelectedDate || (Range is { } span && span.Contains(day)),
            IsBlocked(day),
            CalendarPainter.CellBounds(look, Bounds, index));
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    int IAccessibleParts.PartAt(ControlLook look, double x, double y) => CalendarPainter.CellAt(look, Bounds, x, y);

    /// <inheritdoc/>
    bool IAccessibleParts.ChoosePart(ElementHost host, int index)
    {
        if (index is < 0 or >= CalendarPainter.Weeks * DaysInWeek)
        {
            return false;
        }

        var day = GridStart.AddDays(index);
        if (IsBlocked(day))
        {
            return false;
        }

        ElementDates.Choose(host, this, day);
        return true;
    }

    /// <inheritdoc/>
    bool IAccessibleParts.FocusPart(int index)
    {
        if (index is < 0 or >= CalendarPainter.Weeks * DaysInWeek)
        {
            return false;
        }

        MoveTo(GridStart.AddDays(index));
        return true;
    }

    /// <summary>Gets whether a day is marked.</summary>
    /// <param name="date">The day.</param>
    /// <returns><see langword="true"/> when the day is in <see cref="MarkedDates"/>.</returns>
    public bool IsMarked(DateOnly date) => _marked.Count != 0 && _marked.Contains(date);

    /// <summary>Gets whether the user cannot choose a day.</summary>
    /// <param name="date">The day.</param>
    /// <returns><see langword="true"/> when the day is in <see cref="BlockedDates"/>.</returns>
    public bool IsBlocked(DateOnly date) => _blocked.Count != 0 && _blocked.Contains(date);

    /// <summary>
    /// Chooses a date as the user would, showing its month, and signals. A blocked day is ignored. In a range the first choice
    /// starts the run and the next ends it.
    /// </summary>
    /// <param name="date">The date.</param>
    public void Choose(DateOnly date)
    {
        if (!IsEnabled || IsBlocked(date))
        {
            return;
        }

        Current = date;
        Month = date;
        if (IsRange && IsPending && SelectedDate is { } start)
        {
            var span = DateSpan.Between(start, date);
            SelectedDate = span.Start;
            RangeEnd = span.End;
            IsPending = false;
            _dateChanged.OnNext(date);
            _rangeChanged.OnNext(span);
            return;
        }

        SelectedDate = date;
        if (IsRange)
        {
            RangeEnd = null;
            IsPending = true;
        }

        _dateChanged.OnNext(date);
    }

    /// <summary>Moves the keyboard's day, turning the page when it leaves the month shown. A run being chosen loses its previewed end.</summary>
    /// <param name="date">The day.</param>
    public void MoveTo(DateOnly date)
    {
        Current = date;
        Month = date;
        if (IsPending)
        {
            RangeEnd = null;
        }

        Invalidate(false);
    }

    /// <summary>
    /// Moves the keyboard's day and previews the run from its start to there, which Enter or a click then ends. The start is the chosen
    /// day, or the day the keyboard was on. A calendar that is not a range, or a run that would start on a blocked day, only moves.
    /// </summary>
    /// <param name="date">The day.</param>
    public void Extend(DateOnly date)
    {
        var anchor = SelectedDate ?? Current;
        MoveTo(date);
        if (!IsRange || IsBlocked(anchor))
        {
            return;
        }

        SelectedDate = anchor;
        RangeEnd = date;
        IsPending = true;
    }

    /// <summary>Shows a run as chosen, with nothing waiting for an end.</summary>
    /// <param name="start">The first day, or <see langword="null"/>.</param>
    /// <param name="end">The last day, or <see langword="null"/>.</param>
    public void Restore(DateOnly? start, DateOnly? end)
    {
        SelectedDate = start;
        RangeEnd = end;
        IsPending = false;
    }

    /// <summary>Fills a set with the days of a list.</summary>
    /// <param name="set">The set, emptied first.</param>
    /// <param name="dates">The days.</param>
    private static void Fill(HashSet<DateOnly> set, IReadOnlyList<DateOnly> dates)
    {
        set.Clear();
        for (var i = 0; i < dates.Count; i++)
        {
            _ = set.Add(dates[i]);
        }
    }

    /// <summary>Completes the element's change signals once it is disposed.</summary>
    private void Release()
    {
        _dateChanged.OnCompleted();
        _dateChanged.Dispose();
        _rangeChanged.OnCompleted();
        _rangeChanged.Dispose();
    }
}
