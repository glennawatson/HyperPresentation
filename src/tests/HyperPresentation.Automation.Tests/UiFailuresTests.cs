// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Automation.Tests;

/// <summary>Checks which failures a page hands to its test.</summary>
public sealed class UiFailuresTests
{
    /// <summary>Verifies that an ordinary failure is handed to the test, and that running out of memory is not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IsReportable_LeavesOutRunningOutOfMemory()
    {
        await Assert.That(UiFailures.IsReportable(new FormatException())).IsTrue();
        await Assert.That(UiFailures.IsReportable(new InvalidOperationException())).IsTrue();
        await Assert.That(UiFailures.IsReportable(new InsufficientMemoryException())).IsFalse();
    }
}
