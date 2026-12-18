#!/usr/bin/env -S dotnet run --file
#:property TargetFramework=net11.0
#:property IsAotCompatible=false
#:property PublishAot=false
#:include Shared/ScriptProcess.cs

// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using HyperPresentation.Scripts;

const string Usage = "dotnet run --file src/tools/RunOrcaSession.cs -- [--magnifier] <log folder> <app assembly.dll> [app arguments]";

// With the magnifier, KWin zooms in place of the screen reader, so every call on the accessibility bus is the magnifier's.
const string MagnifierSwitch = "--magnifier";

const int MinimumArguments = 2;

var magnifier = args.Length > 0 && args[0] == MagnifierSwitch;

args = magnifier ? args[1..] : args;

if (args.Length < MinimumArguments || args[0] == "--help")
{
    Console.WriteLine(Usage);
    return args.Contains("--help") ? 0 : MinimumArguments;
}

if (!OperatingSystem.IsLinux())
{
    throw new PlatformNotSupportedException("Orca runs only on Linux.");
}

// The session script is read by a shell, so every part must be plain text.
var unsafeInScript = SearchValues.Create([' ', '\'', '"', '$', '\n', '\r', '\0']);

// The log folder is made and filled by this tool, so it has to be somewhere a developer's scratch files belong.
if (Array.IndexOf(args[0].Split('/', '\\'), "..") >= 0)
{
    throw new ArgumentException("The log folder must not contain '..'.");
}

var logs = Path.GetFullPath(args[0]);

var currentPrefix = Path.TrimEndingDirectorySeparator(Directory.GetCurrentDirectory()) + Path.DirectorySeparatorChar;

var temporaryPrefix = Path.TrimEndingDirectorySeparator(Path.GetTempPath()) + Path.DirectorySeparatorChar;

var cachePrefix = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".cache") + Path.DirectorySeparatorChar;

if (!logs.StartsWith(currentPrefix, StringComparison.Ordinal)
    && !logs.StartsWith(temporaryPrefix, StringComparison.Ordinal)
    && !logs.StartsWith(cachePrefix, StringComparison.Ordinal))
{
    throw new ArgumentException("The log folder must be inside the current folder, the temporary folder or ~/.cache.");
}

string[] parts = [logs, .. args[1..]];

foreach (var part in parts)
{
    if (part.AsSpan().ContainsAny(unsafeInScript))
    {
        throw new ArgumentException("Paths and arguments must not contain spaces, quotes, dollar signs or line breaks.");
    }
}

_ = Directory.CreateDirectory(logs);

// Short, because Unix socket paths under it have a length limit.
var folder = Directory.CreateTempSubdirectory("hp-orca-").FullName;

var finished = Path.Combine(folder, "finished");

try
{
    var runtime = Path.Combine(folder, "run");
    _ = Directory.CreateDirectory(runtime, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);

    // The accessibility bus, the screen reader and the speech server all get folders of their own, and no display of the
    // desktop's, so nothing they do reaches the desktop's buses, settings, sound or screen reader.
    var environment = new Dictionary<string, string?>
    {
        ["XDG_RUNTIME_DIR"] = runtime,
        ["XDG_CONFIG_HOME"] = Path.Combine(folder, "config"),
        ["XDG_DATA_HOME"] = Path.Combine(folder, "data"),
        ["XDG_CACHE_HOME"] = Path.Combine(folder, "cache"),
        ["GSETTINGS_BACKEND"] = "keyfile",
        ["HYPERPRESENTATION_HEADLESS_WAYLAND"] = "1",

        // Lets the app press real keys on this private compositor's own seat.
        ["KWIN_WAYLAND_NO_PERMISSION_CHECKS"] = "1",
        ["HYPERPRESENTATION_ORCA_LOG"] = Path.Combine(logs, "orca.log"),
        ["DISPLAY"] = null,
        ["XAUTHORITY"] = null,
        ["WAYLAND_DISPLAY"] = null,
        ["AT_SPI_BUS_ADDRESS"] = null,
        ["PULSE_SERVER"] = null,
    };

    string[] screen = [];
    var reader = $"orca --debug --debug-file={logs}/orca.log >{logs}/orca-output.log 2>&1 &";
    if (magnifier)
    {
        var configuration = Path.Combine(folder, "config");
        _ = Directory.CreateDirectory(configuration);
        await File.WriteAllLinesAsync(
            Path.Combine(configuration, "kwinrc"),
            ["[Plugins]", "zoomEnabled=true", "[Effect-zoom]", "InitialZoom=2", "EnableFocusTracking=true", "EnableTextCaretTracking=true"]);
        reader = $"dbus-monitor --address \"$address\" >{logs}/magnifier-calls.log 2>&1 &";

        // A screen larger than the window keeps the window away from the corner, and the app may take screenshots of it.
        screen = ["--width", "1920", "--height", "1080"];
        environment["KWIN_SCREENSHOT_NO_PERMISSION_CHECKS"] = "1";
        environment["QT_QPA_PLATFORM"] = "wayland";
    }

    var busConfig = await ScriptProcess.WritePrivateSessionBusConfigAsync(folder, CancellationToken.None);

    var app = string.Join(' ', args[1..]);
    var session = Path.Combine(folder, "session.sh");
    await File.WriteAllLinesAsync(
        session,
        [
            $"/usr/libexec/at-spi-bus-launcher --launch-immediately >{logs}/at-spi-bus.log 2>&1 &",
            "launcher=$!",
            "sleep 1",
            "busctl --user set-property org.a11y.Bus /org/a11y/bus org.a11y.Status IsEnabled b true",
            "address=$(busctl --user call org.a11y.Bus /org/a11y/bus org.a11y.Bus GetAddress | cut -d '\"' -f 2)",

            // The private session has no service manager to start the registry on demand, which the desktop's would.
            $"AT_SPI_BUS_ADDRESS=\"$address\" /usr/libexec/at-spi2-registryd >{logs}/at-spi-registry.log 2>&1 &",
            "registry=$!",
            reader,
            "reader=$!",
            $"dotnet {app} >{logs}/app.log 2>&1 && touch {finished}",
            "kill $reader $registry $launcher",
        ]);

    await ScriptProcess.RunAsync(
        "dbus-run-session",
        [$"--config-file={busConfig}", "--", "kwin_wayland", "--virtual", "--no-lockscreen", .. screen, "--socket", "hp-orca", "--exit-with-session", $"sh {session}"],
        folder,
        CancellationToken.None,
        environment);

    return File.Exists(finished) ? 0 : 1;
}
finally
{
    Directory.Delete(folder, true);
}
