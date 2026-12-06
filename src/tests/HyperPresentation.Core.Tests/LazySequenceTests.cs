// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Reactive;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Core.Tests;

/// <summary>Checks the concatenation that walks its sequence by hand, one signal at a time.</summary>
public sealed class LazySequenceTests
{
    /// <summary>The value the second signal gives.</summary>
    private const int Second = 2;

    /// <summary>Verifies that a missing sequence is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Concat_RefusesMissingSequence() =>
        await Assert.That(static () => LazySequence.Concat<int>(null!)).Throws<ArgumentNullException>();

    /// <summary>Verifies that signals are run in order, each after the one before ends, and the whole ends once the last does.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Concat_RunsSignalsInOrder()
    {
        var first = new Signal<int>();
        var second = new Signal<int>();
        var seen = new List<int>();
        var completed = new List<bool>();
        var read = new List<int>();

        using var watch = LazySequence.Concat(Walk([first, second], read)).SubscribeSafe(seen.Add, static _ => { }, () => completed.Add(true));
        first.OnNext(1);
        var afterFirst = read.Count;
        first.OnCompleted();
        second.OnNext(Second);
        second.OnCompleted();

        await Assert.That(seen).IsEquivalentTo([1, Second]);
        await Assert.That(afterFirst).IsEqualTo(1);
        await Assert.That(read).IsEquivalentTo([0, 1]);
        await Assert.That(completed).Count().IsEqualTo(1);
    }

    /// <summary>Verifies that an empty sequence completes at once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Concat_OfNothing_Completes()
    {
        var completed = new List<bool>();

        using var watch = LazySequence.Concat<int>([]).SubscribeSafe(static _ => { }, static _ => { }, () => completed.Add(true));

        await Assert.That(completed).Count().IsEqualTo(1);
    }

    /// <summary>Verifies that a signal that fails ends the walk with its failure and the rest is never read.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Concat_StopsAtAFailure()
    {
        var first = new Signal<int>();
        var second = new Signal<int>();
        var read = new List<int>();
        var errors = new List<Exception>();
        var failure = new InvalidOperationException("A signal failed.");

        using var watch = LazySequence.Concat(Walk([first, second], read)).SubscribeSafe(static _ => { }, errors.Add);
        first.OnError(failure);
        first.OnNext(1);

        await Assert.That(errors.Single()).IsSameReferenceAs(failure);
        await Assert.That(read).IsEquivalentTo([0]);
    }

    /// <summary>Verifies that a sequence that fails while it is read ends the walk with that failure.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Concat_ASequenceThatFails_EndsWithItsFailure()
    {
        var errors = new List<Exception>();

        using var watch = LazySequence.Concat(Failing()).SubscribeSafe(static _ => { }, errors.Add);

        await Assert.That(errors.Select(static error => error.Message)).IsEquivalentTo(["The sequence failed."]);
    }

    /// <summary>Verifies that disposing the subscription stops the walk, so later values and signals are ignored.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Concat_Dispose_StopsTheWalk()
    {
        var first = new Signal<int>();
        var second = new Signal<int>();
        var seen = new List<int>();
        var read = new List<int>();

        var watch = LazySequence.Concat(Walk([first, second], read)).SubscribeSafe(seen.Add);
        first.OnNext(1);
        watch.Dispose();
        first.OnNext(Second);
        first.OnCompleted();

        await Assert.That(seen).IsEquivalentTo([1]);
        await Assert.That(read).IsEquivalentTo([0]);
    }

    /// <summary>Walks signals, noting the index of each as it is read.</summary>
    /// <param name="signals">The signals to walk.</param>
    /// <param name="read">Where the indexes are noted.</param>
    /// <returns>The same signals, one at a time.</returns>
    private static IEnumerable<IObservable<int>> Walk(Signal<int>[] signals, List<int> read)
    {
        for (var i = 0; i < signals.Length; i++)
        {
            read.Add(i);
            yield return signals[i];
        }
    }

    /// <summary>Makes a sequence that throws as soon as it is read.</summary>
    /// <returns>The sequence.</returns>
    private static IEnumerable<IObservable<int>> Failing() =>
        Enumerable.Range(0, 1).Select(static IObservable<int> (_) => throw new InvalidOperationException("The sequence failed."));
}
