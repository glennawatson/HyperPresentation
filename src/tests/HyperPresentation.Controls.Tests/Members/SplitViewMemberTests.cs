// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a split view keeps its divider between the two ends, and signals only the moves the user makes.</summary>
public sealed class SplitViewMemberTests
{
    /// <summary>The share of the room the first pane takes by default.</summary>
    private const double Halfway = 0.5;

    /// <summary>A position in the example tests.</summary>
    private const double Third = 0.3;

    /// <summary>The most steps in one fuzz case.</summary>
    private const int MostSteps = 16;

    /// <summary>Verifies that a new split view puts the divider halfway and places the panes side by side.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_PutsTheDividerHalfway()
    {
        using var split = new SplitView();

        using (Assert.Multiple())
        {
            await Assert.That(split.Position).IsEqualTo(Halfway);
            await Assert.That(split.IsStacked).IsFalse();
        }
    }

    /// <summary>Verifies that a position past either end is held to that end, and one that is not a number goes halfway.</summary>
    /// <param name="asked">The position asked for.</param>
    /// <param name="expected">The position kept.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(-1.0, 0.0)]
    [Arguments(double.NegativeInfinity, 0.0)]
    [Arguments(Third, Third)]
    [Arguments(double.PositiveInfinity, 1.0)]
    [Arguments(double.MaxValue, 1.0)]
    [Arguments(double.NaN, Halfway)]
    public async Task Position_IsHeldBetweenTheEnds(double asked, double expected)
    {
        using var split = new SplitView { Position = asked };

        await Assert.That(split.Position).IsEqualTo(expected);
    }

    /// <summary>Verifies that moving the divider signals the new position, and moving to where it is, or to NaN, signals nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Move_SignalsTheNewPosition_ButNotNoMovement()
    {
        using var split = new SplitView();
        var seen = new List<double>();
        using var watch = split.PositionChanged.SubscribeSafe(seen.Add);

        split.Move(Third);
        split.Move(Third);
        split.Move(double.NaN);

        await Assert.That(seen).IsEquivalentTo([Third]);
    }

    /// <summary>Verifies that a disabled split view does not move.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Move_WhenDisabled_DoesNothing()
    {
        using var split = new SplitView { IsEnabled = false };

        split.Move(Third);

        await Assert.That(split.Position).IsEqualTo(Halfway);
    }

    /// <summary>Verifies that after any run of positions and moves, even NaN and infinity, the position is from 0 to 1.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyPositionsAndMoves_KeepThePositionFromZeroToOne()
    {
        var cases = 0;
        Gen.Select(Gen.Bool, PropertyValues.Double, static (isMove, number) => new Step(isMove, number)).Array[0, MostSteps].Sample(
            steps =>
            {
                _ = Interlocked.Increment(ref cases);
                using var split = new SplitView();
                var signals = 0;
                using var watch = split.PositionChanged.SubscribeSafe(_ => signals++);
                var expectedSignals = 0;
                foreach (var step in steps)
                {
                    var before = split.Position;
                    if (step.IsMove)
                    {
                        split.Move(step.Number);
                        if (!double.IsNaN(step.Number) && Math.Abs(split.Position - before) > double.Epsilon)
                        {
                            expectedSignals++;
                        }
                    }
                    else
                    {
                        split.Position = step.Number;
                    }

                    if (split.Position < 0 || split.Position > 1 || signals != expectedSignals)
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that drags and keys keep the divider from 0 to 1.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_KeepsTheDividerFromZeroToOne() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new SplitView(),
            static split => split.Position >= 0 && split.Position <= 1)).IsTrue();

    /// <summary>One step: a move as the user makes it, or a position set from code.</summary>
    /// <param name="IsMove">Whether it is a move.</param>
    /// <param name="Number">The position.</param>
    private sealed record Step(bool IsMove, double Number);
}
