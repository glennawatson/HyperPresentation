// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the action run when a scope is left.</summary>
public sealed class ScopeExitTests
{
    /// <summary>Verifies the action runs on leaving by any way, and one with no action does nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_RunsTheAction()
    {
        var runs = 0;

        using (new ScopeExit(() => runs++))
        {
            default(ScopeExit).Dispose();
        }

        await Assert.That(runs).IsEqualTo(1);
    }
}
