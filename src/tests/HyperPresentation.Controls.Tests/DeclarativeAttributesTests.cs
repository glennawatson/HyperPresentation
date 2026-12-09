// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Declarative;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the attributes the layout generator reads and writes.</summary>
public sealed class DeclarativeAttributesTests
{
    /// <summary>Verifies that a generated view names the layout it was built from.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GeneratedView_KeepsTheLayout() =>
        await Assert.That(new GeneratedViewAttribute("Settings.ui.json").Layout).IsEqualTo("Settings.ui.json");

    /// <summary>Verifies that a property names the signal that reports a user's changes to it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UserChanges_KeepsTheSignal() =>
        await Assert.That(new UserChangesAttribute("TextChanged").Signal).IsEqualTo("TextChanged");
}
