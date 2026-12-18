// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the run of days a calendar reports.</summary>
public sealed class DateSpanTests
{
    /// <summary>The earlier day.</summary>
    private static readonly DateOnly Early = new(2026, 3, 9);

    /// <summary>The later day.</summary>
    private static readonly DateOnly Late = new(2026, 3, 17);

    /// <summary>The span from the earlier day to the later.</summary>
    private static readonly DateSpan Run = new(Early, Late);

    /// <summary>Verifies that two days given in either order make a span with the earlier day first.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Between_EitherOrder_PutsTheEarlierDayFirst()
    {
        await Assert.That(DateSpan.Between(Early, Late)).IsEqualTo(Run);
        await Assert.That(DateSpan.Between(Late, Early)).IsEqualTo(Run);
        await Assert.That(DateSpan.Between(Early, Early).End).IsEqualTo(Early);
    }

    /// <summary>Verifies that both ends are in the span and the days beside it are not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Contains_IncludesBothEndsOnly()
    {
        await Assert.That(Run.Contains(Early)).IsTrue();
        await Assert.That(Run.Contains(Late)).IsTrue();
        await Assert.That(Run.Contains(Early.AddDays(1))).IsTrue();
        await Assert.That(Run.Contains(Early.AddDays(-1))).IsFalse();
        await Assert.That(Run.Contains(Late.AddDays(1))).IsFalse();
    }
}
