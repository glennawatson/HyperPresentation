// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Platform.MacOS.Tests;

/// <summary>Checks that every public type of the macOS libraries has a reason it is not fuzzed, and every reason a type.</summary>
public sealed class NativeApiLedgerTests
{
    /// <summary>Every public type of each macOS library has a reason, and no reason names a type that is gone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EveryPublicTypeHasAReason()
    {
        using (Assert.Multiple())
        {
            await Assert.That(MacLedger.Unlisted).IsEmpty();
            await Assert.That(MacLedger.Stale).IsEmpty();
        }
    }
}
