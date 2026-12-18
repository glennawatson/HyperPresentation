// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>
/// Starts one private D-Bus daemon before the first test and makes it the session bus of the test process. The D-Bus library reads the
/// session bus address once and keeps it, so a single daemon for the whole run is the only way every test sees the same one.
/// </summary>
internal static class SessionBusHost
{
    /// <summary>The environment variable that holds the session bus address.</summary>
    private const string SessionBusAddress = "DBUS_SESSION_BUS_ADDRESS";

    /// <summary>The session bus address before the run started.</summary>
    private static string? _previous;

    /// <summary>Gets the private daemon, or <see langword="null"/> when <c>dbus-daemon</c> is not installed.</summary>
    internal static PrivateBus? Bus { get; private set; }

    /// <summary>Starts the daemon and points the process at it.</summary>
    /// <returns>A task that finishes when the daemon is ready.</returns>
    [Before(HookType.TestSession)]
    public static async Task StartAsync()
    {
        Bus = await PrivateBus.TryStartAsync().ConfigureAwait(false);
        if (Bus is null)
        {
            return;
        }

        _previous = Environment.GetEnvironmentVariable(SessionBusAddress);
        Environment.SetEnvironmentVariable(SessionBusAddress, Bus.Address);
    }

    /// <summary>Puts the old session address back and stops the daemon.</summary>
    /// <returns>A task that finishes when the daemon has stopped.</returns>
    [After(HookType.TestSession)]
    public static async Task StopAsync()
    {
        if (Bus is null)
        {
            return;
        }

        Environment.SetEnvironmentVariable(SessionBusAddress, _previous);
        await Bus.DisposeAsync().ConfigureAwait(false);
        Bus = null;
    }
}
