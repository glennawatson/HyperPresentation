// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a step indicator lets the user go back in a linear flow, anywhere in a free one, and signals each move.</summary>
public sealed class StepIndicatorMemberTests
{
    /// <summary>The most steps the fuzz test makes.</summary>
    private const int MostSteps = 8;

    /// <summary>The most moves in one fuzz case.</summary>
    private const int MostMoves = 16;

    /// <summary>The number of steps in the example tests.</summary>
    private const int Stages = 4;

    /// <summary>The step the example tests start on.</summary>
    private const int Third = 2;

    /// <summary>The first of the example steps.</summary>
    private const string Account = "Account";

    /// <summary>The second of the example steps.</summary>
    private const string Plan = "Plan";

    /// <summary>The third of the example steps.</summary>
    private const string Pay = "Pay";

    /// <summary>The fourth of the example steps.</summary>
    private const string Done = "Done";

    /// <summary>One thing done to the indicator.</summary>
    private enum Target
    {
        /// <summary>Sets the current step from code.</summary>
        Current = 0,

        /// <summary>Goes to a step as the user would.</summary>
        GoTo = 1,

        /// <summary>Makes the flow linear.</summary>
        MakeLinear = 2,

        /// <summary>Makes the flow free.</summary>
        MakeFree = 3,
    }

    /// <summary>Verifies that a new indicator is linear, has no steps, and is on the first step.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_IsLinearWithNoStepsOnTheFirstStep()
    {
        using var indicator = new StepIndicator();

        using (Assert.Multiple())
        {
            await Assert.That(indicator.IsLinear).IsTrue();
            await Assert.That(indicator.Shown).IsEqualTo(0);
            await Assert.That(indicator.Current).IsEqualTo(0);
        }
    }

    /// <summary>Verifies that a linear flow lets the user go back but not forward, and a free flow lets them go to any other step.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CanGoTo_LinearGoesBackOnly_FreeGoesAnywhere()
    {
        using var indicator = new StepIndicator { Steps = [Account, Plan, Pay, Done], Current = Third };

        var linearBack = indicator.CanGoTo(1);
        var linearForward = indicator.CanGoTo(Stages - 1);
        indicator.IsLinear = false;

        using (Assert.Multiple())
        {
            await Assert.That(linearBack).IsTrue();
            await Assert.That(linearForward).IsFalse();
            await Assert.That(indicator.CanGoTo(Stages - 1)).IsTrue();
            await Assert.That(indicator.CanGoTo(Third)).IsFalse();
            await Assert.That(indicator.CanGoTo(Stages)).IsFalse();
        }
    }

    /// <summary>Verifies that going to a step makes it current and signals it, and a move that is not allowed does neither.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GoTo_MakesTheStepCurrentAndSignals_ButNotWhenNotAllowed()
    {
        using var indicator = new StepIndicator { Steps = [Account, Plan, Pay, Done], Current = Third };
        var seen = new List<int>();
        using var watch = indicator.CurrentChanged.SubscribeSafe(seen.Add);

        indicator.GoTo(Stages - 1);
        indicator.GoTo(0);

        using (Assert.Multiple())
        {
            await Assert.That(seen).IsEquivalentTo([0]);
            await Assert.That(indicator.Current).IsEqualTo(0);
        }
    }

    /// <summary>Verifies that after any run of settings and moves the current step is never negative, a move lands where it was sent, and signals match the allowed moves.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRunOfSteps_SignalExactlyTheAllowedMoves()
    {
        var move = Gen.Select(Gen.Enum<Target>(), PropertyValues.Int, static (which, number) => new Move(which, number));
        var cases = 0;
        Gen.Select(Gen.Int[0, MostSteps], move.Array[0, MostMoves]).Sample(
            (count, moves) =>
            {
                _ = Interlocked.Increment(ref cases);
                using var indicator = new StepIndicator { Steps = Enumerable.Range(0, count).Select(static place => $"Step {place}").ToArray() };
                var signals = 0;
                using var watch = indicator.CurrentChanged.SubscribeSafe(_ => signals++);
                var expectedSignals = 0;
                foreach (var move in moves)
                {
                    var allowed = move.Which == Target.GoTo && move.Number >= 0 && move.Number < count && move.Number != indicator.Current && (!indicator.IsLinear || move.Number < indicator.Current);
                    Apply(indicator, move);
                    expectedSignals += allowed ? 1 : 0;
                    if (indicator.Current < 0 || signals != expectedSignals || (allowed && indicator.Current != move.Number))
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that keys and clicks never leave the current step negative.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_KeepsTheCurrentStepNotNegative() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new StepIndicator { Steps = [Account, Plan, Pay, Done], IsLinear = false },
            static indicator => indicator.Current >= 0)).IsTrue();

    /// <summary>Does one thing to an indicator.</summary>
    /// <param name="indicator">The indicator.</param>
    /// <param name="move">The move.</param>
    private static void Apply(StepIndicator indicator, Move move)
    {
        switch (move.Which)
        {
            case Target.Current:
            {
                indicator.Current = move.Number;
                break;
            }

            case Target.GoTo:
            {
                indicator.GoTo(move.Number);
                break;
            }

            case Target.MakeLinear:
            {
                indicator.IsLinear = true;
                break;
            }

            default:
            {
                indicator.IsLinear = false;
                break;
            }
        }
    }

    /// <summary>One move: what it does and the number it is given.</summary>
    /// <param name="Which">What it does.</param>
    /// <param name="Number">The step.</param>
    private sealed record Move(Target Which, int Number);
}
