// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using CsCheck;
using HyperPresentation.App.Lifecycle;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.App.Tests;

/// <summary>Checks the signal of the system asking the app to end.</summary>
public sealed class TerminationTests
{
    /// <summary>The most requests of one run.</summary>
    private const int MostRequests = 16;

    /// <summary>Verifies a request reaches subscribers, who may refuse it, and disposing completes the signal.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Ask_IsToldToSubscribers()
    {
        var completed = false;
        var termination = new Termination();
        using var watching = termination.Requested.SubscribeSafe(static request => request.Cancel = true, static _ => { }, () => completed = true);

        var request = termination.Ask();
        termination.Dispose();

        await Assert.That(request.Cancel).IsTrue();
        await Assert.That(completed).IsTrue();
    }

    /// <summary>Verifies a system's signal keeps the process only when a subscriber refuses the request.</summary>
    /// <param name="refuse">Whether the subscriber refuses.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [MatrixDataSource]
    public async Task Handle_PassesTheAnswerToTheSystem([Matrix(false, true)] bool refuse)
    {
        using var termination = new Termination();
        using var watching = termination.Requested.SubscribeSafe(request => request.Cancel = refuse);
        var context = new PosixSignalContext(PosixSignal.SIGTERM);

        termination.Handle(context);

        await Assert.That(context.Cancel).IsEqualTo(refuse);
        await Assert.That(() => termination.Handle(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Fuzzes requests from the app and the system: each is told once, and refused when any subscriber refuses it.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyRequests_AreToldAndAnswered() =>
        Gen.Select(Gen.Bool, Gen.Bool).Array[0, MostRequests].Sample(
            static requests =>
            {
                using var termination = new Termination();
                var refuse = false;
                var told = 0;
                using var counting = termination.Requested.SubscribeSafe(_ => told++);
                using var answering = termination.Requested.SubscribeSafe(request => request.Cancel |= refuse);
                foreach (var (fromSystem, refused) in requests)
                {
                    refuse = refused;
                    bool kept;
                    if (fromSystem)
                    {
                        var context = new PosixSignalContext(PosixSignal.SIGHUP);
                        termination.Handle(context);
                        kept = context.Cancel;
                    }
                    else
                    {
                        kept = termination.Ask().Cancel;
                    }

                    if (kept != refused)
                    {
                        return false;
                    }
                }

                return told == requests.Length;
            },
            iter: FuzzCounts.CostlyIterations);
}
