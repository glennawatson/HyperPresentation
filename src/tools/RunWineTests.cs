#!/usr/bin/env -S dotnet run --file
#:property TargetFramework=net11.0
#:property IsAotCompatible=false
#:property PublishAot=false
#:include Shared/ScriptProcess.cs
#:include Shared/WineInstall.cs

// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using System.Security.Cryptography;
using System.Text;
using HyperPresentation.Scripts;

const string Usage = "dotnet run --file src/tools/RunWineTests.cs -- <test project name> [test runner arguments]\n"
    + "Without HYPERPRESENTATION_WINE it uses the newest GE-Proton build under ~/.cache/hyperpresentation/proton-ge and ~/.local/share/Steam/compatibilitytools.d, and then the system's Wine.\n"
    + "Set HYPERPRESENTATION_WINE to the wine program, or to a Wine or Proton folder that holds files/bin/wine, to use that build, or to wine for the system's.\n"
    + "Set HYPERPRESENTATION_WINE_FRAMEWORK to net10.0 to test that build instead of net11.0.";

// The setting that picks the Wine build: a wine program, or a folder of a Wine or Proton build (for example a Proton-GE release).
const string WineVariable = "HYPERPRESENTATION_WINE";

// The setting that picks which framework's build of the tests runs.
const string FrameworkVariable = "HYPERPRESENTATION_WINE_FRAMEWORK";

const string DefaultFramework = "net11.0";

const string InsideFlag = "--inside";

const int MinimumArguments = 1;

const int DisplayTimeoutSeconds = 30;

const int PublishHashLength = 8;

const string WinetricksCommand = "winetricks";

// The DLLs DXVK and vkd3d-proton replace in a prefix when a Proton build is used.
const string NativeGraphicsOverrides = "d3d9,d3d10core,d3d11,dxgi,d3d12,d3d12core=n";

// Wine's menu builder would write launchers into the user's desktop menus, and its USB, Bluetooth and input drivers would
// open the machine's devices, so they stay off. The HTML engine is not needed and would ask to be downloaded.
const string DllOverrides = "mshtml,winemenubuilder.exe,winebus.sys,wineusb.sys,winebth.sys=d";

if (args.Length < MinimumArguments || args[0] == "--help")
{
    Console.WriteLine(Usage);
    return args.Contains("--help") ? 0 : MinimumArguments;
}

// The command line is read by a shell inside the headless session, so every part must be plain text.
var unsafeInArgument = SearchValues.Create(['\'', '"', '$', '`', '\\', '\n', '\r', '\0']);

var unsafeInPath = SearchValues.Create([' ', '\'', '\n', '\r', '\0']);

foreach (var argument in args)
{
    if (argument.AsSpan().ContainsAny(unsafeInArgument))
    {
        throw new ArgumentException("An argument must not contain a quote, a dollar sign, a back quote, a backslash or a line break.");
    }
}

var inside = args[0] == InsideFlag;

var arguments = inside ? args[1..] : args;

var project = arguments[0];

var runnerArguments = arguments[1..];

var source = Path.Combine(ScriptProcess.Root(), "src");

if (source.AsSpan().ContainsAny(unsafeInPath))
{
    throw new ArgumentException("The checkout's path must not contain a space, a quote or a line break.");
}

// The benchmarks run the same way as a test project, so the Windows back ends are measured in the same private session. They
// need --inProcess, because BenchmarkDotNet would otherwise build a project under Wine, which has no SDK.
var projectFolder = Path.Combine(source, project.EndsWith("Benchmarks", StringComparison.Ordinal) ? "benchmarks" : "tests", $"HyperPresentation.{project}");

if (!Directory.Exists(projectFolder))
{
    throw new ArgumentException($"There is no test project {projectFolder}.");
}

// The prefix and the published test build live under the user's cache, never in the user's own Wine prefix.
var wineFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".cache", "hyperpresentation", "wine");

var install = WineInstall.Find(Environment.GetEnvironmentVariable(WineVariable), Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));

// Each checkout has a prefix of its own, because a run ends its prefix's Wine server, which kills every program in that prefix.
// A chosen Wine build also gets its own, because a prefix made by one Wine build is not safe to open with another.
var checkout = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(source)))[..PublishHashLength];

var build = install.Chosen ? $"{Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(install.Wine)))[..PublishHashLength]}-" : string.Empty;

var prefix = Path.Combine(wineFolder, $"prefix-{build}{checkout}");

// Each checkout publishes into a folder of its own, named by a short hash of its path, so the stale build of another tree can
// never be the one that runs.
var framework = Environment.GetEnvironmentVariable(FrameworkVariable) is { Length: > 0 } chosen ? chosen : DefaultFramework;

var published = Path.Combine(wineFolder, $"{project}-{framework}-{checkout}");

var wineEnvironment = new Dictionary<string, string?>
{
    ["WINEPREFIX"] = prefix,
    ["WINEARCH"] = "win64",
    ["WINEDEBUG"] = "-all",
    ["WINEDLLOVERRIDES"] = DllOverrides,

    // Wine's own ICU bridge fails on the host's ICU, so the tests run with invariant globalization.
    ["DOTNET_SYSTEM_GLOBALIZATION_INVARIANT"] = "1",
    ["DXVK_LOG_LEVEL"] = "none",
    ["VKD3D_DEBUG"] = "none",
};

if (install.Chosen)
{
    // winetricks and the tests' own child processes find the chosen build through these and through the search path.
    wineEnvironment["WINE"] = install.Wine;
    wineEnvironment["WINESERVER"] = install.WineServer;
    wineEnvironment["PATH"] = $"{Path.GetDirectoryName(install.Wine)}{Path.PathSeparator}{Environment.GetEnvironmentVariable("PATH")}";
}

if (install.GraphicsLibraries.Length != 0)
{
    // Proton ships DXVK and vkd3d-proton, which its own launcher copies into a prefix; this tool does the same.
    wineEnvironment["WINEDLLOVERRIDES"] = $"{DllOverrides};{NativeGraphicsOverrides}";
}

return inside ? await RunInsideAsync() : await RunOutsideAsync();

// Publishes the tests, makes the prefix, and starts the headless session that runs this tool again inside.
async Task<int> RunOutsideAsync()
{
    var version = (await ScriptProcess.CaptureAsync(install.Wine, ["--version"], wineFolder, CancellationToken.None, wineEnvironment)).Trim();
    Console.WriteLine($"Wine build: {version} ({(install.Chosen ? install.Wine : "the system's wine from PATH")})");
    var publish = await ScriptProcess.RunAsync(
        ScriptProcess.Dotnet,
        ["publish", projectFolder, "-f", framework, "-r", "win-x64", "--self-contained", "-c", "Release", "-v", "q", "--nologo", "-o", published],
        source,
        CancellationToken.None);
    if (publish != 0)
    {
        return publish;
    }

    if (!Directory.Exists(Path.Combine(prefix, "drive_c")))
    {
        await MakePrefixAsync();
    }

    var folder = Directory.CreateTempSubdirectory("hp-wine-").FullName;
    try
    {
        var passed = Path.Combine(folder, "passed");

        // dbus-run-session gives the headless KWin a session bus of its own. On the desktop's session bus it would register its
        // shortcuts with the desktop's KWin and switch them all off, Alt+Tab included, when it exits. The bus has no service
        // directories, so it starts no portal that would outlive the session.
        var busConfig = await ScriptProcess.WritePrivateSessionBusConfigAsync(folder, CancellationToken.None);

        // Each argument is double quoted inside the single quotes of the command, so a filter with brackets, a bar or a star reaches the
        // runner as one argument. No argument holds a quote, a dollar sign, a back quote or a backslash.
        var quoted = new string[runnerArguments.Length];
        for (var i = 0; i < quoted.Length; i++)
        {
            quoted[i] = $"\"{runnerArguments[i]}\"";
        }

        var inner = $"dotnet run --file tools/RunWineTests.cs -- {InsideFlag} {project} {string.Join(' ', quoted)}";
        var command = $"sh -c 'cd {source} && {inner} && touch {passed}'";
        await ScriptProcess.RunAsync(
            "dbus-run-session",
            [$"--config-file={busConfig}", "--", "kwin_wayland", "--virtual", "--no-lockscreen", "--socket", $"hp-wine-{Environment.ProcessId}", "--exit-with-session", command],
            source,
            CancellationToken.None);
        return File.Exists(passed) ? 0 : 1;
    }
    finally
    {
        Directory.Delete(folder, true);
    }
}

// Makes the private prefix with no display, and puts vkd3d-proton in it, because Wine's own Direct3D 12 cannot use DXVK's adapters.
async Task MakePrefixAsync()
{
    _ = Directory.CreateDirectory(wineFolder);
    var noDisplay = new Dictionary<string, string?>(wineEnvironment) { ["DISPLAY"] = null, ["WAYLAND_DISPLAY"] = null, ["XAUTHORITY"] = null, ["DBUS_SESSION_BUS_ADDRESS"] = null };
    _ = await ScriptProcess.CaptureAsync(install.Wine, ["wineboot", "-i"], wineFolder, CancellationToken.None, noDisplay);
    if (install.GraphicsLibraries.Length != 0)
    {
        var system = Path.Combine(prefix, "drive_c", "windows", "system32");
        foreach (var library in install.GraphicsLibraries)
        {
            File.Copy(library, Path.Combine(system, Path.GetFileName(library)), true);
        }

        return;
    }

    _ = await ScriptProcess.CaptureAsync(WinetricksCommand, ["-q", "vkd3d"], wineFolder, CancellationToken.None, noDisplay);
}

// Runs inside the headless session: starts an X server that shows in no desktop, runs the tests under Wine on it, and stops both.
async Task<int> RunInsideAsync()
{
    using var xwayland = ScriptProcess.Start(
        "Xwayland",
        ["-displayfd", "1", "-geometry", "1280x800", "-nolisten", "tcp"],
        wineFolder,
        capture: true);
    try
    {
        // Its other output is read and dropped so a full pipe never stops it.
        _ = xwayland.StandardError.ReadToEndAsync();
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(DisplayTimeoutSeconds));
        var line = await xwayland.StandardOutput.ReadLineAsync(limit.Token);
        if (string.IsNullOrWhiteSpace(line))
        {
            throw new InvalidOperationException("Xwayland did not give a display name.");
        }

        // Wine takes the Wayland driver when it can, which would put its windows in the headless compositor without Xwayland's
        // frame, so it is given only the X display.
        var environment = new Dictionary<string, string?>(wineEnvironment) { ["DISPLAY"] = $":{line.Trim()}", ["WAYLAND_DISPLAY"] = null, ["XAUTHORITY"] = null };
        return await ScriptProcess.RunAsync(
            install.Wine,
            [Path.Combine(published, $"HyperPresentation.{project}.exe"), .. runnerArguments],
            published,
            CancellationToken.None,
            environment);
    }
    finally
    {
        if (!xwayland.HasExited)
        {
            xwayland.Kill(true);
        }

        _ = await ScriptProcess.RunAsync(install.WineServer, ["-k"], wineFolder, CancellationToken.None, wineEnvironment);
    }
}
