// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Platform.MacOS.Cocoa;
using HyperPresentation.Testing;
using HyperPresentation.Testing.Cocoa;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.CocoaWindowRun;

/// <summary>Checks the end of a window's life: the user closing it, and every member answering safely after it is disposed.</summary>
internal static class LifecycleChecks
{
    /// <summary>How long a pump waits, in milliseconds.</summary>
    private const int PumpMilliseconds = 100;

    /// <summary>Hides the window, which is how Cocoa shows a close, and checks the window asks to close once.</summary>
    /// <param name="report">Receives the step's line.</param>
    /// <param name="window">The window, shown.</param>
    /// <param name="log">The events the window reports.</param>
    /// <returns><see langword="true"/> when the close was reported once.</returns>
    internal static bool Hidden(TextWriter report, CocoaWindow window, WindowLog log) =>
        CheckReport.Step(report, "user close", new HiddenState(window, log), Hide);

    /// <summary>Kills the window's backend and checks the next pump replaces it.</summary>
    /// <param name="report">Receives the step line.</param>
    /// <param name="window">The window.</param>
    /// <returns><see langword="true"/> when a live backend of the same kind took its place.</returns>
    internal static bool Replaced(TextWriter report, CocoaWindow window) => CheckReport.Step(report, "lost backend replaced", window, ReplaceDeadBackend);

    /// <summary>Disposes the window and calls its members, which must do nothing.</summary>
    /// <param name="report">Receives the step line.</param>
    /// <param name="window">The window.</param>
    /// <returns><see langword="true"/> when every member answered as a disposed window does.</returns>
    internal static bool Disposed(TextWriter report, CocoaWindow window) => CheckReport.Step(report, "after dispose", window, AfterDispose);

    /// <summary>Hides the window as the close button does.</summary>
    /// <param name="state">The window and its log.</param>
    /// <returns><see langword="true"/> when the close was reported.</returns>
    private static bool Hide(HiddenState state)
    {
        state.Log.Reports.Clear();
        NSApplication.SharedApplication.WindowWithWindowNumber((nint)state.Window.NativeHandle)!.OrderOut();
        state.Window.PumpEvents(PumpMilliseconds);
        state.Window.PumpEvents(PumpMilliseconds);
        return state.Log.Count(nameof(IPlatformWindow.CloseRequested)) == 1;
    }

    /// <summary>Disposes the window's backend and pumps once.</summary>
    /// <param name="window">The window.</param>
    /// <returns><see langword="true"/> when a live backend of the same kind took its place.</returns>
    private static bool ReplaceDeadBackend(CocoaWindow window)
    {
        // A disposed backend is as dead as one whose device was removed, which a Mac cannot be made to do.
        var first = window.Backend;
        first.Dispose();
        window.PumpEvents(PumpMilliseconds);
        return window.Backend != first && window.Backend.Kind == first.Kind && window.Backend.IsAlive;
    }

    /// <summary>Disposes the window twice and calls the members that check for disposal.</summary>
    /// <param name="window">The window.</param>
    /// <returns><see langword="true"/> when the window reads as closed.</returns>
    private static bool AfterDispose(CocoaWindow window)
    {
        window.Close();
        window.Dispose();
        window.Wake();
        window.PumpEvents(1);
        return window.NativeHandle == 0 && window.ScreenOrigin == default && !window.Backend.IsAlive;
    }

    /// <summary>What the close step shares.</summary>
    /// <param name="Window">The window.</param>
    /// <param name="Log">The events the window reports.</param>
    private sealed record HiddenState(CocoaWindow Window, WindowLog Log);
}
