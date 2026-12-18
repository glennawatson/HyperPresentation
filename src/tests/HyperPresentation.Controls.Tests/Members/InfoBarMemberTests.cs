// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks an info bar hides itself and signals once when it is closed, and only if it can be closed.</summary>
public sealed class InfoBarMemberTests
{
    /// <summary>The title in the example tests.</summary>
    private const string Heading = "Update ready";

    /// <summary>The most steps in one fuzz case.</summary>
    private const int MostSteps = 12;

    /// <summary>Verifies that a new info bar can be closed, is visible, and has no title or message.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_IsClosableAndVisibleWithNoText()
    {
        using var bar = new InfoBar();

        using (Assert.Multiple())
        {
            await Assert.That(bar.IsClosable).IsTrue();
            await Assert.That(bar.IsVisible).IsTrue();
            await Assert.That(bar.Title).IsEmpty();
            await Assert.That(bar.Message).IsEmpty();
        }
    }

    /// <summary>Verifies that closing hides the bar and signals once, and closing again signals nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Close_HidesTheBarAndSignalsOnce()
    {
        using var bar = new InfoBar { Title = Heading };
        var closes = 0;
        using var watch = bar.Closed.SubscribeSafe(_ => closes++);

        bar.Close();
        bar.Close();

        using (Assert.Multiple())
        {
            await Assert.That(bar.IsVisible).IsFalse();
            await Assert.That(closes).IsEqualTo(1);
        }
    }

    /// <summary>Verifies that a bar that cannot be closed stays visible and signals nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Close_WhenNotClosable_DoesNothing()
    {
        using var bar = new InfoBar { IsClosable = false };
        var closes = 0;
        using var watch = bar.Closed.SubscribeSafe(_ => closes++);

        bar.Close();

        using (Assert.Multiple())
        {
            await Assert.That(bar.IsVisible).IsTrue();
            await Assert.That(closes).IsEqualTo(0);
        }
    }

    /// <summary>Verifies that for any run of closing, showing and setting closable, the signals match a plain model.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRunOfSteps_SignalOnlyClosesOfAVisibleClosableBar()
    {
        var cases = 0;
        Gen.Select(Gen.Bool, Gen.Bool, static (closable, visible) => new Step(closable, visible)).Array[0, MostSteps].Sample(
            steps =>
            {
                _ = Interlocked.Increment(ref cases);
                using var bar = new InfoBar();
                var closes = 0;
                using var watch = bar.Closed.SubscribeSafe(_ => closes++);
                var expected = 0;
                foreach (var step in steps)
                {
                    bar.IsClosable = step.Closable;
                    bar.IsVisible = step.Visible;
                    bar.Close();
                    expected += step.Closable && step.Visible ? 1 : 0;
                    if (closes != expected)
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that input leaves the title alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_LeavesTheTitleAlone() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new InfoBar { Title = Heading },
            static bar => bar.Title == Heading)).IsTrue();

    /// <summary>One step: whether the bar can be closed, and whether it is shown, when it is closed.</summary>
    /// <param name="Closable">Whether the bar can be closed.</param>
    /// <param name="Visible">Whether the bar is shown.</param>
    private sealed record Step(bool Closable, bool Visible);
}
