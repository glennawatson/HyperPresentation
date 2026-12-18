// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

extern alias BuildTask;

using TaskUnderTest = BuildTask::HyperPresentation.Icons.BakeAppIconTask;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks which failures of an icon's bake the task logs.</summary>
public sealed class ReportedProblemTests
{
    /// <summary>Verifies a codec's failure is logged and the build's own stopping is not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IsReported_LeavesTheBuildsStoppingAlone()
    {
        await Assert.That(TaskUnderTest.IsReported(new InvalidDataException())).IsTrue();
        await Assert.That(TaskUnderTest.IsReported(new OperationCanceledException())).IsFalse();
        await Assert.That(TaskUnderTest.IsReported(new InsufficientMemoryException())).IsFalse();
    }
}
