// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Testing;

namespace HyperPresentation.App.Tests;

/// <summary>
/// Shows why the app library's public types are not fuzzed with generated calls: each opens a native window for an element tree and
/// runs it, so a generated call would open real windows on the machine running the tests. The element trees it hosts are fuzzed by
/// the controls' element tests, and the windows by the windowing tests.
/// </summary>
public sealed class NativeApiLedgerTests
{
    /// <summary>Gets the reason each public type is not fuzzed.</summary>
    private static Dictionary<Type, string> Reasons { get; } = new()
    {
        [typeof(UiApp)] = "Opens a native window for an element tree; UiAppTests opens one on Windows runners and checks an empty id is refused and a tree runs.",
    };

    /// <summary>Verifies that every public type has a reason, and every reason a type.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EveryNativeType_HasAReason()
    {
        using (Assert.Multiple())
        {
            await Assert.That(NativeApiLedger.Unlisted(typeof(UiApp).Assembly, Reasons)).IsEmpty();
            await Assert.That(NativeApiLedger.Stale(typeof(UiApp).Assembly, Reasons)).IsEmpty();
        }
    }
}
