// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using HyperUI.Platform.MacOS;
using HyperUI.Platform.MacOS.Cocoa;
using HyperUI.Windowing.Rendering;

namespace HyperUI.CocoaWindowRun;

/// <summary>
/// Opens a real Cocoa window and reports what happened, one line for each step. AppKit only works on a process's main
/// thread, so this runs as its own process instead of inside a test.
/// </summary>
internal static class Program
{
    /// <summary>The text put on the pasteboard and read back.</summary>
    private const string ClipboardSample = "HyperUI pasteboard check";

    /// <summary>How many times the pasteboard is written and read back before the check fails.</summary>
    private const int ClipboardTries = 5;

    /// <summary>The wait between pasteboard tries, in milliseconds.</summary>
    private const int ClipboardWaitMilliseconds = 200;

    /// <summary>Runs the check.</summary>
    /// <returns>0 when every step worked, 1 when one did not.</returns>
    [STAThread]
    private static int Main() => Check(Console.Out);

    /// <summary>Checks the operating system, then runs the window.</summary>
    /// <param name="report">Receives one line for each step.</param>
    /// <returns>0 when every step worked, 1 when one did not.</returns>
    private static int Check(TextWriter report)
    {
        if (!OperatingSystem.IsMacOS())
        {
            report.WriteLine("skipped: Cocoa windows only run on macOS");
            return 0;
        }

        return Run(report);
    }

    /// <summary>Opens the window, copies to the pasteboard and reports each step.</summary>
    /// <param name="report">Receives one line for each step.</param>
    /// <returns>0 when every step worked.</returns>
    [SupportedOSPlatform("macos")]
    private static int Run(TextWriter report)
    {
        using var opened = MacOSPlatform.Open(RenderBackendPreference.Gpu);
        var window = (CocoaWindow)opened.Window;
        report.WriteLine($"window: {window.ClientSize.Width} x {window.ClientSize.Height}");
        report.WriteLine($"backend: {window.Backend.GetType().Name}");
        window.SetTitle("HyperUI Cocoa window run");
        window.Show();
        var copied = CopyAndReadBack(window);
        report.WriteLine($"clipboard: {(copied ? "ok" : "mismatch")}");

        // The last line is the verdict the test reads: an exit code alone cannot tell a failed step from a crash.
        report.WriteLine(copied ? "result: ok" : "result: failed");
        return copied ? 0 : 1;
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
