// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Binding;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>
/// Follows one property of a source that says when its properties change, through generated changes, announcements, failures and
/// disposals, and checks what the observer sees against a model.
/// </summary>
public sealed class PropertyObservableFuzzTests
{
    /// <summary>The name of the property that is followed.</summary>
    private const string Followed = "Followed";

    /// <summary>The name of the other property.</summary>
    private const string Other = "Other";

    /// <summary>The kinds of step.</summary>
    private const int StepKinds = 6;

    /// <summary>The most steps in a case.</summary>
    private const int MostSteps = 24;

    /// <summary>The step that changes the followed property and says so.</summary>
    private const int ChangeFollowed = 0;

    /// <summary>The step that changes the other property and says so.</summary>
    private const int ChangeOther = 1;

    /// <summary>The step that announces a change of every property, with null or an empty name.</summary>
    private const int AnnounceAll = 2;

    /// <summary>The step that announces a change of a name that matches no property.</summary>
    private const int AnnounceUnknown = 3;

    /// <summary>The step that makes reading fail from now on.</summary>
    private const int BreakReading = 4;

    /// <summary>Gets steps for a followed source.</summary>
    private static Gen<int[]> Steps => Gen.Int[0, StepKinds - 1].Array[0, MostSteps];

    /// <summary>Verifies the observer first sees the value as it is, then each value after an announcement that covers the property, nothing after a failure or the end.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyChanges_ReachTheObserverAsTheModelSays()
    {
        var checkedCases = 0;
        Gen.Select(Steps, Gen.Bool, Gen.Int[0, MostSteps]).Sample(
            (steps, notifying, endAt) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return notifying ? FollowsNotifyingSource(steps, endAt) : FollowsPlainSource(steps);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies a followed source needs a source, a name and a reader, an observer is needed to subscribe, and the source and name are given back.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyArguments_AreCheckedAndGivenBack()
    {
        var checkedCases = 0;
        Gen.Select(FuzzValues.Text, Gen.Bool, Gen.Bool).Sample(
            (name, hasSource, hasReader) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var source = new NotifyingBox();
                var observable = Make(hasSource ? source : null!, name!, hasReader ? static box => box.Value : null!);
                if (observable is null)
                {
                    return !hasSource || string.IsNullOrEmpty(name) || !hasReader;
                }

                var refusedObserver = false;
                try
                {
                    _ = observable.Subscribe(null!);
                }
                catch (ArgumentNullException)
                {
                    refusedObserver = true;
                }

                return hasSource && !string.IsNullOrEmpty(name) && hasReader && ReferenceEquals(observable.Source, source) && observable.PropertyName == name && refusedObserver;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Tries to make a followed property, and gives nothing when an argument was refused.</summary>
    /// <param name="source">The source.</param>
    /// <param name="name">The name.</param>
    /// <param name="read">The reader.</param>
    /// <returns>The followed property, or <see langword="null"/> when it was refused.</returns>
    private static PropertyObservable<NotifyingBox, int>? Make(NotifyingBox source, string name, Func<NotifyingBox, int> read)
    {
        try
        {
            return new(source, name, read);
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    /// <summary>Runs steps against a source that announces its changes, ending the subscription part way.</summary>
    /// <param name="steps">The steps.</param>
    /// <param name="endAt">The step after which the subscription is disposed.</param>
    /// <returns><see langword="true"/> when the observer saw what the model says.</returns>
    private static bool FollowsNotifyingSource(int[] steps, int endAt)
    {
        var box = new NotifyingBox();
        var seen = new List<int>();
        var failures = new List<Exception>();
        var observer = new Observing(seen.Add, failures.Add);
        var expected = new List<int>();
        var failed = false;
        var ended = false;
        var subscription = new PropertyObservable<NotifyingBox, int>(box, Followed, ReadOrThrow).Subscribe(observer);
        expected.Add(box.Value);
        for (var at = 0; at < steps.Length; at++)
        {
            if (at == endAt)
            {
                subscription.Dispose();
                ended = true;
            }

            var covered = Apply(box, steps[at]);
            if (covered && !ended && !failed)
            {
                if (box.Broken)
                {
                    failed = true;
                }
                else
                {
                    expected.Add(box.Value);
                }
            }
        }

        subscription.Dispose();
        return seen.SequenceEqual(expected) && failures.Count == (failed ? 1 : 0);
    }

    /// <summary>Runs steps against a source that never announces anything, so only the first value is seen.</summary>
    /// <param name="steps">The steps.</param>
    /// <returns><see langword="true"/> when the observer saw the first value only.</returns>
    private static bool FollowsPlainSource(int[] steps)
    {
        var plain = new PlainBox();
        var seen = new List<int>();
        var subscription = new PropertyObservable<PlainBox, int>(plain, Followed, static box => box.Value).Subscribe(new Observing(seen.Add, static _ => { }));
        foreach (var step in steps)
        {
            plain.Value = step;
        }

        subscription.Dispose();
        return seen.Count == 1 && seen[0] == 0;
    }

    /// <summary>Applies a step to the source.</summary>
    /// <param name="box">The source.</param>
    /// <param name="step">The step.</param>
    /// <returns><see langword="true"/> when the step announced a change that covers the followed property.</returns>
    private static bool Apply(NotifyingBox box, int step)
    {
        switch (step)
        {
            case ChangeFollowed:
            {
                box.Value++;
                box.Announce(Followed);
                return true;
            }

            case ChangeOther:
            {
                box.Announce(Other);
                return false;
            }

            case AnnounceAll:
            {
                box.Value++;
                box.Announce(box.Value > 0 ? null : string.Empty);
                return true;
            }

            case AnnounceUnknown:
            {
                box.Announce($"{Followed}{Other}");
                return false;
            }

            case BreakReading:
            {
                box.Broken = true;
                return false;
            }

            default:
            {
                box.Announce(Followed.ToUpperInvariant());
                return false;
            }
        }
    }

    /// <summary>Reads the followed value, failing when the source is broken.</summary>
    /// <param name="box">The source.</param>
    /// <returns>The value.</returns>
    /// <exception cref="InvalidOperationException">The source is broken.</exception>
    private static int ReadOrThrow(NotifyingBox box) => box.Broken ? throw new InvalidOperationException("Broken") : box.Value;

    /// <summary>An observer that hands each value and failure to the actions it was given.</summary>
    /// <param name="onNext">Takes each value.</param>
    /// <param name="onError">Takes each failure.</param>
    private sealed class Observing(Action<int> onNext, Action<Exception> onError) : IObserver<int>
    {
        /// <inheritdoc/>
        public void OnNext(int value) => onNext(value);

        /// <inheritdoc/>
        public void OnError(Exception error) => onError(error);

        /// <inheritdoc/>
        public void OnCompleted()
        {
        }
    }

    /// <summary>A source that announces its changes.</summary>
    private sealed class NotifyingBox : System.ComponentModel.INotifyPropertyChanged
    {
        /// <inheritdoc/>
        public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the followed value.</summary>
        public int Value { get; set; }

        /// <summary>Gets or sets a value indicating whether reading fails.</summary>
        public bool Broken { get; set; }

        /// <summary>Announces a change.</summary>
        /// <param name="name">The property name.</param>
        public void Announce(string? name) => PropertyChanged?.Invoke(this, new(name));
    }

    /// <summary>A source that never announces anything.</summary>
    private sealed class PlainBox
    {
        /// <summary>Gets or sets the followed value.</summary>
        public int Value { get; set; }
    }
}
