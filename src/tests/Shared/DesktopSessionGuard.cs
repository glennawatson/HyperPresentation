// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using System.Text;

namespace HyperPresentation.Testing;

/// <summary>
/// Points the process's session variables at nothing, so a test that falls through to the real desktop session fails to connect instead of
/// opening a window, grabbing keys or talking to the session's D-Bus. A variable is changed only while it still holds the value the process
/// started with, which is the desktop's. A test or a host that has already chosen its own value, such as a fake compositor's socket or a
/// private D-Bus daemon, keeps it, so the guard is safe to apply from many tests at once and never undoes a test's scope.
/// </summary>
internal static class DesktopSessionGuard
{
    /// <summary>
    /// The variable a run sets to 1 when its Wayland session is headless, such as <c>kwin_wayland --virtual</c>. The run then vouches for the display
    /// server variables, which the guard leaves alone.
    /// </summary>
    internal const string HeadlessWaylandVariable = "HYPERPRESENTATION_HEADLESS_WAYLAND";

    /// <summary>The file that holds the environment the process started with, as names and values split by zero bytes.</summary>
    private const string StartupEnvironmentPath = "/proc/self/environ";

    /// <summary>Makes the changes of one pass happen one pass at a time.</summary>
    private static readonly Lock Gate = new();

    /// <summary>
    /// A folder only the user can use, with no session sockets in it. It must exist: programs that run as the process ends, such
    /// as the code coverage collector's named mutex, open the runtime directory and abort the process when it is missing.
    /// </summary>
    private static readonly string NoRuntimeDirectory = MakeNoRuntimeDirectory();

    /// <summary>Gets the variables the code under test reads to find the desktop session.</summary>
    internal static ImmutableArray<DesktopSessionVariable> Variables { get; } =
    [
        new("WAYLAND_DISPLAY", "hyperpresentation-no-wayland", true),
        new("WAYLAND_SOCKET", null, true),
        new("XDG_RUNTIME_DIR", NoRuntimeDirectory, true),
        new("DISPLAY", ":65535", true),
        new("XAUTHORITY", null, true),
        new("DBUS_SESSION_BUS_ADDRESS", "unix:path=/nonexistent/hyperpresentation-no-session-bus", false),
        new("DBUS_STARTER_ADDRESS", null, false),
    ];

    /// <summary>
    /// Guards the process against the real session. Where the process has no <c>/proc</c> environment file there is no Linux desktop to guard
    /// against. Where it has one and cannot read it, the error is thrown, because a guard that fails quietly would let tests reach the session.
    /// </summary>
    internal static void Guard()
    {
        if (OperatingSystem.IsLinux())
        {
            Guard(File.ReadAllBytes(StartupEnvironmentPath));
        }
    }

    /// <summary>Guards the process against the session the given startup environment names.</summary>
    /// <param name="startupEnvironment">The environment the process started with, as UTF-8 <c>NAME=value</c> entries split by zero bytes.</param>
    internal static void Guard(ReadOnlySpan<byte> startupEnvironment)
    {
        var startup = Parse(startupEnvironment);
        var headless = startup.TryGetValue(HeadlessWaylandVariable, out var flag) && flag == "1";
        using (Gate.EnterScope())
        {
            foreach (var variable in Variables)
            {
                var change = Replace(variable, startup.GetValueOrDefault(variable.Name), Environment.GetEnvironmentVariable(variable.Name), headless);
                if (!change.Applies)
                {
                    continue;
                }

                Environment.SetEnvironmentVariable(variable.Name, change.Value);
                LibCEnvironment.Mirror(variable.Name, change.Value);
            }
        }
    }

    /// <summary>Splits an environment block into its variables.</summary>
    /// <param name="environment">The block, as UTF-8 <c>NAME=value</c> entries split by zero bytes.</param>
    /// <returns>The values by name.</returns>
    internal static Dictionary<string, string> Parse(ReadOnlySpan<byte> environment)
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var entry in Encoding.UTF8.GetString(environment).Split('\0', StringSplitOptions.RemoveEmptyEntries))
        {
            var equals = entry.IndexOf('=', StringComparison.Ordinal);
            if (equals > 0)
            {
                values[entry[..equals]] = entry[(equals + 1)..];
            }
        }

        return values;
    }

    /// <summary>Works out whether a variable still holds the desktop's value and so must be pointed at nothing.</summary>
    /// <param name="variable">The variable.</param>
    /// <param name="startup">The value the process started with, or <see langword="null"/> when it was not set.</param>
    /// <param name="current">The value now, or <see langword="null"/> when it is not set.</param>
    /// <param name="headless">Whether the run vouches for its display server.</param>
    /// <returns>The change to make.</returns>
    internal static DesktopSessionChange Replace(DesktopSessionVariable variable, string? startup, string? current, bool headless)
    {
        ArgumentNullException.ThrowIfNull(variable);
        var holdsDesktopValue = startup is not null && string.Equals(startup, current, StringComparison.Ordinal);
        return holdsDesktopValue && !(headless && variable.IsGraphics) ? new(true, variable.NoSessionValue) : default;
    }

    /// <summary>Makes the runtime directory. The guard acts only on Linux, so other systems get a name and no folder.</summary>
    /// <returns>The folder's path.</returns>
    private static string MakeNoRuntimeDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), $"hyperpresentation-no-session-{Environment.UserName}");
        if (!OperatingSystem.IsWindows())
        {
            const UnixFileMode PrivateToUser = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;
            _ = Directory.CreateDirectory(path, PrivateToUser);
            File.SetUnixFileMode(path, PrivateToUser);
        }

        return path;
    }
}
