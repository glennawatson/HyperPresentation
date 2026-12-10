// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using HyperPresentation.Platform.MacOS;
using HyperPresentation.Platform.MacOS.Cocoa;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.CocoaWindowRun;

/// <summary>
/// Opens real Cocoa windows and reports what happened, one line for each step. AppKit only works on a process's main
/// thread, so this runs as its own process instead of inside a test. Started with no argument it runs the window steps; started
/// with <c>dialogs</c> it runs the alerts and file panels.
/// </summary>
internal static class Program
{
    /// <summary>The argument that selects the alerts and file panels.</summary>
    private const string DialogsArgument = "dialogs";

    /// <summary>The text put on the pasteboard and read back.</summary>
    private const string ClipboardSample = "HyperPresentation pasteboard check";

    /// <summary>How many times the pasteboard is written and read back before the check fails.</summary>
    private const int ClipboardTries = 5;

    /// <summary>The wait between pasteboard tries, in milliseconds.</summary>
    private const int ClipboardWaitMilliseconds = 200;

    /// <summary>The width the CPU window is made, in points.</summary>
    private const int SmallWidth = 320;

    /// <summary>The height the CPU window is made, in points.</summary>
    private const int SmallHeight = 240;

    /// <summary>How long a pump waits, in milliseconds.</summary>
    private const int PumpMilliseconds = 100;

    /// <summary>Runs the check.</summary>
    /// <param name="arguments">The command line; <c>dialogs</c> selects the alerts and file panels.</param>
    /// <returns>0 when every step worked, 1 when one did not.</returns>
    [STAThread]
    private static int Main(string[] arguments)
    {
        var dialogs = arguments.Length > 0 && string.Equals(arguments[0], DialogsArgument, StringComparison.Ordinal);
        return Check(Console.Out, dialogs);
    }

    /// <summary>Checks the operating system, then runs the steps.</summary>
    /// <param name="report">Receives one line for each step.</param>
    /// <param name="dialogs">Whether to run the alerts and file panels instead of the windows.</param>
    /// <returns>0 when every step worked, 1 when one did not.</returns>
    private static int Check(TextWriter report, bool dialogs)
    {
        if (!OperatingSystem.IsMacOS())
        {
            report.WriteLine("skipped: Cocoa windows only run on macOS");
            return 0;
        }

        var worked = dialogs ? DialogChecks.Run(report) : Run(report);

        // The last line is the verdict the test reads: an exit code alone cannot tell a failed step from a crash.
        report.WriteLine(worked ? "result: ok" : "result: failed");
        return worked ? 0 : 1;
    }

    /// <summary>Runs the window steps on three windows: a GPU window for input and accessibility, a CPU window the user closes, and one for the menus.</summary>
    /// <param name="report">Receives one line for each step.</param>
    /// <returns><see langword="true"/> when every step worked.</returns>
    [SupportedOSPlatform("macos")]
    private static bool Run(TextWriter report)
    {
        var worked = GpuWindow(report);
        worked &= CpuWindow(report);
        worked &= MenuWindow(report);
        return worked;
    }

    /// <summary>Opens the window drawn by the GPU backend and runs the steps that need input, accessibility and drawing.</summary>
    /// <param name="report">Receives one line for each step.</param>
    /// <returns><see langword="true"/> when every step worked.</returns>
    [SupportedOSPlatform("macos")]
    private static bool GpuWindow(TextWriter report)
    {
        using var opened = MacOSPlatform.Open(RenderBackendPreference.Gpu);
        var window = (CocoaWindow)opened.Window;
        var log = new WindowEventLog();
        using var subscription = window.Events.Subscribe(log);
        report.WriteLine($"window: {window.ClientSize.Width} x {window.ClientSize.Height}");
        report.WriteLine($"backend: {window.Backend.GetType().Name}");
        window.SetTitle("HyperPresentation Cocoa window run");
        window.Show();
        var copied = CopyAndReadBack(window);
        report.WriteLine($"clipboard: {(copied ? "ok" : "mismatch")}");
        var worked = copied;
        worked &= WindowChecks.Run(report, window, log);
        worked &= RenderChecks.Run(report, window);
        worked &= AccessibilityChecks.Run(report, window);
        worked &= InputChecks.Run(report, window, log);
        worked &= LifecycleChecks.Disposed(report, window);
        return worked;
    }

    /// <summary>Opens the window drawn by the CPU backend, draws on it and hides it as the close button does.</summary>
    /// <param name="report">Receives one line for each step.</param>
    /// <returns><see langword="true"/> when every step worked.</returns>
    [SupportedOSPlatform("macos")]
    private static bool CpuWindow(TextWriter report)
    {
        using var opened = MacOSPlatform.Open(RenderBackendPreference.Cpu);
        var window = (CocoaWindow)opened.Window;
        var log = new WindowEventLog();
        using var subscription = window.Events.Subscribe(log);
        report.WriteLine($"cpu backend: {window.Backend.GetType().Name}");
        window.Show();
        var worked = RenderChecks.Run(report, window);
        window.SetSize(SmallWidth, SmallHeight);
        window.PumpEvents(PumpMilliseconds);
        worked &= RenderChecks.Run(report, window);
        worked &= LifecycleChecks.Hidden(report, window, log);
        return worked;
    }

    /// <summary>
    /// Opens a window and gives it menus, which the steps open and choose from. It is given a bridge that is not the macOS one, so the
    /// window is also run with an accessibility bridge it has nothing extra to tell.
    /// </summary>
    /// <param name="report">Receives one line for each step.</param>
    /// <returns><see langword="true"/> when every step worked.</returns>
    [SupportedOSPlatform("macos")]
    private static bool MenuWindow(TextWriter report)
    {
        using var window = new CocoaWindow(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());
        var log = new WindowEventLog();
        using var subscription = window.Events.Subscribe(log);
        window.Show();
        return MenuChecks.Run(report, window, log);
    }

    /// <summary>Copies text to the pasteboard and reads it back. The pasteboard is shared by the whole machine, so a busy runner gets a few tries.</summary>
    /// <param name="window">The window.</param>
    /// <returns><see langword="true"/> when the text read back is the text copied.</returns>
    [SupportedOSPlatform("macos")]
    private static bool CopyAndReadBack(CocoaWindow window)
    {
        for (var attempt = 0; attempt < ClipboardTries; attempt++)
        {
            window.SetClipboardText(ClipboardSample);
            if (string.Equals(ReadPasteboard(), ClipboardSample, StringComparison.Ordinal))
            {
                return true;
            }

            // Waiting on the window's own events gives the pasteboard server time without blocking the main thread.
            window.PumpEvents(ClipboardWaitMilliseconds);
        }

        return false;
    }

    /// <summary>Reads the text on the general pasteboard, as another application does.</summary>
    /// <returns>The text, or <see langword="null"/> when the pasteboard holds none.</returns>
    [SupportedOSPlatform("macos")]
    private static string? ReadPasteboard()
    {
        var pool = NativeMethods.AutoreleasePoolPush();
        var pasteboard = NativeMethods.Send(NativeMethods.GetClass("NSPasteboard"), Selectors.GeneralPasteboard);
        var text = NativeMethods.Send(pasteboard, NativeMethods.Selector("stringForType:"), Cocoa.Text("public.utf8-plain-text"));
        var read = text == 0 ? null : Marshal.PtrToStringUTF8(NativeMethods.Send(text, Selectors.Utf8String));
        NativeMethods.AutoreleasePoolPop(pool);
        return read;
    }
}
