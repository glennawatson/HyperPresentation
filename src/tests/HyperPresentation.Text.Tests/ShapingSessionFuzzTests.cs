// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Runs any order of renting and returning sessions next to a plain model of the one spare place, and checks no session is ever held twice.</summary>
public sealed class ShapingSessionFuzzTests
{
    /// <summary>The most steps in a sequence.</summary>
    private const int MostSteps = 20;

    /// <summary>The glyphs that make a buffer too large to keep: more than a session keeps.</summary>
    private const int TooManyToKeep = 5000;

    /// <summary>The kinds of step.</summary>
    private enum StepKind
    {
        /// <summary>Rents a session.</summary>
        Rent = 0,

        /// <summary>Returns a session whose buffer is small.</summary>
        ReturnSmall = 1,

        /// <summary>Returns a session whose buffer has grown too large to keep.</summary>
        ReturnLarge = 2,
    }

    /// <summary>Verifies the spare place always holds what the model says, a rented session is never one already held, and a large buffer is let go instead of kept.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySequenceOfRentsAndReturns_FollowsTheModelOfTheSparePlace()
    {
        var cases = new CaseCount();
        Gen.Enum<StepKind>().Array[1, MostSteps].Sample(
            steps =>
            {
                _ = cases.Add();
                ShapingSession? spare = null;
                var held = new List<ShapingSession>();
                foreach (var step in steps)
                {
                    if (!Follows(step, ref spare, held))
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies the substitution engine of a session is the same object every time with the settings of the latest call, and the positioning engine is another.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task TheEngines_AreReusedWithTheLatestSettings()
    {
        var cases = new CaseCount();
        var layout = new OtLayoutTable(ReadOnlyMemory<byte>.Empty);
        Gen.Select(Gen.Bool, Gen.Bool).Sample(
            (first, second) =>
            {
                _ = cases.Add();
                var session = new ShapingSession();
                var substitution = session.Substitute(layout, LayoutHarness.NoDefinitions, first);
                var again = session.Substitute(layout, LayoutHarness.NoDefinitions, second);
                var positioning = session.Position(layout, LayoutHarness.NoDefinitions, first);
                return ReferenceEquals(substitution, again) && again.RightToLeft == second && !again.IsPositioning
                    && !ReferenceEquals(positioning, again) && positioning.IsPositioning && positioning.RightToLeft == first
                    && ReferenceEquals(substitution.Buffer, session.Buffer) && ReferenceEquals(positioning.Buffer, session.Buffer);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Does one step to the sessions and the model, and says whether they agree.</summary>
    /// <param name="step">The step.</param>
    /// <param name="spare">The spare place.</param>
    /// <param name="held">The sessions that are rented out.</param>
    /// <returns><see langword="true"/> when the sessions followed the model.</returns>
    private static bool Follows(StepKind step, ref ShapingSession? spare, List<ShapingSession> held) =>
        step == StepKind.Rent ? Rents(ref spare, held) : held.Count == 0 || Returns(step == StepKind.ReturnLarge, ref spare, held);

    /// <summary>Rents a session: it is the spare when there was one, and otherwise a new one that is not already held.</summary>
    /// <param name="spare">The spare place.</param>
    /// <param name="held">The sessions that are rented out.</param>
    /// <returns><see langword="true"/> when the rental followed the model.</returns>
    private static bool Rents(ref ShapingSession? spare, List<ShapingSession> held)
    {
        var expectedSpare = spare;
        var rented = ShapingSession.Rent(ref spare);
        var fresh = expectedSpare is null && !held.Contains(rented);
        held.Add(rented);
        return spare is null && (fresh || ReferenceEquals(rented, expectedSpare));
    }

    /// <summary>Returns the first held session: it becomes the spare when the place is free and its buffer is small, and otherwise its buffer is let go.</summary>
    /// <param name="large">Whether the buffer is grown past what a session keeps first.</param>
    /// <param name="spare">The spare place.</param>
    /// <param name="held">The sessions that are rented out.</param>
    /// <returns><see langword="true"/> when the return followed the model.</returns>
    private static bool Returns(bool large, ref ShapingSession? spare, List<ShapingSession> held)
    {
        var session = held[0];
        held.RemoveAt(0);
        for (var i = 0; large && i < TooManyToKeep; i++)
        {
            session.Buffer.Add(new(i, i, i));
        }

        var before = spare;
        session.Return(ref spare);
        return !large && before is null ? ReferenceEquals(spare, session) : ReferenceEquals(spare, before) && session.Buffer.Capacity == 0;
    }
}
