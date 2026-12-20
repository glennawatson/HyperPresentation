// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Globalization;
using HyperPresentation.Shared;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// A date shown in the culture's short form, which opens a calendar under itself on a click, Space, Enter or Alt+Down.
/// Choosing a day closes the calendar; Escape or a click elsewhere closes it unchanged.
/// </summary>
[DebuggerDisplay("DatePicker {Name}: {Date}")]
public sealed partial class DatePicker : IKeyboardElement, IGenerated
{
    /// <summary>The text between the two ends of a run in <see cref="Shown"/>.</summary>
    /// <remarks>Internal: a public constant is copied into callers, so the wording could never change.</remarks>
    internal const string RangeSeparator = " to ";

    /// <summary>Signals each date the user chooses.</summary>
    private readonly Signal<DateOnly> _dateChanged = new();

    /// <summary>Signals each run of days the user chooses.</summary>
    private readonly Signal<DateSpan> _rangeChanged = new();

    /// <summary>Initializes a new instance of the <see cref="DatePicker"/> class in the current culture.</summary>
    public DatePicker()
        : this(CultureInfo.CurrentCulture)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DatePicker"/> class.</summary>
    /// <param name="culture">The culture that writes the date and names the calendar's months and days.</param>
    public DatePicker(CultureInfo culture) => Picker = ElementChanges.Adopt(new CalendarView(culture), this);

    /// <summary>Gets or sets the date, or <see langword="null"/> for none. Setting it from code signals nothing.</summary>
    public DateOnly? Date
    {
        get;
        set
        {
            if (!SetLayout(ref field, value))
            {
                return;
            }

            Sync();
        }
    }

    /// <summary>Gets or sets whether the picker takes a run of days: <see cref="Date"/> is its start and <see cref="EndDate"/> its end, shown as "start to end".</summary>
    public bool IsRange
    {
        get;
        set
        {
            if (SetLayout(ref field, value))
            {
                Sync();
            }
        }
    }

    /// <summary>Gets or sets the last day of the run, or <see langword="null"/> for none. Used only when <see cref="IsRange"/> is on. Setting it from code signals nothing.</summary>
    public DateOnly? EndDate
    {
        get;
        set
        {
            if (SetLayout(ref field, value))
            {
                Sync();
            }
        }
    }

    /// <summary>Gets or sets the days the calendar draws bold with a dot under them.</summary>
    public IReadOnlyList<DateOnly> MarkedDates
    {
        get => Picker.MarkedDates;
        set => ElementChanges.Value(this, Picker.MarkedDates, value ?? [], static (e, v) => e.Picker.MarkedDates = v);
    }

    /// <summary>Gets or sets the days the user cannot choose.</summary>
    public IReadOnlyList<DateOnly> BlockedDates
    {
        get => Picker.BlockedDates;
        set => ElementChanges.Value(this, Picker.BlockedDates, value ?? [], static (e, v) => e.Picker.BlockedDates = v);
    }

    /// <summary>Gets or sets the text shown when there is no date.</summary>
    [System.ComponentModel.Localizable(true)]
    public string Placeholder
    {
        get;
        set => SetPaint(ref field, value ?? string.Empty);
    } = string.Empty;

    /// <summary>Gets the dates the user chooses.</summary>
    public IObservable<DateOnly> DateChanged => _dateChanged;

    /// <summary>Gets each run of days the user chooses, earlier day first.</summary>
    public IObservable<DateSpan> RangeChanged => _rangeChanged;

    /// <summary>Gets the calendar that opens under the picker.</summary>
    public CalendarView Picker { get; }

    /// <summary>Gets the date as shown, made once per date.</summary>
    public string Shown { get; private set; } = string.Empty;

    /// <summary>Chooses a date as the user would, and signals. A blocked day is ignored; a range picker takes it as a run of one day.</summary>
    /// <param name="date">The date.</param>
    public void Choose(DateOnly date)
    {
        if (IsRange)
        {
            ChooseRange(new(date, date));
            return;
        }

        if (!IsEnabled || date == Date || Picker.IsBlocked(date))
        {
            return;
        }

        Date = date;
        _dateChanged.OnNext(date);
    }

    /// <summary>Chooses a run of days as the user would, and signals. Ignored unless <see cref="IsRange"/> is on, and when an end is blocked.</summary>
    /// <param name="span">The run.</param>
    public void ChooseRange(DateSpan span)
    {
        if (!IsEnabled || !IsRange || Picker.IsBlocked(span.Start) || Picker.IsBlocked(span.End) || (span.Start == Date && span.End == EndDate))
        {
            return;
        }

        var startChanged = span.Start != Date;
        Date = span.Start;
        EndDate = span.End;
        if (startChanged)
        {
            _dateChanged.OnNext(span.Start);
        }

        _rangeChanged.OnNext(span);
    }

    /// <summary>Completes the element's change signals once it is disposed.</summary>
    private void Release()
    {
        Picker.Dispose();
        _dateChanged.CompleteAndDispose();
        _rangeChanged.CompleteAndDispose();
    }

    /// <summary>Makes the shown text and the calendar follow the date, the end and the mode.</summary>
    private void Sync()
    {
        var culture = Picker.Culture;
        var start = Date is { } date ? date.ToString("d", culture) : string.Empty;
        Shown = IsRange && Date is not null && EndDate is { } end ? $"{start}{RangeSeparator}{end.ToString("d", culture)}" : start;
        Picker.IsRange = IsRange;
        Picker.Restore(Date, IsRange ? EndDate : null);
    }
}
