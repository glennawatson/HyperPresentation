// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks an expander opens and closes as the user asks, and signals only the changes the user makes.</summary>
public sealed class ExpanderMemberTests
{
    /// <summary>Verifies that a new expander is closed with no heading.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_IsClosedWithNoHeader()
    {
        using var expander = new Expander();

        using (Assert.Multiple())
        {
            await Assert.That(expander.IsExpanded).IsFalse();
            await Assert.That(expander.Header).IsEmpty();
        }
    }

    /// <summary>Verifies that a missing header becomes empty and a header reads back.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Header_ReadsBackAndNullBecomesEmpty()
    {
        using var expander = new Expander { Header = "Details" };
        var set = expander.Header;

        expander.Header = null!;

        using (Assert.Multiple())
        {
            await Assert.That(set).IsEqualTo("Details");
            await Assert.That(expander.Header).IsEmpty();
        }
    }

    /// <summary>Verifies that toggling twice signals open then closed, and setting the state from code signals nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Toggle_SignalsEachChangeButSettingFromCodeDoesNot()
    {
        using var expander = new Expander();
        var seen = new List<bool>();
        using var watch = expander.IsExpandedChanged.SubscribeSafe(seen.Add);

        expander.Toggle();
        expander.Toggle();
        expander.IsExpanded = true;

        using (Assert.Multiple())
        {
            await Assert.That(seen).IsEquivalentTo([true, false]);
            await Assert.That(expander.IsExpanded).IsTrue();
        }
    }

    /// <summary>Verifies that asking for the state it already has signals nothing, and a disabled expander does not change.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Expand_ToTheSameStateOrWhenDisabled_ChangesNothing()
    {
        using var expander = new Expander();
        var signals = 0;
        using var watch = expander.IsExpandedChanged.SubscribeSafe(_ => signals += 1);

        expander.Expand(false);
        expander.IsEnabled = false;
        expander.Expand(true);

        using (Assert.Multiple())
        {
            await Assert.That(signals).IsEqualTo(0);
            await Assert.That(expander.IsExpanded).IsFalse();
        }
    }

    /// <summary>Verifies that after any run of opening and closing, the signals tell exactly the changes, ending on the state it holds.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyOpeningAndClosing_SignalsExactlyTheChanges()
    {
        var cases = 0;
        Gen.Bool.Array[0, FuzzValues.ListLength * FuzzValues.ListLength].Sample(
            requests =>
            {
                _ = Interlocked.Increment(ref cases);
                using var expander = new Expander();
                var seen = new List<bool>();
                using var watch = expander.IsExpandedChanged.SubscribeSafe(seen.Add);
                var model = false;
                var expected = new List<bool>();
                foreach (var request in requests)
                {
                    expander.Expand(request);
                    if (request == model)
                    {
                        continue;
                    }

                    expected.Add(request);
                    model = request;
                }

                return expander.IsExpanded == model && seen.SequenceEqual(expected);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that after any keys and clicks, the expander is open exactly when the last change it signalled said so.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_LeavesTheStateTheLastSignalSaid()
    {
        var lastSignalled = false;
        var kept = ElementInWindow.KeepsRule(
            () =>
            {
                lastSignalled = false;
                var expander = new Expander { Header = "More" };
                _ = expander.IsExpandedChanged.SubscribeSafe(open => lastSignalled = open);
                return expander;
            },
            expander => expander.IsExpanded == lastSignalled);

        await Assert.That(kept).IsTrue();
    }
}
