// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Accessibility;

namespace HyperPresentation.Core.Tests.Accessibility;

/// <summary>Checks the names of the actions an element lists for a platform bridge.</summary>
public sealed class AccessibleActionsTests
{
    /// <summary>Verifies that each action has the name the bridges map to their own patterns.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Names_AreTheOnesTheBridgesMap()
    {
        using (Assert.Multiple())
        {
            await Assert.That(AccessibleActions.Click).IsEqualTo("click");
            await Assert.That(AccessibleActions.Toggle).IsEqualTo("toggle");
            await Assert.That(AccessibleActions.Expand).IsEqualTo("expand");
            await Assert.That(AccessibleActions.Collapse).IsEqualTo("collapse");
            await Assert.That(AccessibleActions.Select).IsEqualTo("select");
        }
    }

    /// <summary>Verifies that no two actions share a name, so a bridge never mistakes one for another.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Names_AreAllDifferent()
    {
        string[] names =
        [
            AccessibleActions.Click,
            AccessibleActions.Toggle,
            AccessibleActions.Expand,
            AccessibleActions.Collapse,
            AccessibleActions.Select,
        ];

        await Assert.That(names.Distinct(StringComparer.Ordinal).Count()).IsEqualTo(names.Length);
    }
}
