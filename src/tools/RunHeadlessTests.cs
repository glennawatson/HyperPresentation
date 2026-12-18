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

const string Usage = "dotnet run --file src/tools/RunHeadlessTests.cs -- <test project name> <net10.0|net11.0> [test runner arguments]";

const int MinimumArguments = 2;

const string HeadlessVariable = "HYPERPRESENTATION_HEADLESS_WAYLAND";

// The one test project whose headless compositor is started with an input method, IBus's Wayland bridge, when it is installed.
const string InputMethodProject = "Windowing.InputMethod.Linux.Tests";

const string InputMethodPanel = "/usr/libexec/ibus-ui-gtk3";

if (args.Length < MinimumArguments || args[0] == "--help")
{
    Console.WriteLine(Usage);
    return args.Contains("--help") ? 0 : MinimumArguments;
}

if (args[1] is not ("net10.0" or "net11.0"))
{
    throw new ArgumentException("The framework must be net10.0 or net11.0.");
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

var source = Path.Combine(ScriptProcess.Root(), "src");

if (source.AsSpan().ContainsAny(unsafeInPath))
{
    throw new ArgumentException("The checkout's path must not contain a space, a quote or a line break.");
}

var project = $"tests/HyperPresentation.{args[0]}";

if (!Directory.Exists(Path.Combine(source, project)))
{
    throw new ArgumentException($"There is no test project {project}.");
}

var folder = Directory.CreateTempSubdirectory("hp-headless-").FullName;

var passed = Path.Combine(folder, "passed");

try
{
    // dbus-run-session gives the headless KWin a session bus of its own. On the desktop's session bus it would register its
    // shortcuts with the desktop's KWin and switch them all off, Alt+Tab included, when it exits. The bus has no service
    // directories, so it starts no portal that would outlive the session.
    var busConfig = await ScriptProcess.WritePrivateSessionBusConfigAsync(folder, CancellationToken.None);

    // Each argument is double quoted inside the single quotes of the command, so a filter with brackets, a bar or a star reaches the
    // runner as one argument. No argument holds a quote, a dollar sign, a back quote or a backslash.
    var runner = args.Length == MinimumArguments ? string.Empty : $"\"{string.Join("\" \"", args, MinimumArguments, args.Length - MinimumArguments)}\"";

    var test = $"dotnet test --project {project} -f {args[1]} -v q --nologo -- {runner}";

    var command = $"sh -c 'cd {source} && {test} && touch {passed}'";

    var environment = new Dictionary<string, string?> { [HeadlessVariable] = "1" };

    // Never a lock screen: KWin locks the private session too while the desktop is locked, and the keys a test types would then go
    // to that screen's password field.
    List<string> session = [$"--config-file={busConfig}", "--", "kwin_wayland", "--virtual", "--no-lockscreen", "--socket", $"hp-tests-{Environment.ProcessId}"];
    if (args[0] == InputMethodProject && File.Exists(InputMethodPanel))
    {
        // The input method and the compositor get folders of their own, so neither reads or changes the desktop's settings, and no
        // variable leads them to the desktop's display or input method.
        var settings = Path.Combine(folder, "config");
        environment["XDG_CONFIG_HOME"] = settings;
        environment["XDG_CACHE_HOME"] = Path.Combine(folder, "cache");
        environment["GSETTINGS_BACKEND"] = "memory";
        environment["DISPLAY"] = null;
        environment["XAUTHORITY"] = null;
        environment["IBUS_ADDRESS"] = null;

        // Lets the test type through KWin's fake input, in this private session only.
        environment["KWIN_WAYLAND_NO_PERMISSION_CHECKS"] = "1";
        environment["HYPERPRESENTATION_INPUT_METHOD"] = "ibus";
        session.AddRange(["--inputmethod", $"{InputMethodPanel} --enable-wayland-im --exec-daemon --daemon-args \"--panel disable\""]);
    }

    session.AddRange(["--exit-with-session", command]);
    await ScriptProcess.RunAsync("dbus-run-session", session, source, CancellationToken.None, environment);

    return File.Exists(passed) ? 0 : 1;
}
finally
{
    Directory.Delete(folder, true);
}
