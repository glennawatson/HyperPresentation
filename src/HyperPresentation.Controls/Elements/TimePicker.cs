// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using HyperPresentation.Shared;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// A time of day as hours and minutes, in the culture's 12 or 24 hour form, with a stepper. Up and Down change the part the keyboard
/// is on, minutes by <see cref="MinuteStep"/>; Left and Right move between the parts; digits type into the part.
/// </summary>
[DebuggerDisplay("TimePicker {Name}: {Time}")]
public sealed partial class TimePicker : IKeyboardElement, IGenerated
{
    /// <summary>The minutes the arrows move when none are asked for.</summary>
    private const int DefaultStep = 5;

    /// <summary>The hours in a day.</summary>
    private const int HoursInDay = 24;

    /// <summary>The minutes in an hour.</summary>
    private const int MinutesInHour = 60;

    /// <summary>The hours on a 12 hour clock.</summary>
    private const int HalfDay = 12;

    /// <summary>The largest first digit of the hours on a 24 hour clock that a second digit can follow.</summary>
    private const int PartDigits = 2;

    /// <summary>The base the digits are typed in.</summary>
    private const int Decimal = 10;

    /// <summary>Signals each time the user sets.</summary>
    private readonly Signal<TimeOnly> _timeChanged = new();

    /// <summary>Initializes a new instance of the <see cref="TimePicker"/> class in the current culture.</summary>
    public TimePicker()
        : this(CultureInfo.CurrentCulture)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="TimePicker"/> class.</summary>
    /// <param name="culture">The culture whose clock, 12 or 24 hours, and morning and afternoon marks are shown.</param>
    public TimePicker(CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(culture);
        var format = culture.DateTimeFormat;
        TwelveHours = format.ShortTimePattern.Contains('h', StringComparison.Ordinal);
        Morning = format.AMDesignator;
        Afternoon = format.PMDesignator;
    }

    /// <summary>Gets or sets the time, or <see langword="null"/> for none. Setting it from code signals nothing.</summary>
    public TimeOnly? Time
    {
        get;
        set
        {
            if (SetPaint(ref field, value))
            {
                Shown = Format(value);
            }
        }
    }

    /// <summary>Gets or sets the minutes Up and Down move.</summary>
    [Range(1, MinutesInHour / 2)]
    public int MinuteStep
    {
        get;
        set => SetPaint(ref field, Math.Clamp(value, 1, MinutesInHour / Divisors.Half));
    } = DefaultStep;

    /// <summary>Gets the times the user sets.</summary>
    public IObservable<TimeOnly> TimeChanged => _timeChanged;

    /// <summary>Gets the time as shown, such as "14:30" or "2:30 PM", or "--:--" for none.</summary>
    public string Shown { get; private set; } = "--:--";

    /// <summary>Gets a value indicating whether the clock shows 12 hours with morning and afternoon marks.</summary>
    public bool TwelveHours { get; }

    /// <summary>Gets the morning mark.</summary>
    public string Morning { get; }

    /// <summary>Gets the afternoon mark.</summary>
    public string Afternoon { get; }

    /// <summary>Gets the length of the hours as shown, which the minutes follow after the colon.</summary>
    public int HourLength => Shown.IndexOf(':', StringComparison.Ordinal);

    /// <summary>Gets or sets the part the keyboard is on: 0 for the hours, 1 for the minutes.</summary>
    [System.ComponentModel.Browsable(false)]
    public int Part { get; set; }

    /// <summary>Gets or sets the digits typed into the part so far.</summary>
    [System.ComponentModel.Browsable(false)]
    public int Typed { get; set; }

    /// <summary>Sets the time as the user would, and signals.</summary>
    /// <param name="time">The time.</param>
    public void Choose(TimeOnly time)
    {
        if (!IsEnabled || time == Time)
        {
            return;
        }

        Time = time;
        _timeChanged.OnNext(time);
    }

    /// <summary>Moves the part the keyboard is on by a number of steps: an hour or <see cref="MinuteStep"/> minutes each, wrapping round the clock.</summary>
    /// <param name="from">The time to step from when there is none yet.</param>
    /// <param name="steps">The steps; negative steps back.</param>
    public void Step(TimeOnly from, int steps)
    {
        var time = Time ?? from;
        Typed = 0;
        Choose(Part == 0 ? time.AddHours(steps) : time.AddMinutes(steps * MinuteStep));
    }

    /// <summary>
    /// Types a digit into the part the keyboard is on. A part is finished by its second digit, or by a first digit no second could
    /// follow, such as 7 for the hours; finishing the hours moves to the minutes.
    /// </summary>
    /// <param name="from">The time to type into when there is none yet.</param>
    /// <param name="digit">The digit, from 0 to 9.</param>
    public void TypeDigit(TimeOnly from, int digit)
    {
        var time = Time ?? from;
        var value = (Typed * Decimal) + digit;
        var firsts = MinutesInHour / Decimal;
        if (Part == 0)
        {
            firsts = TwelveHours ? 1 : PartDigits;
        }

        var done = Typed > 0 || digit > firsts;
        Typed = done ? 0 : digit;
        Choose(Part == 0 ? new(HourOf(time, value), time.Minute) : new(time.Hour, Math.Min(value, MinutesInHour - 1)));
        Part = done ? 1 : Part;
    }

    /// <summary>Completes the element's change signals once it is disposed.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void Release() => _timeChanged.CompleteAndDispose();

    /// <summary>Gets the hour a typed number means: as it is on a 24 hour clock, or in the same half of the day on a 12 hour one.</summary>
    /// <param name="time">The time typed into.</param>
    /// <param name="typed">The number typed.</param>
    /// <returns>The hour, from 0 to 23.</returns>
    private int HourOf(TimeOnly time, int typed)
    {
        if (!TwelveHours)
        {
            return Math.Min(typed, HoursInDay - 1);
        }

        var afternoon = time.Hour >= HalfDay ? HalfDay : 0;
        return (Math.Clamp(typed, 1, HalfDay) % HalfDay) + afternoon;
    }

    /// <summary>Writes a time the way the clock shows it.</summary>
    /// <param name="time">The time, or <see langword="null"/>.</param>
    /// <returns>The text.</returns>
    private string Format(TimeOnly? time)
    {
        if (time is not { } shown)
        {
            return "--:--";
        }

        if (!TwelveHours)
        {
            return string.Create(CultureInfo.InvariantCulture, $"{shown.Hour:00}:{shown.Minute:00}");
        }

        var hour = shown.Hour % HalfDay;
        return string.Create(CultureInfo.InvariantCulture, $"{(hour == 0 ? HalfDay : hour)}:{shown.Minute:00} {(shown.Hour < HalfDay ? Morning : Afternoon)}");
    }
}
