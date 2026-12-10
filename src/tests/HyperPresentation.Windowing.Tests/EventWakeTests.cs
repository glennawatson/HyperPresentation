// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Platform.Linux;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Wakes a wait on the display connection from another thread.</summary>
public sealed class EventWakeTests
{
    /// <summary>Verifies that a wake-up after disposal is ignored, and disposal can happen twice.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Signal_AfterDispose_DoesNothing()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("The wake-up descriptor is a Linux eventfd.");
        }

        var wake = new EventWake();
        wake.Dispose();

        await Assert.That(() =>
        {
            wake.Signal();
            wake.Dispose();
        }).ThrowsNothing();
    }
}
