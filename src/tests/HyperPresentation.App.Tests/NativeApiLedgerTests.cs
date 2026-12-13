// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.App.Tests;

/// <summary>Checks that every public type of the app library has a reason it is not fuzzed, and every reason a type.</summary>
public sealed class NativeApiLedgerTests
{
    /// <summary>Verifies that every public type has a reason, and every reason a type.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EveryNativeType_HasAReason()
    {
        using (Assert.Multiple())
        {
            await Assert.That(AppLedger.Unlisted).IsEmpty();
            await Assert.That(AppLedger.Stale).IsEmpty();
        }
    }
}
