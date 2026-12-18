// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Core.Reactive;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Core.Tests;

/// <summary>
/// Checks <see cref="LazySequence.Concat{T}"/> against a list model over any run of signals that give values and then end or fail, a
/// sequence that may fail while it is read, and a watcher that may stop at any point: the watcher sees every value in order until the
/// first failure or its own stop, then exactly one ending, and the sequence is never read ahead of the signal that runs.
/// </summary>
public sealed class LazySequenceFuzzTests
{
    /// <summary>The most signals in a sequence.</summary>
    private const int MostSignals = 6;

    /// <summary>The most values one signal gives.</summary>
    private const int MostValues = 4;

    /// <summary>Gets one signal's script: its values and whether it fails instead of ending.</summary>
    private static Gen<SignalScript> Scripts { get; } = Gen.Select(
        Gen.Int[0, 99].Array[0, MostValues],
        Gen.Frequency((FuzzCounts.Common, Gen.Const(false)), (FuzzCounts.Rare, Gen.Const(true))),
        static (values, fails) => new SignalScript(values, fails));

    /// <summary>Gets a whole run: the signals, where the sequence fails if it does, and after how many steps the watcher stops if it does.</summary>
    private static Gen<SequenceRun> Runs { get; } =
        from scripts in Scripts.Array[0, MostSignals]
        from failAt in Gen.Frequency((FuzzCounts.Common, Gen.Const(-1)), (FuzzCounts.Rare, Gen.Int[0, scripts.Length]))
        from stopAfter in Gen.Frequency((FuzzCounts.Common, Gen.Const(-1)), (FuzzCounts.Rare, Gen.Int[0, (MostSignals * (MostValues + 1)) + 1]))
        select new SequenceRun(scripts, failAt, stopAfter);

    /// <summary>Verifies the watcher sees what the model says, and the sequence is read one signal at a time.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRun_MatchesTheModel()
    {
        var checkedCases = 0;
        Runs.Sample(
            run =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return Observe(run) == Model(run);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>
    /// Verifies that signals that give their values while they are subscribed to are walked in order, one at a time, and that a
    /// walk stopped while a signal is being subscribed to stops that signal too.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyReadySignals_StopWhereAsked()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[0, MostSignals], Gen.Int[0, MostSignals]).Sample(
            (ready, stopAt) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return ObserveReady(ready, stopAt) == ModelReady(ready, stopAt);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Walks a first signal that waits, then ready signals, one of which stops the walk as it is subscribed to.</summary>
    /// <param name="ready">The number of ready signals after the first.</param>
    /// <param name="stopAt">The signal that stops the walk as it is subscribed to, counting from 1; past the last, none does.</param>
    /// <returns>What the watcher saw.</returns>
    private static string ObserveReady(int ready, int stopAt)
    {
        var first = new Signal<int>();
        var walk = new ReadyWalk(first, ready, stopAt);
        var watch = LazySequence.Concat(walk.Signals()).SubscribeSafe(
            value => walk.Seen.Add(value.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            error => walk.Seen.Add($"error:{error.Message}"),
            () => walk.Seen.Add("done"));
        walk.Watch = watch;
        first.OnCompleted();
        watch.Dispose();
        return $"{string.Join(',', walk.Seen)} after {walk.Disposed} stopped";
    }

    /// <summary>Works out what the watcher of ready signals should see.</summary>
    /// <param name="ready">The number of ready signals.</param>
    /// <param name="stopAt">The signal that stops the walk.</param>
    /// <returns>What it should see.</returns>
    private static string ModelReady(int ready, int stopAt)
    {
        var stops = stopAt >= 1 && stopAt <= ready;
        var values = Enumerable.Range(1, stops ? stopAt - 1 : ready).Select(static value => value.ToString(System.Globalization.CultureInfo.InvariantCulture));
        var seen = stops ? values : values.Append("done");
        return $"{string.Join(',', seen)} after {(stops ? 1 : 0)} stopped";
    }

    /// <summary>Drives a run through the real walk and records what the watcher saw.</summary>
    /// <param name="run">The run.</param>
    /// <returns>What the watcher saw, or a mark that the sequence was read ahead.</returns>
    private static string Observe(SequenceRun run)
    {
        Signal<int>[] signals = [.. run.Scripts.Select(static _ => new Signal<int>())];
        var read = new List<int>();
        var seen = new List<string>();
        var watch = LazySequence.Concat(Walk(signals, run.FailAt, read)).SubscribeSafe(
            value => seen.Add(value.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            error => seen.Add($"error:{error.Message}"),
            () => seen.Add("done"));
        var steps = 0;
        for (var index = 0; index < signals.Length; index++)
        {
            // The walk asks for a signal only once the one before it has ended, so it has read exactly this far.
            var ended = run.Stopped(steps) || seen.Exists(static entry => entry.StartsWith("error", StringComparison.Ordinal));
            if (!ended && read.Count != index + 1)
            {
                return "read ahead";
            }

            foreach (var value in run.Scripts[index].Values)
            {
                Step(watch, run, ref steps);
                signals[index].OnNext(value);
            }

            Step(watch, run, ref steps);
            if (run.Scripts[index].Fails)
            {
                signals[index].OnError(new InvalidOperationException($"signal {index}"));
            }
            else
            {
                signals[index].OnCompleted();
            }
        }

        watch.Dispose();
        return string.Join(',', seen);
    }

    /// <summary>Counts a step and stops the watcher when the run says to.</summary>
    /// <param name="watch">The watcher's subscription.</param>
    /// <param name="run">The run.</param>
    /// <param name="steps">The steps taken so far.</param>
    private static void Step(IDisposable watch, SequenceRun run, ref int steps)
    {
        var taken = steps;
        steps++;
        if (taken == run.StopAfter)
        {
            watch.Dispose();
        }
    }

    /// <summary>Works out what the watcher should see, the plain way.</summary>
    /// <param name="run">The run.</param>
    /// <returns>What it should see.</returns>
    private static string Model(SequenceRun run)
    {
        var seen = new List<string>();
        var steps = 0;
        for (var index = 0; index <= run.Scripts.Length; index++)
        {
            if (index == run.FailAt)
            {
                return Ended(seen, "error:sequence");
            }

            if (index == run.Scripts.Length)
            {
                return Ended(seen, "done");
            }

            foreach (var value in run.Scripts[index].Values)
            {
                steps++;
                if (run.Stopped(steps))
                {
                    return string.Join(',', seen);
                }

                seen.Add(value.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }

            steps++;
            if (run.Stopped(steps))
            {
                return string.Join(',', seen);
            }

            if (run.Scripts[index].Fails)
            {
                return Ended(seen, $"error:signal {index}");
            }
        }

        return string.Join(',', seen);
    }

    /// <summary>Adds the ending to what was seen.</summary>
    /// <param name="seen">The values seen.</param>
    /// <param name="ending">The ending.</param>
    /// <returns>Everything seen.</returns>
    private static string Ended(List<string> seen, string ending)
    {
        seen.Add(ending);
        return string.Join(',', seen);
    }

    /// <summary>Walks the signals, noting each one read, and fails where the run says.</summary>
    /// <param name="signals">The signals.</param>
    /// <param name="failAt">Where the sequence fails, or -1.</param>
    /// <param name="read">Where the reads are noted.</param>
    /// <returns>The sequence.</returns>
    /// <exception cref="InvalidOperationException">The sequence fails at <paramref name="failAt"/>.</exception>
    private static IEnumerable<IObservable<int>> Walk(Signal<int>[] signals, int failAt, List<int> read)
    {
        for (var index = 0; index <= signals.Length; index++)
        {
            read.Add(index);
            if (index == failAt)
            {
                throw new InvalidOperationException("sequence");
            }

            if (index == signals.Length)
            {
                yield break;
            }

            yield return signals[index];
        }
    }

    /// <summary>A walk of a waiting signal and then ready ones, whose watcher one of them stops as it is subscribed to.</summary>
    /// <param name="first">The signal that waits.</param>
    /// <param name="ready">The number of ready signals.</param>
    /// <param name="stopAt">The ready signal that stops the watcher.</param>
    private sealed class ReadyWalk(Signal<int> first, int ready, int stopAt)
    {
        /// <summary>Gets what the watcher saw.</summary>
        public List<string> Seen { get; } = [];

        /// <summary>Gets the number of signals stopped by the walk while they ran.</summary>
        public int Disposed { get; private set; }

        /// <summary>Gets or sets the watcher's subscription.</summary>
        public IDisposable? Watch { get; set; }

        /// <summary>Gives the signals in order.</summary>
        /// <returns>The signals.</returns>
        public IEnumerable<IObservable<int>> Signals()
        {
            yield return first;
            for (var index = 1; index <= ready; index++)
            {
                var value = index;
                yield return Signal.Create<int>(observer =>
                {
                    if (value == stopAt)
                    {
                        Watch?.Dispose();
                        return new CountingDisposable(() => Disposed++);
                    }

                    observer.OnNext(value);
                    observer.OnCompleted();
                    return new CountingDisposable(static () => { });
                });
            }
        }
    }

    /// <summary>Runs an action once when disposed.</summary>
    /// <param name="dispose">The action.</param>
    private sealed class CountingDisposable(Action dispose) : IDisposable
    {
        /// <inheritdoc/>
        public void Dispose() => dispose();
    }

    /// <summary>One signal's script.</summary>
    /// <param name="Values">The values it gives.</param>
    /// <param name="Fails">Whether it fails instead of ending.</param>
    private sealed record SignalScript(int[] Values, bool Fails);

    /// <summary>A whole run.</summary>
    /// <param name="Scripts">The signals' scripts.</param>
    /// <param name="FailAt">The read at which the sequence fails, or -1.</param>
    /// <param name="StopAfter">The step after which the watcher stops, or -1.</param>
    private sealed record SequenceRun(SignalScript[] Scripts, int FailAt, int StopAfter)
    {
        /// <summary>Tells whether the watcher has stopped once this many steps were taken.</summary>
        /// <param name="steps">The steps taken.</param>
        /// <returns><see langword="true"/> once it has.</returns>
        public bool Stopped(int steps) => StopAfter >= 0 && steps > StopAfter;
    }
}
