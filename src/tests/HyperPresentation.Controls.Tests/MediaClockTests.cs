// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks how <see cref="MediaClock"/> holds, runs and follows what is heard.</summary>
public sealed class MediaClockTests
{
    /// <summary>The seconds the tests move the clock on.</summary>
    private const double Second = 1;

    /// <summary>A difference small enough for the clock to ease toward what is heard.</summary>
    private const double Near = 0.04;

    /// <summary>Verifies that a held clock does not move with time.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Hold_StopsAtThePlace()
    {
        var time = new ManualTimeProvider();
        var clock = new MediaClock(time);

        clock.Hold(Second);
        time.Advance(TimeSpan.FromSeconds(Second));

        await Assert.That(clock.Position).IsEqualTo(Second);
        await Assert.That(clock.IsRunning).IsFalse();
    }

    /// <summary>Verifies that a started clock moves with time from where it was held, and a second start does nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Start_RunsFromTheHeldPlace()
    {
        var time = new ManualTimeProvider();
        var clock = new MediaClock(time);
        clock.Hold(Second);

        var first = clock.Start();
        time.Advance(TimeSpan.FromSeconds(Second));
        var second = clock.Start();
        time.Advance(TimeSpan.FromSeconds(Second));

        await Assert.That(first).IsTrue();
        await Assert.That(second).IsFalse();
        await Assert.That(clock.Position).IsEqualTo(Second + Second + Second);
    }

    /// <summary>Verifies that pausing keeps the place the clock had reached.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Pause_KeepsThePlaceReached()
    {
        var time = new ManualTimeProvider();
        var clock = new MediaClock(time);
        _ = clock.Start();
        time.Advance(TimeSpan.FromSeconds(Second));

        clock.Pause();
        time.Advance(TimeSpan.FromSeconds(Second));

        await Assert.That(clock.Position).IsEqualTo(Second);
        await Assert.That(clock.IsRunning).IsFalse();
    }

    /// <summary>Verifies that a clock far from what is heard jumps to it, and one near it moves only part of the way.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Correct_JumpsWhenFarAndEasesWhenNear()
    {
        var time = new ManualTimeProvider();
        var clock = new MediaClock(time);
        _ = clock.Start();

        clock.Correct(Second);
        var jumped = clock.Position;
        clock.Correct(Second + Near);
        var eased = clock.Position;

        await Assert.That(jumped).IsEqualTo(Second);
        await Assert.That(eased).IsGreaterThan(Second).And.IsLessThan(Second + Near);
    }

    /// <summary>Verifies that a clock that is not running ignores what is heard.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Correct_WhileHeld_ChangesNothing()
    {
        var clock = new MediaClock(new ManualTimeProvider());
        clock.Hold(0);

        clock.Correct(Second);

        await Assert.That(clock.Position).IsEqualTo(0);
    }
}
