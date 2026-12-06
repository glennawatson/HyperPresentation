// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Diagnostics;

namespace HyperPresentation.Core.Tests;

/// <summary>Checks that the failures nobody else hears about can be logged without raising another.</summary>
public sealed class UiLogTests
{
    /// <summary>Verifies that each way to log completes without throwing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Logging_NeverThrows()
    {
        var failure = new InvalidOperationException("A test failure.");

        UiLog.Error(failure);
        UiLog.Error(failure, "With words.");
        UiLog.Warning(failure, "A warning.");
        UiLog.Warning(null, "A warning with no failure.");

        await Assert.That(failure.Message).IsEqualTo("A test failure.");
    }
}
