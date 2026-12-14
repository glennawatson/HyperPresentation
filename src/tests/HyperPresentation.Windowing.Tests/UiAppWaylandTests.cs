// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.App;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks the app entry point against a Wayland session on the in-process fake compositor, so nothing shows on a desktop.</summary>
[NotInParallel]
public sealed class UiAppWaylandTests
{
    /// <summary>The app id the windows open with.</summary>
    private const string AppId = "hyperpresentation-app-tests";

    /// <summary>The window's width.</summary>
    private const int Width = 320;

    /// <summary>The window's height.</summary>
    private const int Height = 200;

    /// <summary>How long a test waits for the window, in seconds.</summary>
    private const double TimeoutSeconds = 60;

    /// <summary>How often the wait looks again, in milliseconds.</summary>
    private const int PollMilliseconds = 10;

    /// <summary>The name of the Wayland display variable.</summary>
    private const string WaylandDisplay = "WAYLAND_DISPLAY";

    /// <summary>Verifies a tree opens in the session's window, and the window closes when disposed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Open_OpensTheTreeInTheSessionsWindow()
    {
        SkipUnlessLinux();
        using var compositor = new FakeWaylandCompositor(new());
        using var display = new EnvironmentVariableScope(WaylandDisplay, compositor.SocketPath);
        var content = new Column();
        Panels.Add(content, new Label { Text = "Hello" });

        using var window = UiApp.Open(AppId, content, Options(), RenderBackendPreference.Cpu);

        using (Assert.Multiple())
        {
            await Assert.That(window.Host.Content).IsSameReferenceAs(content);
            await Assert.That(window.IsOpen).IsTrue();
        }
    }

    /// <summary>Verifies that running a tree reads the window until the compositor asks it to close.</summary>
    /// <param name="token">Ends the wait.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Run_ReturnsOnceTheWindowIsClosed(CancellationToken token)
    {
        SkipUnlessLinux();
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(token);
        limit.CancelAfter(TimeSpan.FromSeconds(TimeoutSeconds));
        using var compositor = new FakeWaylandCompositor(new());
        using var display = new EnvironmentVariableScope(WaylandDisplay, compositor.SocketPath);
        using var content = new Column();

        // Run blocks the thread it is called on, so it gets one of its own while this one asks the window to close.
        var running = Task.Factory.StartNew(
            static state => UiApp.Run(AppId, (Column)state!, Options()),
            content,
            limit.Token,
            TaskCreationOptions.LongRunning,
            TaskScheduler.Default);
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(PollMilliseconds));
        while (compositor.Count("wl_surface.commit") == 0 && !running.IsCompleted && await timer.WaitForNextTickAsync(limit.Token))
        {
            // The first commit shows the window is mapped and reading events.
        }

        compositor.SendClose();
        await running.WaitAsync(limit.Token);

        await Assert.That(running.IsCompletedSuccessfully).IsTrue();
    }

    /// <summary>Gets the options the test windows open with.</summary>
    /// <returns>The options.</returns>
    private static UiWindowOptions Options() => new("UiApp tests", Width, Height);

    /// <summary>Skips a test where the Wayland window system does not exist.</summary>
    private static void SkipUnlessLinux()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("Wayland only runs on Linux.");
        }
    }
}
