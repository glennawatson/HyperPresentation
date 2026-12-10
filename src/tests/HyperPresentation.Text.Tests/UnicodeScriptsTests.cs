// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Checks that scripts are found by their ISO 15924 codes.</summary>
public sealed class UnicodeScriptsTests
{
    /// <summary>Verifies that a script the shaper knows is found by its code in any case, and an unknown code gets the default model and its own tag.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Named_FindsOrMakesTheScript()
    {
        var unknown = UnicodeScripts.Named("Zzzx");

        using (Assert.Multiple())
        {
            await Assert.That(UnicodeScripts.Named("ARAB").Kind).IsEqualTo(ShapingKind.Arabic);
            await Assert.That(unknown.Kind).IsEqualTo(ShapingKind.Default);
            await Assert.That(unknown.Tags).IsEquivalentTo([OtTag.Of("zzzx")]);
        }
    }
}
