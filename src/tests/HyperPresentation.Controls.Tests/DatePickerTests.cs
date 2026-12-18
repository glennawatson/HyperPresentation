// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks a date picker's date, text and signals.</summary>
public sealed partial class DatePickerTests
{
    /// <summary>The date the tests choose.</summary>
    private static readonly DateOnly Chosen = new(2026, 3, 15);

    /// <summary>Verifies that choosing signals once, the same date and a disabled picker do not, and the shown text and calendar follow the date.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Choose_SignalsChangesOnly()
    {
        var picker = new DatePicker(CultureInfo.InvariantCulture) { Placeholder = null! };
        var dates = new List<DateOnly>();
        using var watch = picker.DateChanged.SubscribeSafe(dates.Add);

        picker.Choose(Chosen);
        picker.Choose(Chosen);
        var shown = picker.Shown;
        var inCalendar = picker.Picker.SelectedDate;
        picker.Date = null;
        var cleared = picker.Shown;
        picker.Date = null;
        picker.IsEnabled = false;
        picker.Choose(Chosen);

        await Assert.That(dates.Count).IsEqualTo(1);
        await Assert.That(shown).IsNotEmpty();
        await Assert.That(inCalendar).IsEqualTo(Chosen);
        await Assert.That(cleared).IsEmpty();
        await Assert.That(picker.Placeholder).IsEmpty();
    }
}
