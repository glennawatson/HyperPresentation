// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Sheets;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks that a signal stopped by a token passes on exactly the values before the cancel, then says it was cancelled.</summary>
public sealed class CancellationExtensionsFuzzTests
{
    /// <summary>The most values a signal gives.</summary>
    private const int MostValues = 12;

    /// <summary>How a source signal ends after its values.</summary>
    private enum SourceEnd
    {
        /// <summary>It does not end.</summary>
        None = 0,

        /// <summary>It finishes.</summary>
        Completes = 1,

        /// <summary>It fails.</summary>
        Fails = 2,
    }

    /// <summary>
    /// Verifies against a model that the values before the cancel pass, and then the signal fails with a cancellation for that
    /// token; with no cancel, or a cancel after the source ended, the source's values and its own end pass unchanged.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task ThrowWhenCancelled_MatchesAModel()
    {
        var checkedCases = 0;
        var cases = from values in Gen.Int.Array[0, MostValues]
                    from cancelAt in Gen.Frequency((FuzzCounts.Common, Gen.Int[0, values.Length + 1]), (FuzzCounts.Rare, Gen.Const(-1)))
                    from end in Gen.Enum<SourceEnd>()
                    select (values, cancelAt, end);
        cases.Sample(
            (values, cancelAt, end) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var cancellation = new CancellationTokenSource();
                var source = new Signal<int>();
                var failure = new InvalidOperationException("The source failed.");
                var seen = new List<int>();
                Exception? error = null;
                var completed = false;
                using var watch = source.ThrowWhenCancelled(cancellation.Token).SubscribeSafe(seen.Add, caught => error = caught, () => completed = true);

                for (var index = 0; index < values.Length; index++)
                {
                    if (index == cancelAt)
                    {
                        cancellation.Cancel();
                    }

                    source.OnNext(values[index]);
                }

                if (cancelAt == values.Length)
                {
                    cancellation.Cancel();
                }

                End(source, end, failure);
                if (cancelAt == values.Length + 1)
                {
                    cancellation.Cancel();
                }

                // A cancel after the last value stops the signal first unless the source ended before it.
                var cancelledFirst = (cancelAt >= 0 && cancelAt <= values.Length) || (cancelAt == values.Length + 1 && end == SourceEnd.None);
                return cancelledFirst
                    ? seen.SequenceEqual(values.Take(cancelAt)) && !completed && error is OperationCanceledException cancelled && cancelled.CancellationToken == cancellation.Token
                    : seen.SequenceEqual(values) && end switch
                    {
                        SourceEnd.Completes => completed && error is null,
                        SourceEnd.Fails => !completed && ReferenceEquals(error, failure),
                        _ => !completed && error is null,
                    };
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a missing signal is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ThrowWhenCancelled_RefusesAMissingSignal() =>
        await Assert.That(static () => ((IObservable<int>)null!).ThrowWhenCancelled(CancellationToken.None)).Throws<ArgumentNullException>();

    /// <summary>Ends a source signal.</summary>
    /// <param name="source">The signal.</param>
    /// <param name="end">How it ends.</param>
    /// <param name="failure">The error it fails with.</param>
    private static void End(Signal<int> source, SourceEnd end, Exception failure)
    {
        if (end == SourceEnd.Completes)
        {
            source.OnCompleted();
        }
        else if (end == SourceEnd.Fails)
        {
            source.OnError(failure);
        }
    }
}
