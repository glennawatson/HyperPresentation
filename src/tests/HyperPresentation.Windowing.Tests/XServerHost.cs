// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Starts one headless X server for the whole test run and hands out its display name. It runs Xvfb, which the CI runners have; where
/// Xvfb is not installed, tests that need an X server skip rather than open windows on the desktop.
/// </summary>
internal static class XServerHost
{
    /// <summary>The variable a run sets to 1 when its Wayland session is headless, so a rootful Xwayland shows on no desktop.</summary>
    private const string HeadlessWaylandVariable = "HYPERPRESENTATION_HEADLESS_WAYLAND";

    /// <summary>The longest the server may take to start, in seconds.</summary>
    private const double TimeoutSeconds = 30;

    /// <summary>Guards the single server.</summary>
    private static readonly SemaphoreSlim Gate = new(1, 1);

    /// <summary>The running server, once started.</summary>
    private static Process? _server;

    /// <summary>The connection that keeps the server from resetting.</summary>
    private static X11Peer? _keepAlive;

    /// <summary>The display name of the running server.</summary>
    private static string? _display;

    /// <summary>Stops the shared server when the test run ends.</summary>
    [After(HookType.TestSession)]
    public static void Stop()
    {
        _keepAlive?.Dispose();
        _keepAlive = null;
        _server?.Kill();
        _server?.Dispose();
        _server = null;
        _display = null;
    }

    /// <summary>Gets the display name of the shared X server, starting it on first use.</summary>
    /// <param name="token">Cancels the wait.</param>
    /// <returns>The display name such as <c>:1</c>, or <see langword="null"/> when no X server program can run here.</returns>
    internal static async Task<string?> GetDisplayAsync(CancellationToken token)
    {
        await Gate.WaitAsync(token);
        try
        {
            if (_display is not null)
            {
                return _display;
            }

            var start = Describe();
            if (start is null)
            {
                return null;
            }

            var process = Process.Start(start);
            if (process is null)
            {
                return null;
            }

            using var limit = CancellationTokenSource.CreateLinkedTokenSource(token);
            limit.CancelAfter(TimeSpan.FromSeconds(TimeoutSeconds));
            var line = await process.StandardOutput.ReadLineAsync(limit.Token);
            if (string.IsNullOrWhiteSpace(line))
            {
                process.Kill();
                process.Dispose();
                return null;
            }

            _server = process;
            _display = $":{line.Trim()}";

            // An X server resets when its last client leaves, and refuses connections for a moment while it does. One connection that
            // stays open for the whole run keeps the tests from meeting that.
            _keepAlive = new(_display);
            return _display;
        }
        finally
        {
            _ = Gate.Release();
        }
    }

    /// <summary>Works out how to start an X server on this machine.</summary>
    /// <returns>How to start it, or <see langword="null"/> when none is available.</returns>
    private static ProcessStartInfo? Describe()
    {
        if (!OperatingSystem.IsLinux())
        {
            return null;
        }

        // The headless Xvfb comes first. A rootful Xwayland would put its screen on the developer's desktop as a window, so it is
        // used only when the run says its Wayland session is headless, as "kwin_wayland --virtual" is. The server picks a free display
        // itself and prints which when it is ready, so two test runs at once cannot choose the same one.
        if (Find("Xvfb") is { } xvfb)
        {
            return new(xvfb, ["-displayfd", "1", "-screen", "0", "1280x800x24", "-nolisten", "tcp"]) { UseShellExecute = false, RedirectStandardOutput = true };
        }

        return Environment.GetEnvironmentVariable(HeadlessWaylandVariable) == "1" && Find("Xwayland") is { } xwayland
            ? new(xwayland, ["-displayfd", "1", "-geometry", "1280x800", "-nolisten", "tcp"]) { UseShellExecute = false, RedirectStandardOutput = true }
            : null;
    }

    /// <summary>Finds a program on the path.</summary>
    /// <param name="name">The program name.</param>
    /// <returns>The full path, or <see langword="null"/>.</returns>
    private static string? Find(string name) => (Environment.GetEnvironmentVariable("PATH") ?? string.Empty)
        .Split(':', StringSplitOptions.RemoveEmptyEntries)
        .Select(folder => Path.Combine(folder, name))
        .FirstOrDefault(File.Exists);
}
