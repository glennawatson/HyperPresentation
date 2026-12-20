// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Input;
using HyperPresentation.Platform.MacOS.Cocoa;
using HyperPresentation.Rendering.Metal.ObjectiveC;
using HyperPresentation.Testing;
using HyperPresentation.Testing.Cocoa;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.CocoaWindowRun;

/// <summary>Drives the window's own members: its size and state, the cursor, the pasteboard and the wait for events.</summary>
internal static class WindowChecks
{
    /// <summary>The text copied to the pasteboard, which holds a character outside ASCII.</summary>
    private const string ClipboardText = "HyperPresentation café ✓";

    /// <summary>A cursor value no shape is named for.</summary>
    private const int UnnamedCursor = 99;

    /// <summary>The words of a panel and an alert that are asked for but never shown.</summary>
    private const string NeverShown = "Never shown";

    /// <summary>The new width in points.</summary>
    private const int NewWidth = 640;

    /// <summary>The new height in points.</summary>
    private const int NewHeight = 480;

    /// <summary>How many times the pasteboard is asked before the step fails.</summary>
    private const int ClipboardTries = 5;

    /// <summary>The wait between pasteboard tries, in milliseconds.</summary>
    private const int ClipboardWaitMilliseconds = 200;

    /// <summary>How long a pump waits, in milliseconds.</summary>
    private const int PumpMilliseconds = 100;

    /// <summary>Runs every window step.</summary>
    /// <param name="report">Receives one line for each step.</param>
    /// <param name="window">The window, already shown.</param>
    /// <param name="log">The events the window reports.</param>
    /// <returns><see langword="true"/> when every step worked.</returns>
    internal static bool Run(TextWriter report, CocoaWindow window, WindowLog log)
    {
        var state = new WindowState(window, log);
        var worked = CheckReport.Step(report, "properties", state, Properties);
        worked &= CheckReport.Step(report, "title and raise", state, TitleAndRaise);
        worked &= CheckReport.Step(report, "cursors", state, Cursors);
        worked &= CheckReport.Step(report, "resize", state, Resize);
        worked &= CheckReport.Step(report, "zoom and full screen", state, ZoomAndFullScreen);
        worked &= CheckReport.Step(report, "clipboard", state, Clipboard);
        worked &= CheckReport.Step(report, "wake and frame", state, WakeAndFrame);
        worked &= CheckReport.Step(report, "screen frame", state, ScreenFrames);
        worked &= CheckReport.Step(report, "deferred dialogs", state, DeferredDialogs);
        worked &= CheckReport.Step(report, "empty frame", state, EmptyFrame);
        return worked;
    }

    /// <summary>Checks the window's size, scale, handle and place.</summary>
    /// <param name="state">The window and its log.</param>
    /// <returns><see langword="true"/> when they are all sensible.</returns>
    private static bool Properties(WindowState state)
    {
        var window = state.Window;
        _ = window.ScreenOrigin;
        _ = window.IsMaximized;
        return window.NativeHandle > 0 && window.Scale >= 1 && !window.ClientSize.IsEmpty && window.Accessibility is not null;
    }

    /// <summary>Sets the title and raises the window.</summary>
    /// <param name="state">The window and its log.</param>
    /// <returns><see langword="true"/> when the calls returned and a missing title was refused.</returns>
    private static bool TitleAndRaise(WindowState state)
    {
        state.Window.SetTitle("HyperPresentation Cocoa window run, again");
        state.Window.Raise();
        try
        {
            state.Window.SetTitle(null!);
        }
        catch (ArgumentNullException)
        {
            return true;
        }

        return false;
    }

    /// <summary>Sets every cursor shape, and one that has no shape of its own.</summary>
    /// <param name="state">The window and its log.</param>
    /// <returns><see langword="true"/> always.</returns>
    private static bool Cursors(WindowState state)
    {
        foreach (var cursor in Enum.GetValues<PointerCursor>())
        {
            state.Window.SetCursor(cursor);
        }

        state.Window.SetCursor((PointerCursor)UnnamedCursor);
        return true;
    }

    /// <summary>Resizes the window and checks the new size is reported and the backend follows it.</summary>
    /// <param name="state">The window and its log.</param>
    /// <returns><see langword="true"/> when the resize was reported.</returns>
    private static bool Resize(WindowState state)
    {
        var window = state.Window;
        window.SetSize(0, NewHeight);
        window.SetSize(NewWidth, 0);
        state.Log.Reports.Clear();
        window.SetSize(NewWidth, NewHeight);
        window.PumpEvents(PumpMilliseconds);
        var reported = state.Log.Reports.LastOrDefault(static report => report.Name == nameof(IPlatformWindow.Resized));
        var width = (int)Math.Round(NewWidth * window.Scale);
        return window.ClientSize.Width == width && reported?.As<SurfaceSize>().Width == width && window.Backend.IsAlive;
    }

    /// <summary>Zooms the window and takes it back, then asks for full screen and leaves it. Each is asked for twice, so the check that skips a call that changes nothing runs too.</summary>
    /// <param name="state">The window and its log.</param>
    /// <returns><see langword="true"/> always; whether the screen allows either is up to the machine.</returns>
    private static bool ZoomAndFullScreen(WindowState state)
    {
        var window = state.Window;
        window.SetMaximized(false);
        window.SetMaximized(true);
        window.PumpEvents(PumpMilliseconds);
        window.SetMaximized(false);
        window.PumpEvents(PumpMilliseconds);
        window.SetFullScreen(false);
        window.SetFullScreen(true);
        window.PumpEvents(PumpMilliseconds);
        window.SetFullScreen(false);
        window.PumpEvents(PumpMilliseconds);
        return true;
    }

    /// <summary>Copies to the pasteboard and reads it back, then empties it and reads again.</summary>
    /// <param name="state">The window and its log.</param>
    /// <returns><see langword="true"/> when the text came back and then went away.</returns>
    private static bool Clipboard(WindowState state)
    {
        var window = state.Window;
        var copied = false;
        for (var attempt = 0; attempt < ClipboardTries && !copied; attempt++)
        {
            window.SetClipboardText(ClipboardText);
            copied = string.Equals(window.GetClipboardText(), ClipboardText, StringComparison.Ordinal);
            if (!copied)
            {
                window.PumpEvents(ClipboardWaitMilliseconds);
            }
        }

        var emptied = false;
        for (var attempt = 0; attempt < ClipboardTries && !emptied; attempt++)
        {
            NSPasteboard.ClearContents();
            emptied = window.GetClipboardText() is null;
            if (!emptied)
            {
                window.PumpEvents(ClipboardWaitMilliseconds);
            }
        }

        return copied && emptied;
    }

    /// <summary>Asks for a frame and wakes the window, then waits with no limit for an event that is already queued.</summary>
    /// <param name="state">The window and its log.</param>
    /// <returns><see langword="true"/> when the frame was reported.</returns>
    private static bool WakeAndFrame(WindowState state)
    {
        var window = state.Window;
        state.Log.Reports.Clear();
        window.RequestFrame();
        window.PumpEvents(PumpMilliseconds);

        // AppKit may ask for a repaint of its own in the same pump, so more than one is no failure.
        var exposed = state.Log.Count(nameof(IPlatformWindow.Exposed)) >= 1;

        // The woken wait ends because the wake event is already queued, so the wait with no limit returns at once.
        window.Wake();
        window.PumpEvents(-1);
        return exposed;
    }

    /// <summary>Reads the screen frame of the window's view, and of a view in no window.</summary>
    /// <param name="state">The window and its log.</param>
    /// <returns><see langword="true"/> when a view in no window gets the default frame.</returns>
    private static bool ScreenFrames(WindowState state)
    {
        var inWindow = ScreenFrame.Of(state.Window.View);
        using var looseView = new NSView();
        var loose = ScreenFrame.Of(looseView.Object);
        ScreenFrame none = new(1, 0);
        return inWindow.Scale >= 1 && loose == none && ScreenFrame.Of(ObjectiveCObject.None) == none;
    }

    /// <summary>
    /// Asks the window for a file panel and an alert without subscribing, which shows neither: they wait until something subscribes.
    /// The panels and alerts themselves are run by DialogChecks.
    /// </summary>
    /// <param name="state">The window and its log.</param>
    /// <returns><see langword="true"/> when both requests came back unshown.</returns>
    private static bool DeferredDialogs(WindowState state)
    {
        var paths = state.Window.PickPaths(new(Path.GetTempPath(), null, Multiple: false, Directories: false, NeverShown));
        var answer = state.Window.ShowMessage(new(NeverShown, NeverShown, MessageKind.Information, MessageButtons.Ok));
        return paths is not null && answer is not null;
    }

    /// <summary>Hands the window a frame with no pixels, which it does not show.</summary>
    /// <param name="state">The window and its log.</param>
    /// <returns><see langword="true"/> always; the window has nothing to show and nothing to report.</returns>
    private static bool EmptyFrame(WindowState state)
    {
        state.Window.Present([], default, 0);
        return true;
    }

    /// <summary>What the window steps share.</summary>
    /// <param name="Window">The window.</param>
    /// <param name="Log">The events the window reports.</param>
    private sealed record WindowState(CocoaWindow Window, WindowLog Log);
}
