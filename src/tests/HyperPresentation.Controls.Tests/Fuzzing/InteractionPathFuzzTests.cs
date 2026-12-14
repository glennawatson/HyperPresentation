// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Binding;
using HyperPresentation.Testing;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks that an interaction reached through a path is answered on the latest interaction the path gives, and only there.</summary>
public sealed class InteractionPathFuzzTests
{
    /// <summary>The most steps in a case.</summary>
    private const int MostSteps = 24;

    /// <summary>The number of interactions a case picks from.</summary>
    private const int Interactions = 3;

    /// <summary>Verifies that only the latest interaction holds the handler through any changes of the path, and none once disposed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Follow_AnswersOnlyTheLatest()
    {
        var cases = 0;
        Gen.Int[-1, Interactions].Array[0, MostSteps].Sample(
            picks =>
            {
                _ = Interlocked.Increment(ref cases);
                return FollowHolds(picks);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>
    /// Verifies that through any moves, with some registrations refused and no path followed, a registration holds the latest
    /// interaction it could register, reports each refusal, and lets go when disposed.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Answer_HoldsTheLatestItCouldRegister()
    {
        var cases = 0;
        Gen.Select(Gen.Int[-1, Interactions].Array[0, MostSteps], Gen.Bool.Array[Interactions + 1]).Sample(
            (picks, refused) =>
            {
                _ = Interlocked.Increment(ref cases);
                CountedInteraction[] all = [new(), new(), new(), new()];
                var failures = new List<Exception>();
                var held = true;
                var registration = new InteractionRegistration<CountedInteraction>(
                    interaction => refused[Array.IndexOf(all, interaction)] ? throw new InvalidOperationException("refused") : interaction.RegisterHandler(),
                    failures.Add);
                var expected = 0;
                foreach (var pick in picks)
                {
                    var next = pick < 0 ? null : all[pick];
                    expected += next is not null && !ReferenceEquals(next, registration.Current) && refused[pick] ? 1 : 0;
                    registration.Answer(next);
                    held &= ReferenceEquals(registration.Current, next is null || refused[pick] ? null : next);
                }

                registration.Dispose();
                return held && failures.Count == expected && registration.Current is null;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a registration that throws goes to the error handler and leaves no interaction answered.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Follow_ReportsAFailedRegistration()
    {
        var failures = new List<Exception>();
        using var interactions = new Signal<CountedInteraction?>();
        using var registration = InteractionPaths.Follow(interactions, static _ => throw new InvalidOperationException("refused"), failures.Add);

        interactions.OnNext(new());

        await Assert.That(failures).Count().IsEqualTo(1);
        await Assert.That(registration.Current).IsNull();
    }

    /// <summary>Verifies that the helpers refuse missing arguments.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Follow_RefusesMissingArguments()
    {
        using var interactions = new Signal<CountedInteraction?>();
        Func<CountedInteraction, IDisposable> register = static interaction => interaction.RegisterHandler();
        Action<Exception> ignore = static _ => { };

        await Assert.That(() => InteractionPaths.Follow(null!, register, ignore)).Throws<ArgumentNullException>();
        await Assert.That(() => InteractionPaths.Follow(interactions, null!, ignore)).Throws<ArgumentNullException>();
        await Assert.That(() => InteractionPaths.Follow(interactions, register, null!)).Throws<ArgumentNullException>();
        await Assert.That(() => new InteractionRegistration<CountedInteraction>(null!, ignore)).Throws<ArgumentNullException>();
        await Assert.That(() => new InteractionRegistration<CountedInteraction>(register, null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Runs one case: the path gives the picked interaction, or none for a negative pick, at each step.</summary>
    /// <param name="picks">The interaction each step gives.</param>
    /// <returns>Whether only the latest interaction held the handler at every step, and none once disposed.</returns>
    private static bool FollowHolds(int[] picks)
    {
        CountedInteraction[] all = [new(), new(), new(), new()];
        var failures = new List<Exception>();
        using var interactions = new Signal<CountedInteraction?>();
        var registration = InteractionPaths.Follow(interactions, static interaction => interaction.RegisterHandler(), failures.Add);
        foreach (var pick in picks)
        {
            var current = pick < 0 ? null : all[pick];
            interactions.OnNext(current);
            if (!ReferenceEquals(registration.Current, current) || !OnlyAnswered(all, current))
            {
                return false;
            }
        }

        registration.Dispose();
        return failures.Count == 0 && OnlyAnswered(all, null);
    }

    /// <summary>Gets whether only one interaction holds a handler.</summary>
    /// <param name="all">Every interaction.</param>
    /// <param name="current">The one that should, or <see langword="null"/> for none.</param>
    /// <returns><see langword="true"/> when exactly that one holds one handler.</returns>
    private static bool OnlyAnswered(CountedInteraction[] all, CountedInteraction? current)
    {
        foreach (var interaction in all)
        {
            if (interaction.Handlers != (ReferenceEquals(interaction, current) ? 1 : 0))
            {
                return false;
            }
        }

        return true;
    }
}
