// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a media bar keeps its position between 0 and the duration, seeks only when the duration is known, and signals only what the user does.</summary>
public sealed class MediaBarMemberTests
{
    /// <summary>The most steps in one fuzz case.</summary>
    private const int MostSteps = 20;

    /// <summary>The length of the media in the example tests, in seconds.</summary>
    private const int ClipSeconds = 90;

    /// <summary>A place in the example media, in seconds.</summary>
    private const int MidSeconds = 30;

    /// <summary>The seconds an arrow key seeks by when none is asked for.</summary>
    private const double DefaultStep = 5;

    /// <summary>A step in seconds that the example asks for.</summary>
    private const double CustomStep = 12;

    /// <summary>What a step does.</summary>
    private enum Target
    {
        /// <summary>Sets the duration.</summary>
        SetDuration = 0,

        /// <summary>Sets the position from code.</summary>
        SetPosition = 1,

        /// <summary>Seeks as the user would.</summary>
        Seek = 2,
    }

    /// <summary>Verifies that a new bar is paused at the start with no duration, so it cannot seek.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_IsPausedAtTheStartAndCannotSeek()
    {
        using var bar = new MediaBar();

        using (Assert.Multiple())
        {
            await Assert.That(bar.IsPlaying).IsFalse();
            await Assert.That(bar.Position).IsEqualTo(TimeSpan.Zero);
            await Assert.That(bar.CanSeek).IsFalse();
            await Assert.That(bar.Fraction).IsEqualTo(0.0);
        }
    }

    /// <summary>Verifies that the user's play button turns playing over and signals it, and playing set from code signals nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Toggle_TurnsPlayingOverAndSignalsIt()
    {
        using var bar = new MediaBar();
        var seen = new List<bool>();
        using var watch = bar.IsPlayingChanged.SubscribeSafe(seen.Add);

        bar.IsPlaying = true;
        bar.Toggle();

        using (Assert.Multiple())
        {
            await Assert.That(seen).IsEquivalentTo([false]);
            await Assert.That(bar.IsPlaying).IsFalse();
        }
    }

    /// <summary>Verifies that a disabled bar ignores the play button and seeks.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DisabledBar_IgnoresPlayAndSeek()
    {
        using var bar = new MediaBar { Duration = TimeSpan.FromSeconds(ClipSeconds), IsEnabled = false };

        bar.Toggle();
        bar.Seek(TimeSpan.FromSeconds(MidSeconds));

        using (Assert.Multiple())
        {
            await Assert.That(bar.IsPlaying).IsFalse();
            await Assert.That(bar.Position).IsEqualTo(TimeSpan.Zero);
        }
    }

    /// <summary>Verifies that seeking moves inside the duration and signals the new position, and a seek to where it is signals nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Seek_MovesInsideTheDurationAndSignals()
    {
        using var bar = new MediaBar { Duration = TimeSpan.FromSeconds(ClipSeconds) };
        var seen = new List<TimeSpan>();
        using var watch = bar.PositionChanged.SubscribeSafe(seen.Add);

        bar.Seek(TimeSpan.FromSeconds(MidSeconds));
        bar.Seek(TimeSpan.FromSeconds(MidSeconds));
        bar.Seek(TimeSpan.FromDays(1));
        bar.Seek(TimeSpan.FromDays(-1));

        await Assert.That(seen).IsEquivalentTo([TimeSpan.FromSeconds(MidSeconds), TimeSpan.FromSeconds(ClipSeconds), TimeSpan.Zero]);
    }

    /// <summary>Verifies that a bar whose duration is not known cannot be seeked.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Seek_WithNoDuration_DoesNothing()
    {
        using var bar = new MediaBar();

        bar.Seek(TimeSpan.FromSeconds(MidSeconds));

        await Assert.That(bar.Position).IsEqualTo(TimeSpan.Zero);
    }

    /// <summary>Verifies that a shorter duration pulls the position back to its end.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Duration_Shortened_PullsThePositionBack()
    {
        using var bar = new MediaBar { Duration = TimeSpan.FromSeconds(ClipSeconds) };
        bar.Position = TimeSpan.FromSeconds(ClipSeconds);

        bar.Duration = TimeSpan.FromSeconds(MidSeconds);

        using (Assert.Multiple())
        {
            await Assert.That(bar.Position).IsEqualTo(TimeSpan.FromSeconds(MidSeconds));
            await Assert.That(bar.Fraction).IsEqualTo(1.0);
        }
    }

    /// <summary>Verifies that a step that is not a positive finite number becomes the default step.</summary>
    /// <param name="asked">The step asked for.</param>
    /// <param name="expected">The seconds an arrow key seeks by.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(CustomStep, CustomStep)]
    [Arguments(0.0, DefaultStep)]
    [Arguments(-CustomStep, DefaultStep)]
    [Arguments(double.NaN, DefaultStep)]
    [Arguments(double.PositiveInfinity, DefaultStep)]
    public async Task EffectiveStep_IsPositiveAndFinite(double asked, double expected)
    {
        using var bar = new MediaBar { StepSeconds = asked };

        await Assert.That(bar.EffectiveStep()).IsEqualTo(expected);
    }

    /// <summary>Verifies that after any durations, positions and seeks, the position is never negative or past a known duration, the fraction is from 0 to 1, and seeks signal only moves.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySteps_KeepThePositionBetweenZeroAndTheDuration()
    {
        var time = PropertyValues.Int.Select(static seconds => TimeSpan.FromSeconds(seconds));
        var step = Gen.Select(Gen.Enum<Target>(), time, static (which, span) => new Step(which, span));
        var cases = 0;
        step.Array[0, MostSteps].Sample(
            steps =>
            {
                _ = Interlocked.Increment(ref cases);
                using var bar = new MediaBar();
                var signals = 0;
                using var watch = bar.PositionChanged.SubscribeSafe(_ => signals++);
                foreach (var step in steps)
                {
                    var before = bar.Position;
                    var signalsBefore = signals;
                    Apply(bar, step);
                    var inside = bar.Position >= TimeSpan.Zero && (!bar.CanSeek || bar.Position <= bar.Duration);
                    var fractionOk = bar.Fraction >= 0 && bar.Fraction <= 1;
                    var signalledMove = step.Which != Target.Seek || signals == signalsBefore || bar.Position != before;
                    if (!inside || !fractionOk || !signalledMove)
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that keys and clicks on the bar keep the position between 0 and the duration.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_KeepsThePositionBetweenZeroAndTheDuration() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new MediaBar { Duration = TimeSpan.FromSeconds(ClipSeconds) },
            static bar => bar.Position >= TimeSpan.Zero && bar.Position <= bar.Duration)).IsTrue();

    /// <summary>Does one step to a media bar.</summary>
    /// <param name="bar">The bar.</param>
    /// <param name="step">The step.</param>
    private static void Apply(MediaBar bar, Step step)
    {
        switch (step.Which)
        {
            case Target.SetDuration:
            {
                bar.Duration = step.Time;
                break;
            }

            case Target.SetPosition:
            {
                bar.Position = step.Time;
                break;
            }

            default:
            {
                bar.Seek(step.Time);
                break;
            }
        }
    }

    /// <summary>One step: what it does and the time it uses.</summary>
    /// <param name="Which">What it does.</param>
    /// <param name="Time">The time it uses.</param>
    private sealed record Step(Target Which, TimeSpan Time);
}
