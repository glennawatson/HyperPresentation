// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Platform;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;
using Microsoft.Extensions.Logging.Abstractions;

namespace HyperPresentation.Automation.Linux.Tests;

/// <summary>
/// Checks that a page drives a real Linux window. The tests open a window, so they run only in the headless session that
/// <c>src/tools/RunHeadlessTests.cs</c> starts and are skipped on a person's desktop. No fuzz test: the fuzz tests of the page and
/// of the driven window sit in the shared project, and a real window opened thousands of times would test the compositor.
/// </summary>
public sealed class UiPageTests
{
    /// <summary>The variable the headless session sets.</summary>
    private const string HeadlessVariable = "HYPERPRESENTATION_HEADLESS_WAYLAND";

    /// <summary>The application the window is opened for.</summary>
    private const string ApplicationId = "org.hyperpresentation.AutomationTests";

    /// <summary>Verifies that a page on a real window fills a field, clicks, chooses from a list, reads the result and takes a picture.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LaunchOnDesktopAsync_DrivesARealWindow(CancellationToken cancellationToken)
    {
        if (Environment.GetEnvironmentVariable(HeadlessVariable) != "1")
        {
            Skip.Test("A real window is opened only in the headless session of src/tools/RunHeadlessTests.cs.");
        }

        await RealWindowPageChecks.DriveAsync(static () => PlatformHost.OpenWindow(ApplicationId, RenderBackendPreference.Cpu, NullLogger.Instance), cancellationToken);
    }
}
