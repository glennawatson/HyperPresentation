// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.App;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Platform;

using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks the app entry point against a Wayland session on the in-process fake compositor, so nothing shows on a desktop.</summary>
public sealed class UiAppWaylandTests
{
    /// <summary>The app id the windows open with.</summary>
    private const string AppId = "hyperpresentation-app-tests";

    /// <summary>The window's width.</summary>
    private const int Width = 320;

    /// <summary>The window's height.</summary>
    private const int Height = 200;

    /// <summary>The longest generated app id and title.</summary>
    private const int LongestName = 24;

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
        using var compositor = new FakeWaylandCompositor(new());
        using var display = new EnvironmentVariableScope(WaylandDisplay, compositor.SocketPath);
        var content = new Column();
        Panels.Add(content, new Label { Text = "Hello" });

        var options = Options();
        using var window = UiApp.Attach(PlatformHost.OpenWindow(AppId, RenderBackendPreference.Cpu, options.Logger), content, options);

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
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(token);
        limit.CancelAfter(TimeSpan.FromSeconds(TimeoutSeconds));
        using var compositor = new FakeWaylandCompositor(new());
        using var display = new EnvironmentVariableScope(WaylandDisplay, compositor.SocketPath);
        using var content = new Column();

        // Run blocks the thread it is called on, so it gets one of its own while this one asks the window to close.
        var running = Task.Factory.StartNew(
            static state => Run(AppId, (Column)state!, Options()),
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

    /// <summary>Verifies that running a tree returns when the user closes the window before it has finished opening.</summary>
    /// <param name="token">Ends the wait.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Run_ReturnsWhenTheWindowIsClosedWhileItOpens(CancellationToken token)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(token);
        limit.CancelAfter(TimeSpan.FromSeconds(TimeoutSeconds));
        using var compositor = new FakeWaylandCompositor(new() { ClosesWhileOpening = true });
        using var display = new EnvironmentVariableScope(WaylandDisplay, compositor.SocketPath);
        using var content = new Column();

        var running = Task.Factory.StartNew(
            static state => Run(AppId, (Column)state!, Options()),
            content,
            limit.Token,
            TaskCreationOptions.LongRunning,
            TaskScheduler.Default);
        await running.WaitAsync(limit.Token);

        await Assert.That(running.IsCompletedSuccessfully).IsTrue();
    }

    /// <summary>Verifies that any app id, size and title open a window in the session under that id, whether it is run or only opened.</summary>
    /// <param name="token">Ends the waits.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyAppIdAndSize_OpenAWindowUnderThatId(CancellationToken token)
    {
        var checkedCases = 0;
        var name = Gen.String[Gen.Char.AlphaNumeric, 1, LongestName];
        var side = Gen.Int[1, Width];

        // Each case changes an environment variable of the process, so they run one at a time.
        await Gen.Select(name, name, side, side, Gen.Bool).SampleAsync(
            async (applicationId, title, width, height, run) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var limit = CancellationTokenSource.CreateLinkedTokenSource(token);
                limit.CancelAfter(TimeSpan.FromSeconds(TimeoutSeconds));
                using var compositor = new FakeWaylandCompositor(new());
                using var display = new EnvironmentVariableScope(WaylandDisplay, compositor.SocketPath);
                using var content = new Column();
                var options = new UiWindowOptions(title, width, height);
                if (run)
                {
                    await RunAndCloseAsync(compositor, applicationId, content, options, limit.Token);
                }
                else
                {
                    using var window = PlatformHost.OpenWindow(applicationId, RenderBackendPreference.Cpu, options.Logger);
                    using var attached = UiApp.Attach(window, content, options);
                }

                return compositor.Last("xdg_toplevel.set_app_id")?.Text == applicationId;
            },
            iter: FuzzCounts.Common,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Common);
    }

    /// <summary>Runs a tree in the session's window and asks it to close once it shows.</summary>
    /// <param name="compositor">The session.</param>
    /// <param name="applicationId">The app id.</param>
    /// <param name="content">The tree.</param>
    /// <param name="options">The window.</param>
    /// <param name="token">Ends the wait.</param>
    /// <returns>A task that completes once the window has closed.</returns>
    private static async Task RunAndCloseAsync(
        FakeWaylandCompositor compositor,
        string applicationId,
        Column content,
        UiWindowOptions options,
        CancellationToken token)
    {
        // Run blocks the thread it is called on, so it gets one of its own while this one asks the window to close.
        var running = Task.Factory.StartNew(
            static state =>
            {
                var request = (RunRequest)state!;
                Run(request.ApplicationId, request.Content, request.Options);
            },
            new RunRequest(applicationId, content, options),
            token,
            TaskCreationOptions.LongRunning,
            TaskScheduler.Default);
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(PollMilliseconds));
        while (compositor.Count("wl_surface.commit") == 0 && !running.IsCompleted && await timer.WaitForNextTickAsync(token))
        {
            // The first commit shows the window is mapped and reading events.
        }

        compositor.SendClose();
        await running.WaitAsync(token);
    }

    /// <summary>Gets the options the test windows open with.</summary>
    /// <returns>The options.</returns>
    private static UiWindowOptions Options() => new("UiApp tests", Width, Height);

    /// <summary>Opens a window for a tree and reads its events until it closes, as an app head does.</summary>
    /// <param name="applicationId">The app's id.</param>
    /// <param name="content">The tree.</param>
    /// <param name="options">How the window opens.</param>
    private static void Run(string applicationId, Column content, UiWindowOptions options) =>
        UiApp.RunUntilClosed(UiApp.Attach(PlatformHost.OpenWindow(applicationId, RenderBackendPreference.Gpu, options.Logger), content, options));

    /// <summary>What a tree is run with.</summary>
    /// <param name="ApplicationId">The app id.</param>
    /// <param name="Content">The tree.</param>
    /// <param name="Options">The window.</param>
    private sealed record RunRequest(string ApplicationId, Column Content, UiWindowOptions Options);
}
