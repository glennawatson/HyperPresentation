// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks that a failing step disposes what it was given and passes its exception on, and that a succeeding one leaves it alone.</summary>
public sealed class DisposeOnFailureTests
{
    /// <summary>
    /// Verifies that for any value and any step that may fail, Make returns what the step made and leaves the object, or disposes it once
    /// and throws the step's own exception, whichever overload makes it.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Make_AnyStep_DisposesOnlyWhenItThrows()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int, Gen.Bool, Gen.Bool).Sample(
            (value, fails, withState) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var owned = new CountingDisposable();
                var failure = new InvalidOperationException("The step failed.");
                Func<CountingDisposable, int, int> step = (_, given) => fails ? throw failure : given;
                try
                {
                    var made = withState ? DisposeOnFailure.Make(owned, value, step) : DisposeOnFailure.Make(owned, disposable => step(disposable, value));
                    return !fails && made == value && owned.Disposals == 0;
                }
                catch (InvalidOperationException ex)
                {
                    return fails && ReferenceEquals(ex, failure) && owned.Disposals == 1;
                }
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that Run runs the step once on the object and returns it, and disposes the object only when the step throws.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Run_AnyStep_DisposesOnlyWhenItThrows()
    {
        var checkedCases = 0;
        Gen.Bool.Sample(
            fails =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var owned = new CountingDisposable();
                var runs = 0;
                try
                {
                    var returned = DisposeOnFailure.Run(
                        owned,
                        given =>
                        {
                            runs += ReferenceEquals(given, owned) ? 1 : 0;
                            if (fails)
                            {
                                throw new InvalidOperationException("The step failed.");
                            }
                        });
                    return !fails && ReferenceEquals(returned, owned) && runs == 1 && owned.Disposals == 0;
                }
                catch (InvalidOperationException)
                {
                    return fails && runs == 1 && owned.Disposals == 1;
                }
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a missing object or step is refused before anything runs.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MissingArguments_AreRefused()
    {
        var owned = new CountingDisposable();

        Func<CountingDisposable, int>? noStep = null;
        Func<CountingDisposable, int, int>? noStateStep = null;
        Action<CountingDisposable>? noAction = null;
        CountingDisposable? nothing = null;

        await Assert.That(() => DisposeOnFailure.Make(owned, noStep!)).Throws<ArgumentNullException>();
        await Assert.That(() => DisposeOnFailure.Make(owned, 0, noStateStep!)).Throws<ArgumentNullException>();
        await Assert.That(() => DisposeOnFailure.Make(nothing!, 0, static (_, value) => value)).Throws<ArgumentNullException>();
        await Assert.That(() => DisposeOnFailure.Run(owned, noAction!)).Throws<ArgumentNullException>();
        await Assert.That(owned.Disposals).IsEqualTo(0);
    }

    /// <summary>Counts how many times it is disposed.</summary>
    private sealed class CountingDisposable : IDisposable
    {
        /// <summary>Gets how many times the object was disposed.</summary>
        public int Disposals { get; private set; }

        /// <inheritdoc/>
        public void Dispose() => Disposals++;
    }
}
