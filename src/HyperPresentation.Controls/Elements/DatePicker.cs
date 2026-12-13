// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Globalization;
using HyperPresentation.Controls.Declarative;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// A date shown in the culture's short form, which opens a calendar under itself on a click, Space, Enter or Alt+Down.
/// Choosing a day closes the calendar; Escape or a click elsewhere closes it unchanged.
/// </summary>
[GeneratedElement(ElementShape.Plain)]
[DebuggerDisplay("DatePicker {Name}: {Date}")]
public sealed partial class DatePicker
{
    /// <summary>Signals each date the user chooses.</summary>
    private readonly Signal<DateOnly> _dateChanged = new();

    /// <summary>Initializes a new instance of the <see cref="DatePicker"/> class in the current culture.</summary>
    public DatePicker()
        : this(CultureInfo.CurrentCulture)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DatePicker"/> class.</summary>
    /// <param name="culture">The culture that writes the date and names the calendar's months and days.</param>
    public DatePicker(CultureInfo culture) => Picker = ElementChanges.Adopt(new CalendarView(culture), this);

    /// <summary>Gets or sets the date, or <see langword="null"/> for none. Setting it from code signals nothing.</summary>
    [UserChanges(nameof(DateChanged))]
    public DateOnly? Date
    {
        get;
        set
        {
            if (!SetLayout(ref field, value))
            {
                return;
            }

            Shown = value is { } date ? date.ToString("d", Picker.Culture) : string.Empty;
            Picker.SelectedDate = value;
        }
    }

    /// <summary>Gets or sets the text shown when there is no date.</summary>
    [DisplayText]
    public string Placeholder
    {
        get;
        set => SetPaint(ref field, value ?? string.Empty);
    } = string.Empty;

    /// <summary>Gets the dates the user chooses.</summary>
    public IObservable<DateOnly> DateChanged => _dateChanged;

    /// <summary>Gets the calendar that opens under the picker.</summary>
    internal CalendarView Picker { get; }

    /// <summary>Gets the date as shown, made once per date.</summary>
    internal string Shown { get; private set; } = string.Empty;

    /// <summary>Chooses a date as the user would, and signals.</summary>
    /// <param name="date">The date.</param>
    public void Choose(DateOnly date)
    {
        if (!IsEnabled || date == Date)
        {
            return;
        }

        Date = date;
        _dateChanged.OnNext(date);
    }

    /// <summary>Completes the element's change signals once it is disposed.</summary>
    private void Release()
    {
        Picker.Dispose();
        _dateChanged.OnCompleted();
        _dateChanged.Dispose();
    }
}
