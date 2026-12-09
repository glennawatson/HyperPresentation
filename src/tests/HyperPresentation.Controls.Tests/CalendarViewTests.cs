// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks choosing on a calendar.</summary>
public sealed class CalendarViewTests
{
    /// <summary>Verifies that a disabled calendar ignores a choice and signals nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Choose_WhenDisabled_DoesNothing()
    {
        using var calendar = new CalendarView(CultureInfo.InvariantCulture) { IsEnabled = false };
        var chosen = new List<DateOnly>();
        using var watch = calendar.DateChanged.SubscribeSafe(chosen.Add);

        calendar.Choose(DateOnly.MinValue);

        await Assert.That(chosen).IsEmpty();
        await Assert.That(calendar.SelectedDate).IsNull();
    }
}
