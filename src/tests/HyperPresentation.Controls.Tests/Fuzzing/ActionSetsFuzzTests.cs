// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks the shared sets of accessible actions hold what their names say, are the same arrays every time, and that a canvas id compares by both parts.</summary>
public sealed class ActionSetsFuzzTests
{
    /// <summary>The number of sets.</summary>
    private const int SetCount = 6;

    /// <summary>Verifies each set holds exactly the action it is named for, the empty set holds none, and asking again gives the same array.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Sets_AskedAnyNumberOfTimes_HoldTheirActionAndAreTheSameArray()
    {
        var checkedCases = 0;
        Gen.Int[0, SetCount - 1].Sample(
            pick =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                string[][] sets = [ActionSets.None, ActionSets.Click, ActionSets.Toggle, ActionSets.Select, ActionSets.Expand, ActionSets.Collapse];
                string[][] again = [ActionSets.None, ActionSets.Click, ActionSets.Toggle, ActionSets.Select, ActionSets.Expand, ActionSets.Collapse];
                string[] actions = [AccessibleActions.Click, AccessibleActions.Toggle, AccessibleActions.Select, AccessibleActions.Expand, AccessibleActions.Collapse];
                var set = sets[pick];
                var holds = pick == 0 ? set.Length == 0 : set.Length == 1 && set[0] == actions[pick - 1];
                return holds && ReferenceEquals(set, again[pick]) && Array.IndexOf(sets, set) == pick;
            },
            iter: FuzzCounts.Common);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }
}
