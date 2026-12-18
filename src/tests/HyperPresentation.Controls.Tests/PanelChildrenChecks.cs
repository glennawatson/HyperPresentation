// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that a panel keeps its children in the order they were added, whatever is added and removed.</summary>
internal static class PanelChildrenChecks
{
    /// <summary>The most steps in one case.</summary>
    private const int MostSteps = 40;

    /// <summary>The most children a case picks from.</summary>
    private const int MostChildren = 12;

    /// <summary>What a step does to the panel.</summary>
    private enum Change
    {
        /// <summary>Adds a new child at the end.</summary>
        Add = 0,

        /// <summary>Removes a child the panel has.</summary>
        RemoveOwn = 1,

        /// <summary>Removes an element the panel does not have.</summary>
        RemoveStranger = 2,

        /// <summary>Adds a child the panel already has.</summary>
        AddAgain = 3,
    }

    /// <summary>Runs random additions and removals on new panels and compares the children with a plain list after each one.</summary>
    /// <param name="make">Makes an empty panel.</param>
    /// <returns><see langword="true"/> when every case matched the list.</returns>
    internal static bool FollowAList(Func<IPanel> make)
    {
        ArgumentNullException.ThrowIfNull(make);
        var steps = Gen.Select(Gen.Enum<Change>(), Gen.Int[0, MostChildren], static (change, pick) => new Step(change, pick)).Array[0, MostSteps];
        steps.Sample(
            script =>
            {
                using var panel = make();
                var expected = new List<IElement>();
                foreach (var step in script)
                {
                    if (!Apply(panel, expected, step) || !Matches(panel, expected))
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.Iterations);
        return true;
    }

    /// <summary>Does one step to the panel and the list, and checks what the panel answered.</summary>
    /// <param name="panel">The panel.</param>
    /// <param name="expected">The children it should have.</param>
    /// <param name="step">The step.</param>
    /// <returns>Whether the panel answered as it should.</returns>
    private static bool Apply(IPanel panel, List<IElement> expected, Step step)
    {
        switch (step.Change)
        {
            case Change.Add:
            {
                var child = new Label();
                panel.Add(child);
                expected.Add(child);
                return true;
            }

            case Change.RemoveOwn when expected.Count > 0:
            {
                var child = expected[step.Pick % expected.Count];
                var removed = panel.Remove(child);
                _ = expected.Remove(child);
                child.Dispose();
                return removed;
            }

            case Change.RemoveStranger:
            {
                using var stranger = new Label();
                return !panel.Remove(stranger);
            }

            case Change.AddAgain when expected.Count > 0:
            {
                try
                {
                    panel.Add(expected[step.Pick % expected.Count]);
                    return false;
                }
                catch (InvalidOperationException)
                {
                    return true;
                }
            }

            default:
            {
                return true;
            }
        }
    }

    /// <summary>Checks that the panel's children are the list's, in order, each pointing back at the panel.</summary>
    /// <param name="panel">The panel.</param>
    /// <param name="expected">The children it should have.</param>
    /// <returns>Whether they match.</returns>
    private static bool Matches(IPanel panel, List<IElement> expected)
    {
        if (panel.Children.Count != expected.Count)
        {
            return false;
        }

        for (var index = 0; index < expected.Count; index++)
        {
            if (!ReferenceEquals(panel.Children[index], expected[index]) || !ReferenceEquals(expected[index].Parent, panel))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>One random step.</summary>
    /// <param name="Change">What the step does.</param>
    /// <param name="Pick">Picks which child it does it to.</param>
    private sealed record Step(Change Change, int Pick);
}
