// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Platform.Linux.Wayland;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks how the Wayland connection finds and reaches a compositor.</summary>
[NotInParallel]
public sealed class WaylandConnectionTests
{
    /// <summary>The name of the display variable.</summary>
    private const string WaylandDisplay = "WAYLAND_DISPLAY";

    /// <summary>The name of the runtime folder variable.</summary>
    private const string RuntimeDirectory = "XDG_RUNTIME_DIR";

    /// <summary>Verifies a socket named relative to the runtime folder is reached.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryConnect_ReachesARelativeSocketName()
    {
        SkipUnlessLinux();
        using var compositor = new FakeWaylandCompositor(new());
        using var display = new EnvironmentVariableScope(WaylandDisplay, Path.GetFileName(compositor.SocketPath));
        using var runtime = new EnvironmentVariableScope(RuntimeDirectory, Path.GetDirectoryName(compositor.SocketPath));

        using var connection = WaylandConnection.TryConnect();

        await Assert.That(connection).IsNotNull();
        await Assert.That(connection!.Socket.Connected).IsTrue();
    }

    /// <summary>Verifies no connection is made when the display is not named, or names a socket nothing listens on.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryConnect_WithoutAReachableSocket_GivesNothing()
    {
        SkipUnlessLinux();
        using var runtime = new EnvironmentVariableScope(RuntimeDirectory, null);
        using var missing = new EnvironmentVariableScope(WaylandDisplay, "/nonexistent/hyperpresentation-wayland");
        var unreachable = WaylandConnection.TryConnect();
        using var unset = new EnvironmentVariableScope(WaylandDisplay, null);

        await Assert.That(unreachable).IsNull();
        await Assert.That(WaylandConnection.TryConnect()).IsNull();
    }

    /// <summary>Skips a test where Wayland does not exist.</summary>
    private static void SkipUnlessLinux()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("Wayland is on Linux.");
        }
    }
}
