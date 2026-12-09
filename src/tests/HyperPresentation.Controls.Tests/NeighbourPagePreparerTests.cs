// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Sheets;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Concurrency;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the neighbour preparer: it waits out a debounce, prepares the sheets around the visited one, and stands aside for visible work.</summary>
public sealed class NeighbourPagePreparerTests
{
    /// <summary>The sheets of the test source.</summary>
    private const int Sheets = 10;

    /// <summary>The sheet visited.</summary>
    private const int Visited = 5;

    /// <summary>The debounce, in milliseconds.</summary>
    private const int DebounceMilliseconds = 100;

    /// <summary>The milliseconds a check for quiet waits.</summary>
    private const int QuietMilliseconds = 50;

    /// <summary>The look-aheads a full set of neighbours makes.</summary>
    private const int Neighbours = 3;

    /// <summary>The scale visited at.</summary>
    private const float Scale = 1.5F;

    /// <summary>The default debounce, in milliseconds.</summary>
    private const int DefaultMilliseconds = 125;

    /// <summary>The time before the preparer starts work.</summary>
    private static readonly TimeSpan Debounce = TimeSpan.FromMilliseconds(DebounceMilliseconds);

    /// <summary>The time between checks for quiet.</summary>
    private static readonly TimeSpan QuietCheck = TimeSpan.FromMilliseconds(QuietMilliseconds);

    /// <summary>Verifies that the constructor and visit refuse missing arguments, and the default debounce is 125 milliseconds.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Arguments_AreChecked()
    {
        var clock = new VirtualClock();
        using var preparer = new NeighbourPagePreparer(static () => false, static () => false, Debounce, clock);
        using var source = new ScriptedSource(Sheets);

        await Assert.That(static () => new NeighbourPagePreparer(null!, static () => false, Debounce, new VirtualClock())).Throws<ArgumentNullException>();
        await Assert.That(static () => new NeighbourPagePreparer(static () => false, null!, Debounce, new VirtualClock())).Throws<ArgumentNullException>();
        await Assert.That(static () => new NeighbourPagePreparer(static () => false, static () => false, Debounce, null!)).Throws<ArgumentNullException>();
        await Assert.That(() => preparer.Visit(null!, Visited, Scale)).Throws<ArgumentNullException>();
        await Assert.That(NeighbourPagePreparer.DefaultDebounce).IsEqualTo(TimeSpan.FromMilliseconds(DefaultMilliseconds));
        await Assert.That(source.Prepares).IsEqualTo(0);
    }

    /// <summary>Verifies that nothing is prepared until the debounce passes, then the next two sheets and the one behind are.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Visit_PreparesNeighboursAfterTheDebounce()
    {
        var clock = new VirtualClock();
        using var preparer = new NeighbourPagePreparer(static () => false, static () => false, Debounce, clock);
        using var source = new ScriptedSource(Sheets);
        var prepared = new List<int>();
        source.Preparing = sheet =>
        {
            prepared.Add(sheet);
            return Signal.Return(RxVoid.Default);
        };
        var finished = new int[1];

        preparer.Visit(source, Visited, Scale);
        using var done = preparer.Latest.SubscribeSafe(_ => Interlocked.Increment(ref finished[0]));
        var early = source.Prepares;
        clock.AdvanceBy(Debounce);

        await Assert.That(early).IsEqualTo(0);
        await Assert.That(prepared).IsEquivalentTo([Visited + 1, Visited + Neighbours - 1, Visited - 1]);
        await Assert.That(source.Aheads).IsEqualTo(Neighbours);
        await Assert.That(finished[0]).IsEqualTo(1);
    }

    /// <summary>Verifies that visiting the same sheet again does nothing, and moving back prepares the sheet behind first.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Visit_RepeatedDoesNothing_AndMovingBackPreparesBehindFirst()
    {
        var clock = new VirtualClock();
        using var preparer = new NeighbourPagePreparer(static () => false, static () => false, Debounce, clock);
        using var source = new ScriptedSource(Sheets);
        var prepared = new List<int>();
        source.Preparing = sheet =>
        {
            prepared.Add(sheet);
            return Signal.Return(RxVoid.Default);
        };

        preparer.Visit(source, Visited, Scale);
        preparer.Visit(source, Visited, Scale);
        clock.AdvanceBy(Debounce);
        var forward = prepared.Count;
        prepared.Clear();
        preparer.Visit(source, Visited - 1, Scale);
        clock.AdvanceBy(Debounce);

        await Assert.That(forward).IsEqualTo(Neighbours);
        await Assert.That(prepared[0]).IsEqualTo(Visited - 1 - 1);
    }

    /// <summary>Verifies that visiting another sheet before the debounce ends restarts it, so only the last visit is prepared around.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Visit_ReplacesAVisitStillWaiting()
    {
        var clock = new VirtualClock();
        using var preparer = new NeighbourPagePreparer(static () => false, static () => false, Debounce, clock);
        using var source = new ScriptedSource(Sheets);
        var prepared = new List<int>();
        source.Preparing = sheet =>
        {
            prepared.Add(sheet);
            return Signal.Return(RxVoid.Default);
        };

        preparer.Visit(source, Visited, Scale);
        preparer.Visit(source, 0, Scale);
        clock.AdvanceBy(Debounce);

        await Assert.That(prepared).IsEquivalentTo([1, Neighbours - 1]);
    }

    /// <summary>Verifies that work stops when memory is under pressure or the source is disposed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Visit_StopsUnderPressureOrForADisposedSource()
    {
        var clock = new VirtualClock();
        var pressure = true;
        using var preparer = new NeighbourPagePreparer(static () => false, () => pressure, Debounce, clock);
        using var source = new ScriptedSource(Sheets);
        var finished = new int[1];

        preparer.Visit(source, Visited, Scale);
        using var done = preparer.Latest.SubscribeSafe(_ => Interlocked.Increment(ref finished[0]));
        clock.AdvanceBy(Debounce);
        var underPressure = source.Prepares;
        pressure = false;
        source.MarkDisposed();
        preparer.Visit(source, 0, Scale);
        clock.AdvanceBy(Debounce);

        await Assert.That(underPressure).IsEqualTo(0);
        await Assert.That(source.Prepares).IsEqualTo(0);
        await Assert.That(finished[0]).IsEqualTo(1);
    }

    /// <summary>Verifies that a failed preparation is logged and ends the run, leaving the damaged page to be reported when the reader reaches it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Visit_EndsTheRunAtAFailedPreparation()
    {
        var clock = new VirtualClock();
        using var preparer = new NeighbourPagePreparer(static () => false, static () => false, Debounce, clock);
        using var source = new ScriptedSource(Sheets);
        source.Preparing = static _ => throw new InvalidOperationException("The page could not be read.");

        preparer.Visit(source, Visited, Scale);
        clock.AdvanceBy(Debounce);

        await Assert.That(source.Prepares).IsEqualTo(1);
        await Assert.That(source.Aheads).IsEqualTo(0);
    }

    /// <summary>Verifies that a failure that means the process is failing is not hidden as a skipped page.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Visit_DoesNotHideAFatalFailure()
    {
        var clock = new VirtualClock();
        using var preparer = new NeighbourPagePreparer(static () => false, static () => false, Debounce, clock);
        using var source = new ScriptedSource(Sheets);
        var finished = new int[1];
        source.Preparing = static _ => throw new MemoryShortageException();

        preparer.Visit(source, Visited, Scale);
        using var done = preparer.Latest.SubscribeSafe(_ => Interlocked.Increment(ref finished[0]));
        clock.AdvanceBy(Debounce);

        await Assert.That(source.Prepares).IsEqualTo(1);
        await Assert.That(finished[0]).IsEqualTo(1);
    }

    /// <summary>Verifies that visible work cancels the preparation under way, which tries again at once when nothing visible is waiting.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Preempt_CancelsTheAttemptAndTriesAgain()
    {
        var clock = new VirtualClock();
        using var preparer = new NeighbourPagePreparer(static () => false, static () => false, Debounce, clock);
        using var source = new ScriptedSource(Sheets);
        var gate = new Signal<RxVoid>();
        source.Preparing = _ => source.Prepares == 1 ? gate : Signal.Return(RxVoid.Default);

        preparer.Visit(source, Visited, Scale);
        clock.AdvanceBy(Debounce);
        var stuck = source.Prepares;
        preparer.Preempt();

        await Assert.That(stuck).IsEqualTo(1);
        await Assert.That(source.Prepares).IsEqualTo(Neighbours + 1);
        await Assert.That(source.Aheads).IsEqualTo(Neighbours);
    }

    /// <summary>Verifies that after visible work cancels an attempt, preparation waits until nothing visible is waiting before it tries again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Preempt_WaitsForQuietWhenVisibleWorkIsWaiting()
    {
        var clock = new VirtualClock();
        var visible = true;
        using var preparer = new NeighbourPagePreparer(() => visible, static () => false, Debounce, clock);
        using var source = new ScriptedSource(Sheets);
        var gate = new Signal<RxVoid>();
        source.Preparing = _ => source.Prepares == 1 ? gate : Signal.Return(RxVoid.Default);

        preparer.Visit(source, Visited, Scale);
        clock.AdvanceBy(Debounce);
        preparer.Preempt();
        clock.AdvanceBy(QuietCheck);
        var whileBusy = source.Prepares;
        visible = false;
        clock.AdvanceBy(QuietCheck);

        await Assert.That(whileBusy).IsEqualTo(1);
        await Assert.That(source.Prepares).IsEqualTo(Neighbours + 1);
    }

    /// <summary>Verifies that preempting with nothing under way does nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Preempt_WithNothingUnderWay_DoesNothing()
    {
        var clock = new VirtualClock();
        using var preparer = new NeighbourPagePreparer(static () => false, static () => false, Debounce, clock);
        using var source = new ScriptedSource(Sheets);

        preparer.Preempt();

        await Assert.That(source.Prepares).IsEqualTo(0);
    }

    /// <summary>Verifies that a reset stops the work under way and lets the same sheet be visited again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Reset_StopsWorkAndAllowsTheSameSheetAgain()
    {
        var clock = new VirtualClock();
        using var preparer = new NeighbourPagePreparer(static () => false, static () => false, Debounce, clock);
        using var source = new ScriptedSource(Sheets);

        // A reset before any visit has nothing to stop.
        preparer.Reset();
        preparer.Visit(source, Visited, Scale);
        preparer.Reset();
        clock.AdvanceBy(Debounce);
        var afterReset = source.Prepares;
        preparer.Visit(source, Visited, Scale);
        clock.AdvanceBy(Debounce);

        await Assert.That(afterReset).IsEqualTo(0);
        await Assert.That(source.Prepares).IsEqualTo(Neighbours);
    }

    /// <summary>Verifies that after the dispose a visit does nothing, and disposing twice is harmless.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_StopsEverything()
    {
        var clock = new VirtualClock();
        var preparer = new NeighbourPagePreparer(static () => false, static () => false, Debounce, clock);
        using var source = new ScriptedSource(Sheets);

        preparer.Visit(source, Visited, Scale);
        preparer.Dispose();
        preparer.Dispose();
        preparer.Visit(source, 0, Scale);
        clock.AdvanceBy(Debounce);

        await Assert.That(source.Prepares).IsEqualTo(0);
    }

    /// <summary>A failure that the preparer treats as the process failing, as running out of memory is.</summary>
    private sealed class MemoryShortageException : OutOfMemoryException
    {
        /// <summary>Initializes a new instance of the <see cref="MemoryShortageException"/> class.</summary>
        public MemoryShortageException()
        {
        }

        /// <summary>Initializes a new instance of the <see cref="MemoryShortageException"/> class.</summary>
        /// <param name="message">The message.</param>
        public MemoryShortageException(string message)
            : base(message)
        {
        }

        /// <summary>Initializes a new instance of the <see cref="MemoryShortageException"/> class.</summary>
        /// <param name="message">The message.</param>
        /// <param name="innerException">The inner failure.</param>
        public MemoryShortageException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
