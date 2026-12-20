// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks the media clock against a plain model of a place that moves only while the clock runs.</summary>
public sealed class MediaClockFuzzTests
{
    /// <summary>The most steps in one case.</summary>
    private const int MostSteps = 40;

    /// <summary>The largest place or time step, in seconds.</summary>
    private const double Reach = 600;

    /// <summary>How far the clock may differ from the model, in seconds, for the tick rounding of the hand clock.</summary>
    private const double Slack = 1e-4;

    /// <summary>The widest difference, in seconds, that is only partly corrected.</summary>
    private const double SmallDifference = 0.1;

    /// <summary>The seconds at which a correction starts to jump.</summary>
    private const double Limit = 0.05;

    /// <summary>The kinds of step.</summary>
    private enum ClockAction
    {
        /// <summary>Holds the clock at a place.</summary>
        Hold = 0,

        /// <summary>Pauses the clock.</summary>
        Pause = 1,

        /// <summary>Starts the clock.</summary>
        Start = 2,

        /// <summary>Corrects the clock toward what is heard.</summary>
        Correct = 3,

        /// <summary>Lets time pass.</summary>
        Advance = 4,
    }

    /// <summary>Gets a number of seconds that is sometimes a small step from the place, where a correction only moves part of the way.</summary>
    private static Gen<double> Seconds { get; } = Gen.Frequency((FuzzCounts.Common, Gen.Double[-Reach, Reach]), (FuzzCounts.Rare, Gen.Double[0, SmallDifference]));

    /// <summary>Gets one step: what to do, and the seconds it may use.</summary>
    private static Gen<ClockStep> Steps { get; } = Gen.Select(Gen.Enum<ClockAction>(), Seconds, Gen.Double[0, Reach], static (action, seconds, passed) => new ClockStep(action, seconds, passed));

    /// <summary>Verifies that after any run of steps the clock's place, and whether it runs, match the model, and a second start does nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySteps_KeepThePlaceTheModelKeeps()
    {
        var checkedCases = 0;
        Steps.Array[1, MostSteps].Sample(
            steps =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return Follows(steps);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies that a clock that was never started stays at its place however long it waits, and correcting it changes nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AClockThatIsNotRunning_StaysWhereItWasHeld()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Double[-Reach, Reach], Gen.Double[0, Reach], Gen.Double[-Reach, Reach]).Sample(
            (place, wait, heard) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var time = new HandClock();
                var clock = new MediaClock(time);
                clock.Hold(place);
                time.Advance(TimeSpan.FromSeconds(wait));
                clock.Correct(heard);
                return FuzzNumbers.Near(clock.Position, place) && !clock.IsRunning;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies a correction of exactly the limit agrees with the model, whichever side rounding puts it on.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CorrectionAtTheLimit_AgreesWithTheModel() =>
        await Assert.That(Follows([new(ClockAction.Hold, Limit, 0), new(ClockAction.Start, 0, 0), new(ClockAction.Advance, 0, Limit + Limit), new(ClockAction.Correct, Limit + Limit, 0)])).IsTrue();

    /// <summary>Runs the steps against the clock and the model, comparing after each.</summary>
    /// <param name="steps">The steps.</param>
    /// <returns><see langword="true"/> when they agree after every step.</returns>
    private static bool Follows(ClockStep[] steps)
    {
        var time = new HandClock();
        var clock = new MediaClock(time);
        var model = new ClockModel();
        foreach (var step in steps)
        {
            if (!Apply(step, clock, time, model) || clock.IsRunning != model.Running || !FuzzNumbers.Near(clock.Position, model.Place, Slack))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Does one step to the clock and to the model.</summary>
    /// <param name="step">The step.</param>
    /// <param name="clock">The clock.</param>
    /// <param name="time">The time the clock follows.</param>
    /// <param name="model">The model.</param>
    /// <returns><see langword="false"/> when the clock's own answer was wrong.</returns>
    private static bool Apply(ClockStep step, MediaClock clock, HandClock time, ClockModel model)
    {
        switch (step.Action)
        {
            case ClockAction.Hold:
            {
                clock.Hold(step.Seconds);
                model.Place = step.Seconds;
                model.Running = false;
                return true;
            }

            case ClockAction.Pause:
            {
                clock.Pause();
                model.Running = false;
                return true;
            }

            case ClockAction.Start:
            {
                var started = clock.Start() != model.Running;
                model.Running = true;
                return started;
            }

            case ClockAction.Correct:
            {
                clock.Correct(step.Seconds);
                model.Correct(step.Seconds, clock.Position);
                return true;
            }

            default:
            {
                time.Advance(TimeSpan.FromSeconds(step.Passed));
                model.Place += model.Running ? step.Passed : 0;
                return true;
            }
        }
    }

    /// <summary>The plain model of the clock: a place, and whether time moves it.</summary>
    private sealed class ClockModel
    {
        /// <summary>The share of a small difference one correction removes.</summary>
        private const double Gain = 0.25;

        /// <summary>Gets or sets the place in seconds.</summary>
        internal double Place { get; set; }

        /// <summary>Gets or sets a value indicating whether time moves the place.</summary>
        internal bool Running { get; set; }

        /// <summary>Moves a running place toward what is heard: all the way for a big difference, part of the way for a small one.</summary>
        /// <param name="heard">The place heard.</param>
        /// <param name="corrected">The place the clock went to.</param>
        internal void Correct(double heard, double corrected)
        {
            if (!Running)
            {
                return;
            }

            var difference = heard - Place;
            var size = Math.Abs(difference);

            // At the limit itself, rounding decides which side the clock is on. Both answers are right there, so the model goes the way the clock went.
            var jumps = Math.Abs(size - Limit) < Slack ? Math.Abs(corrected - heard) < Slack : size > Limit;
            Place += jumps ? difference : difference * Gain;
        }
    }

    /// <summary>One step of the clock.</summary>
    /// <param name="Action">What to do.</param>
    /// <param name="Seconds">The place to hold or the place heard.</param>
    /// <param name="Passed">The seconds that pass for an advance.</param>
    private sealed record ClockStep(ClockAction Action, double Seconds, double Passed);
}
