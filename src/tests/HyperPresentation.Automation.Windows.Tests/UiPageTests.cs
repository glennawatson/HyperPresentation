// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Platform;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;
using Microsoft.Extensions.Logging.Abstractions;

namespace HyperPresentation.Automation.Windows.Tests;

/// <summary>
/// Checks that a page drives a real Windows window. No fuzz test: the fuzz tests of the page and of the driven window sit in the
/// shared project, and a real window opened thousands of times would test the desktop.
/// </summary>
public sealed class UiPageTests
{
    /// <summary>The application the window is opened for.</summary>
    private const string ApplicationId = "org.hyperpresentation.AutomationTests";

    /// <summary>Verifies that a page on a real window fills a field, clicks, chooses from a list, reads the result and takes a picture.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LaunchOnDesktopAsync_DrivesARealWindow(CancellationToken cancellationToken)
    {
        // Windows paints no window of a session with no desktop, such as one over SSH, so the window would never come to rest.
        if (!Environment.UserInteractive)
        {
            Skip.Test("This session has no desktop, so Windows paints no window in it.");
        }

        await RealWindowPageChecks.DriveAsync(static () => PlatformHost.OpenWindow(ApplicationId, RenderBackendPreference.Cpu, NullLogger.Instance), cancellationToken);
    }
}
