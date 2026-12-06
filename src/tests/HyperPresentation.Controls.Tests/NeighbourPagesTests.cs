// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Sheets;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks which sheets around the current one are prepared, and in what order.</summary>
public sealed class NeighbourPagesTests
{
    /// <summary>The current sheet of most tests.</summary>
    private const int Current = 5;

    /// <summary>A document's sheets.</summary>
    private const int Pages = 20;

    /// <summary>The sheet after the current one.</summary>
    private const int Next = Current + 1;

    /// <summary>The sheet two after the current one.</summary>
    private const int SecondNext = Current + 2;

    /// <summary>The sheet before the current one.</summary>
    private const int Previous = Current - 1;

    /// <summary>A sheet two before the current one.</summary>
    private const int TwoBehind = Current - 2;

    /// <summary>A sheet three ahead of the current one.</summary>
    private const int ThreeAhead = Current + 3;

    /// <summary>The second sheet of a document.</summary>
    private const int Second = 1;

    /// <summary>The third sheet of a document.</summary>
    private const int Third = 2;

    /// <summary>The last sheet of the document.</summary>
    private const int Last = Pages - 1;

    /// <summary>Verifies the order reading forward: the next sheets first, the one behind last.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Order_ReadingForwardPrepares_NextTwoThenBehind() =>
        await Assert.That(NeighbourPages.Order(Current, Pages, false)).IsEquivalentTo([Next, SecondNext, Previous]);

    /// <summary>Verifies the order reading backward: the sheet behind first.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Order_ReadingBackwardPrepares_BehindFirst() =>
        await Assert.That(NeighbourPages.Order(Current, Pages, true)).IsEquivalentTo([Previous, Next, SecondNext]);

    /// <summary>Verifies that sheets outside the document are left out at both ends.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Order_LeavesOutSheetsBeyondTheEnds()
    {
        await Assert.That(NeighbourPages.Order(0, Pages, false)).IsEquivalentTo([Second, Third]);
        await Assert.That(NeighbourPages.Order(Last, Pages, false)).IsEquivalentTo([Last - 1]);
    }

    /// <summary>Verifies the window: one behind and two ahead, not the current sheet itself.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IsInWindow_CoversOneBehindAndTwoAhead()
    {
        await Assert.That(NeighbourPages.IsInWindow(Previous, Current)).IsTrue();
        await Assert.That(NeighbourPages.IsInWindow(SecondNext, Current)).IsTrue();
        await Assert.That(NeighbourPages.IsInWindow(Current, Current)).IsFalse();
        await Assert.That(NeighbourPages.IsInWindow(TwoBehind, Current)).IsFalse();
        await Assert.That(NeighbourPages.IsInWindow(ThreeAhead, Current)).IsFalse();
    }
}
