// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Layout;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a popover keeps its anchor settings, signals when it closes, and holds its content in order.</summary>
public sealed class PopoverMemberTests
{
    /// <summary>The width of the anchor in the example tests.</summary>
    private const double AnchorSide = 40;

    /// <summary>The number of closes signalled in the close example.</summary>
    private const int Twice = 2;

    /// <summary>Verifies that a new popover has no anchor box and does not cover its anchor.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_HasNoAnchorBoxAndSitsBesideItsAnchor()
    {
        using var popover = new Popover();

        using (Assert.Multiple())
        {
            await Assert.That(popover.AnchorRect).IsNull();
            await Assert.That(popover.OverAnchor).IsFalse();
        }
    }

    /// <summary>Verifies that the anchor box and the cover setting read back.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AnchorRectAndOverAnchor_ReadBack()
    {
        var anchor = new LayoutRect(0, 0, AnchorSide, AnchorSide);
        using var popover = new Popover { AnchorRect = anchor, OverAnchor = true };

        using (Assert.Multiple())
        {
            await Assert.That(popover.AnchorRect).IsEqualTo(anchor);
            await Assert.That(popover.OverAnchor).IsTrue();
        }
    }

    /// <summary>Verifies that every signal of closing reaches a watcher, and disposing completes the signal.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SignalClosed_ReachesWatchers_AndDisposeCompletesTheSignal()
    {
        var popover = new Popover();
        var closes = 0;
        var completions = 0;
        using var watch = popover.Closed.SubscribeSafe(_ => closes++, static _ => { }, () => completions++);

        popover.SignalClosed();
        popover.SignalClosed();
        popover.Dispose();

        using (Assert.Multiple())
        {
            await Assert.That(closes).IsEqualTo(Twice);
            await Assert.That(completions).IsEqualTo(1);
        }
    }

    /// <summary>Verifies that whatever is added and removed, the popover's children are the ones added and not yet removed, in order.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyAddsAndRemoves_KeepTheChildrenInOrder() =>
        await Assert.That(PanelChildrenChecks.FollowAList(static () => new Popover())).IsTrue();
}
