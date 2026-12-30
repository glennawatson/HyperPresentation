// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Platform.Browser.Page.Tests;

/// <summary>Finds an installed browser and says how to start it with no window.</summary>
internal static class PageBrowsers
{
    /// <summary>The file of a Firefox profile that sets its preferences.</summary>
    internal const string FirefoxPreferencesFile = "user.js";

    /// <summary>
    /// The preferences Firefox is given. On a machine with no GPU it refuses WebGL drawn in software unless told to allow it, which is
    /// what a build machine has. A page's sound is let play with no person to use the page first, and at no volume, so a test run
    /// makes no noise.
    /// </summary>
    internal const string FirefoxPreferences = """
        user_pref("webgl.force-enabled", true);
        user_pref("webgl.disabled", false);
        user_pref("gfx.webrender.software", true);
        user_pref("media.autoplay.default", 0);
        user_pref("media.autoplay.blocking_policy", 0);
        user_pref("media.volume_scale", "0.0");

        """;

    /// <summary>The folder of a browser's install folder on Windows that holds its program.</summary>
    private const string ProgramFolder = "Application";

    /// <summary>The ending of a program's file on Windows, which is also tried.</summary>
    private const string ProgramEnding = ".exe";

    /// <summary>
    /// The names Chromium and the browsers built on it are installed under. Google Chrome comes first: a Linux machine that stops
    /// programs making their own user namespaces, as Ubuntu does, lets the installed Chrome do so, and a bare Chromium build
    /// there cannot start its sandbox, which the tests never turn off.
    /// </summary>
    private static readonly string[] ChromiumNames = ["google-chrome", "google-chrome-stable", "chromium-browser", "chromium", "chrome", "Google Chrome", "msedge"];

    /// <summary>The names Firefox is installed under.</summary>
    private static readonly string[] FirefoxNames = ["firefox"];

    /// <summary>Gets the names a browser is looked for under.</summary>
    /// <param name="browser">The browser.</param>
    /// <returns>The names, the likeliest first.</returns>
    internal static string[] NamesOf(PageBrowser browser) => browser == PageBrowser.Firefox ? FirefoxNames : ChromiumNames;

    /// <summary>
    /// Gets the folders Windows and macOS install a browser built on Chromium in, which are not on the search path there. A folder
    /// another system has no such place for comes out as a path nothing is at, so no system is asked which it is.
    /// </summary>
    /// <returns>The folders.</returns>
    internal static string[] ChromiumInstallFolders()
    {
        var programs = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        var programs32 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
        return
        [
            Path.Combine(programs, "Google", "Chrome", ProgramFolder),
            Path.Combine(programs32, "Google", "Chrome", ProgramFolder),
            Path.Combine(programs32, "Microsoft", "Edge", ProgramFolder),
            Path.Combine(programs, "Microsoft", "Edge", ProgramFolder),
            "/Applications/Google Chrome.app/Contents/MacOS",
            "/Applications/Chromium.app/Contents/MacOS",
        ];
    }

    /// <summary>Finds a browser's program in the folders of the search path, and then where its system installs it.</summary>
    /// <param name="browser">The browser.</param>
    /// <param name="searchPath">The search path, as the PATH variable holds it.</param>
    /// <returns>The program's full path, or <see langword="null"/> when the browser is not installed there.</returns>
    internal static string? Find(PageBrowser browser, string? searchPath)
    {
        var onPath = (searchPath ?? string.Empty).Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries);
        var installed = browser == PageBrowser.Firefox ? [] : ChromiumInstallFolders();
        foreach (var folder in (string[])[.. onPath, .. installed])
        {
            foreach (var name in NamesOf(browser))
            {
                var program = Path.Combine(folder, name);
                if (File.Exists(program))
                {
                    return program;
                }

                if (File.Exists(program + ProgramEnding))
                {
                    return program + ProgramEnding;
                }
            }
        }

        return null;
    }

    /// <summary>Says how to start a browser with a profile of its own and one page open, with no window unless the browser is the one with a window.</summary>
    /// <param name="browser">The browser.</param>
    /// <param name="program">The browser's program.</param>
    /// <param name="profile">An empty folder for the browser's profile.</param>
    /// <param name="address">The page's address.</param>
    /// <returns>What to start.</returns>
    internal static ProcessStartInfo StartOf(PageBrowser browser, string program, string profile, string address)
    {
        // A machine with no GPU still gives WebGL 2 and WebGPU through Chromium's software renderer, which these switches allow.
        // A window people can see takes its place from the system's own display, Wayland where there is one. The switch names no
        // system, and Chromium passes over it where it means nothing.
        // Another window may cover it on a desktop in use, and a covered window is otherwise given no frames to draw.
        string[] shown = browser == PageBrowser.ChromiumWindow
            ? ["--ozone-platform-hint=auto", "--window-size=900,700", "--disable-backgrounding-occluded-windows", "--disable-renderer-backgrounding"]
            : ["--headless=new"];
        string[] chromium =
        [
            .. shown,
            "--no-first-run",
            "--disable-dev-shm-usage",
            "--use-angle=swiftshader",
            "--enable-unsafe-swiftshader",
            "--ignore-gpu-blocklist",
            "--enable-unsafe-webgpu",
            "--enable-features=Vulkan",
            "--use-webgpu-adapter=swiftshader",

            // A page's sound plays with no person to use the page first, into a device that makes no noise.
            "--autoplay-policy=no-user-gesture-required",
            "--mute-audio",
            $"--user-data-dir={profile}",

            // The tests count which JavaScript the page runs through this port. The system picks a free one.
            "--remote-debugging-port=0",
            address,
        ];
        string[] firefox = ["--headless", "--no-remote", "--profile", profile, address];
        return new(program, browser == PageBrowser.Firefox ? firefox : chromium) { RedirectStandardError = true, RedirectStandardOutput = true, UseShellExecute = false };
    }
}
