// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks that every public type of the platform and GPU libraries has a reason it is not fuzzed, and every reason a type.</summary>
public sealed class NativeApiLedgerTests
{
    /// <summary>Verifies that every public type of the platform and GPU libraries has a reason, and every reason a type.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EveryNativeType_HasAReason()
    {
        using (Assert.Multiple())
        {
            await Assert.That(NativeLedger.Unlisted).IsEmpty();
            await Assert.That(NativeLedger.Stale).IsEmpty();
        }
    }
}
