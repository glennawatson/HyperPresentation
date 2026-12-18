// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Testing;

namespace HyperPresentation.Core.Tests.Accessibility;

/// <summary>Checks that the action names are distinct words a node can list and a tree can be asked to do.</summary>
public sealed class AccessibleActionsFuzzTests
{
    /// <summary>The most names a node lists in a fuzzer.</summary>
    private const int MostChosen = 10;

    /// <summary>Gets the names the class gives.</summary>
    private static string[] Names { get; } = [AccessibleActions.Click, AccessibleActions.Toggle, AccessibleActions.Expand, AccessibleActions.Collapse, AccessibleActions.Select];

    /// <summary>Fuzzes the names: each is a distinct, non-empty word of lower case letters, which a node lists unchanged and in order.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyChosenNames_AreDistinctWordsAndAreKeptInOrderByANode() =>
        Gen.OneOf(Names).Array[0, MostChosen].Sample(
            static chosen =>
            {
                if (Names.Distinct().Count() != Names.Length || Array.Exists(Names, static name => name.Length == 0 || name.AsSpan().IndexOfAnyExceptInRange('a', 'z') >= 0))
                {
                    throw new InvalidOperationException("An action name is empty, has a character that is not a lower case letter, or is the name of another action.");
                }

                var node = new AccessibleNode(1, -1, AccessibleRole.Button, string.Empty, string.Empty, AccessibleStates.Enabled, default, [], 0, 0, 0, string.Empty, chosen, null, 0);
                if (!node.Actions.AsSpan().SequenceEqual(chosen))
                {
                    throw new InvalidOperationException("A node changed the actions it was given.");
                }
            },
            iter: FuzzCounts.Iterations);
}
