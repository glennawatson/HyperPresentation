// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Input;
using HyperPresentation.Platform.MacOS.Cocoa;
using HyperPresentation.Testing;
using HyperPresentation.Testing.Cocoa;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.CocoaWindowRun;

/// <summary>Posts events made by hand to the application's queue, as the window server would, and checks what the window reports.</summary>
internal static class InputChecks
{
    /// <summary>The subtype-free event type the system uses for its own events, which the window has no use for.</summary>
    private const NSEventType SystemDefined = NSEventType.SystemDefined;

    /// <summary>The trackpad's vertical scroll, in pixels.</summary>
    private const int TrackpadVertical = 5;

    /// <summary>The trackpad's sideways scroll, in pixels.</summary>
    private const int TrackpadHorizontal = 3;

    /// <summary>The wheel's vertical scroll, in lines.</summary>
    private const int WheelVertical = 2;

    /// <summary>The wheel's sideways scroll, in lines.</summary>
    private const int WheelHorizontal = 1;

    /// <summary>The key code of the A key.</summary>
    private const ushort LetterA = 0;

    /// <summary>The key code of the C key.</summary>
    private const ushort LetterC = 8;

    /// <summary>The key code of the Q key.</summary>
    private const ushort LetterQ = 12;

    /// <summary>The key code of the left arrow key.</summary>
    private const ushort LeftArrow = 123;

    /// <summary>The x of the pointer in the window, in points.</summary>
    private const double PointerX = 100;

    /// <summary>The y of the pointer in the window, in points.</summary>
    private const double PointerY = 50;

    /// <summary>How long a pump waits, in milliseconds.</summary>
    private const int PumpMilliseconds = 50;

    /// <summary>The pointer events posted, in order: every button the window reads, the moves, and the other button's events.</summary>
    private static readonly NSEventType[] PointerTypes =
    [
        NSEventType.LeftMouseDown, NSEventType.LeftMouseUp, NSEventType.RightMouseDown, NSEventType.RightMouseUp, NSEventType.MouseMoved,
        NSEventType.LeftMouseDragged, NSEventType.RightMouseDragged, NSEventType.OtherMouseDown, NSEventType.OtherMouseUp, NSEventType.OtherMouseDragged,
    ];

    /// <summary>
    /// The observables that speak only for a key, a button or a wheel. The window server also has the window repaint, change state or
    /// see the pointer move at moments of its own, so the others may speak while any step runs.
    /// </summary>
    private static readonly string[] InputNames =
    [
        nameof(IPlatformWindow.KeyDown), nameof(IPlatformWindow.KeyUp), nameof(IPlatformWindow.TextInput),
        nameof(IPlatformWindow.PointerDown), nameof(IPlatformWindow.PointerUp), nameof(IPlatformWindow.Scrolled),
    ];

    /// <summary>Runs the input steps.</summary>
    /// <param name="report">Receives one line for each step.</param>
    /// <param name="window">The window.</param>
    /// <param name="log">The window's events.</param>
    /// <returns><see langword="true"/> when every step worked.</returns>
    internal static bool Run(TextWriter report, CocoaWindow window, WindowLog log)
    {
        var state = new InputState(window, log);
        var worked = CheckReport.Step(report, "pointer", state, Pointer);
        worked &= CheckReport.Step(report, "middle and back buttons", state, MiddleAndBackButtons);
        worked &= CheckReport.Step(report, "scroll", state, Scroll);
        worked &= CheckReport.Step(report, "pointer exit", state, Exit);
        worked &= CheckReport.Step(report, "unused events", state, Unused);
        worked &= CheckReport.Step(report, "keyboard", state, Keyboard);
        return worked;
    }

    /// <summary>Posts an event to the end of the application's queue and lets the window read it.</summary>
    /// <param name="window">The window.</param>
    /// <param name="posted">The event.</param>
    private static void Post(CocoaWindow window, NSEvent posted)
    {
        NSApplication.SharedApplication.PostEvent(posted);
        window.PumpEvents(PumpMilliseconds);
    }

    /// <summary>Posts a Core Graphics event as an AppKit event.</summary>
    /// <param name="window">The window.</param>
    /// <param name="core">The Core Graphics event.</param>
    private static void Post(CocoaWindow window, CGEvent core)
    {
        using (core)
        {
            using var made = NSEvent.Create(core);
            Post(window, made);
        }
    }

    /// <summary>Posts a mouse event at the pointer's place in the window.</summary>
    /// <param name="window">The window.</param>
    /// <param name="type">The event type.</param>
    private static void Mouse(CocoaWindow window, NSEventType type) =>
        Post(window, NSEvent.MouseEvent(type, new(PointerX, PointerY), (nint)window.NativeHandle));

    /// <summary>Posts a key event.</summary>
    /// <param name="window">The window.</param>
    /// <param name="type">Key down or key up.</param>
    /// <param name="code">The key code.</param>
    /// <param name="flags">The modifier flags.</param>
    /// <param name="typed">The characters the key types.</param>
    private static void PostKey(CocoaWindow window, NSEventType type, ushort code, NSEventModifierMask flags, string typed) =>
        Post(window, NSEvent.KeyEvent(type, CGPoint.Empty, flags, (nint)window.NativeHandle, typed, code));

    /// <summary>Posts a scroll in pixels, as a trackpad sends, or in lines, as a wheel sends.</summary>
    /// <param name="window">The window.</param>
    /// <param name="units">Pixels or lines.</param>
    /// <param name="vertical">The vertical amount.</param>
    /// <param name="horizontal">The sideways amount.</param>
    private static void ScrollBy(CocoaWindow window, CGScrollEventUnit units, int vertical, int horizontal) =>
        Post(window, CGEvent.Scroll(units, vertical, horizontal));

    /// <summary>Checks that the buttons and moves become pointer events at the right place.</summary>
    /// <param name="state">The window and its events.</param>
    /// <returns><see langword="true"/> when the step worked.</returns>
    private static bool Pointer(InputState state)
    {
        var (window, log) = state;
        log.Reports.Clear();
        foreach (var type in PointerTypes)
        {
            Mouse(window, type);
        }

        var down = First<PointerInput>(log, nameof(IPlatformWindow.PointerDown));
        var expectedX = (int)Math.Round(PointerX * window.Scale);
        return log.Count(nameof(IPlatformWindow.PointerDown)) >= 2
            && log.Count(nameof(IPlatformWindow.PointerUp)) >= 2
            && log.Count(nameof(IPlatformWindow.PointerMoved)) >= 2
            && down.Buttons == PointerButtons.Left
            && Math.Abs(down.X - expectedX) <= 1;
    }

    /// <summary>Checks that the middle button is reported and the back button is not.</summary>
    /// <param name="state">The window and its events.</param>
    /// <returns><see langword="true"/> when the step worked.</returns>
    private static bool MiddleAndBackButtons(InputState state)
    {
        state.Log.Reports.Clear();
        OtherButton(state.Window, CGMouseButton.Center);
        OtherButton(state.Window, CGMouseButton.Back);
        return state.Log.Count(nameof(IPlatformWindow.PointerDown)) == 1
            && state.Log.Count(nameof(IPlatformWindow.PointerUp)) == 1
            && First<PointerInput>(state.Log, nameof(IPlatformWindow.PointerDown)).Buttons == PointerButtons.Middle;
    }

    /// <summary>Presses and releases a button past the right one.</summary>
    /// <param name="window">The window.</param>
    /// <param name="button">The button.</param>
    private static void OtherButton(CocoaWindow window, CGMouseButton button)
    {
        Post(window, CGEvent.Mouse(CGEventType.OtherMouseDown, new(PointerX, PointerY), button));
        Post(window, CGEvent.Mouse(CGEventType.OtherMouseUp, new(PointerX, PointerY), button));
    }

    /// <summary>Checks that a trackpad scroll and a wheel scroll are reported.</summary>
    /// <param name="state">The window and its events.</param>
    /// <returns><see langword="true"/> when the step worked.</returns>
    private static bool Scroll(InputState state)
    {
        state.Log.Reports.Clear();
        ScrollBy(state.Window, CGScrollEventUnit.Pixel, TrackpadVertical, TrackpadHorizontal);
        ScrollBy(state.Window, CGScrollEventUnit.Line, WheelVertical, -WheelHorizontal);
        return state.Log.Count(nameof(IPlatformWindow.Scrolled)) >= 1;
    }

    /// <summary>Posts the pointer leaving a tracking area that is not the window's, which the window reads without reporting.</summary>
    /// <param name="state">The window and its events.</param>
    /// <returns><see langword="true"/> when the window read it without failing.</returns>
    private static bool Exit(InputState state)
    {
        Post(state.Window, NSEvent.EnterExitEvent(NSEventType.MouseExited, new(PointerX, PointerY), (nint)state.Window.NativeHandle));
        return true;
    }

    /// <summary>Checks that an event the window has no use for is not taken for input.</summary>
    /// <param name="state">The window and its events.</param>
    /// <returns><see langword="true"/> when no input was reported.</returns>
    private static bool Unused(InputState state)
    {
        state.Log.Reports.Clear();
        Post(state.Window, NSEvent.OtherEvent(SystemDefined, (nint)state.Window.NativeHandle));
        return !state.Log.Reports.Exists(static report => InputNames.Contains(report.Name));
    }

    /// <summary>Checks that keys are reported, that only printing keys type text, and that Command and Q asks once to close.</summary>
    /// <param name="state">The window and its events.</param>
    /// <returns><see langword="true"/> when the step worked.</returns>
    private static bool Keyboard(InputState state)
    {
        var (window, log) = state;
        log.Reports.Clear();
        PostKey(window, NSEventType.KeyDown, LetterA, NSEventModifierMask.None, "a");
        PostKey(window, NSEventType.KeyUp, LetterA, NSEventModifierMask.None, "a");
        var typed = log.Count(nameof(IPlatformWindow.TextInput)) == 1 && First<TypedCharacter>(log, nameof(IPlatformWindow.TextInput)).Character.Value == 'a';
        var keys = First<KeyInput>(log, nameof(IPlatformWindow.KeyDown)).Key == Key.A && log.Count(nameof(IPlatformWindow.KeyUp)) == 1;

        // An arrow key reports a private character, which is not text, and a shortcut types nothing.
        PostKey(window, NSEventType.KeyDown, LeftArrow, NSEventModifierMask.None, "");
        PostKey(window, NSEventType.KeyDown, LetterC, NSEventModifierMask.CommandKeyMask, "c");
        var untyped = log.Count(nameof(IPlatformWindow.TextInput)) == 1 && log.Count(nameof(IPlatformWindow.KeyDown)) == 3;

        PostKey(window, NSEventType.KeyDown, LetterQ, NSEventModifierMask.CommandKeyMask, "q");
        PostKey(window, NSEventType.KeyDown, LetterQ, NSEventModifierMask.CommandKeyMask, "q");
        return typed && keys && untyped && log.Count(nameof(IPlatformWindow.CloseRequested)) == 1;
    }

    /// <summary>Finds the first thing one observable gave.</summary>
    /// <typeparam name="T">What it gives.</typeparam>
    /// <param name="log">The window's log.</param>
    /// <param name="name">The observable's name.</param>
    /// <returns>What it gave, or the default when it gave nothing.</returns>
    private static T? First<T>(WindowLog log, string name) =>
        log.Reports.Find(report => report.Name == name) is { } found ? found.As<T>() : default;

    /// <summary>The window the input steps drive and the events it reported.</summary>
    /// <param name="Window">The window.</param>
    /// <param name="Log">The window's events.</param>
    private sealed record InputState(CocoaWindow Window, WindowLog Log);
}
