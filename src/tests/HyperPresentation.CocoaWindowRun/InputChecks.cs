// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using AppKit;
using CoreGraphics;
using HyperPresentation.Core.Input;
using HyperPresentation.Platform.MacOS.Cocoa;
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

    /// <summary>The button number of the back button.</summary>
    private const CGMouseButton BackButton = (CGMouseButton)3;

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

    /// <summary>Runs the input steps.</summary>
    /// <param name="report">Receives one line for each step.</param>
    /// <param name="window">The window.</param>
    /// <param name="log">The window's events.</param>
    /// <returns><see langword="true"/> when every step worked.</returns>
    internal static bool Run(TextWriter report, CocoaWindow window, WindowEventLog log)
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
        NSApplication.SharedApplication.PostEvent(posted, false);
        window.PumpEvents(PumpMilliseconds);
    }

    /// <summary>Posts a Core Graphics event as an AppKit event.</summary>
    /// <param name="window">The window.</param>
    /// <param name="core">The Core Graphics event.</param>
    private static void Post(CocoaWindow window, CGEvent core)
    {
        using (core)
        {
            Post(window, NSEvent.Create(core)!);
        }
    }

    /// <summary>Posts a mouse event at the pointer's place in the window.</summary>
    /// <param name="window">The window.</param>
    /// <param name="type">The event type.</param>
    private static void Mouse(CocoaWindow window, NSEventType type) =>
        Post(window, NSEvent.MouseEvent(type, new(PointerX, PointerY), 0, 0, (nint)window.NativeHandle, null, 0, 1, 1F));

    /// <summary>Posts a key event.</summary>
    /// <param name="window">The window.</param>
    /// <param name="type">Key down or key up.</param>
    /// <param name="code">The key code.</param>
    /// <param name="flags">The modifier flags.</param>
    /// <param name="typed">The characters the key types.</param>
    private static void PostKey(CocoaWindow window, NSEventType type, ushort code, NSEventModifierMask flags, string typed) =>
        Post(window, NSEvent.KeyEvent(type, CGPoint.Empty, flags, 0, (nint)window.NativeHandle, null, typed, typed, false, code));

    /// <summary>Posts a scroll in pixels, as a trackpad sends, or in lines, as a wheel sends.</summary>
    /// <param name="window">The window.</param>
    /// <param name="units">Pixels or lines.</param>
    /// <param name="vertical">The vertical amount.</param>
    /// <param name="horizontal">The sideways amount.</param>
    private static void ScrollBy(CocoaWindow window, CGScrollEventUnit units, int vertical, int horizontal) =>
        Post(window, new CGEvent(null, units, vertical, horizontal));

    /// <summary>Checks that the buttons and moves become pointer events at the right place.</summary>
    /// <param name="state">The window and its events.</param>
    /// <returns><see langword="true"/> when the step worked.</returns>
    private static bool Pointer(InputState state)
    {
        var (window, log) = state;
        log.Events.Clear();
        foreach (var type in PointerTypes)
        {
            Mouse(window, type);
        }

        var down = log.First(WindowEventKind.PointerDown);
        var expectedX = (int)Math.Round(PointerX * window.Scale);
        return log.Count(WindowEventKind.PointerDown) >= 2
            && log.Count(WindowEventKind.PointerUp) >= 2
            && log.Count(WindowEventKind.PointerMoved) >= 2
            && down.Code == (uint)PointerButtons.Left
            && Math.Abs(down.X - expectedX) <= 1;
    }

    /// <summary>Checks that the middle button is reported and the back button is not.</summary>
    /// <param name="state">The window and its events.</param>
    /// <returns><see langword="true"/> when the step worked.</returns>
    private static bool MiddleAndBackButtons(InputState state)
    {
        state.Log.Events.Clear();
        OtherButton(state.Window, CGMouseButton.Center);
        OtherButton(state.Window, BackButton);
        return state.Log.Count(WindowEventKind.PointerDown) == 1
            && state.Log.Count(WindowEventKind.PointerUp) == 1
            && state.Log.First(WindowEventKind.PointerDown).Code == (uint)PointerButtons.Middle;
    }

    /// <summary>Presses and releases a button past the right one.</summary>
    /// <param name="window">The window.</param>
    /// <param name="button">The button.</param>
    private static void OtherButton(CocoaWindow window, CGMouseButton button)
    {
        Post(window, new CGEvent(null, CGEventType.OtherMouseDown, new(PointerX, PointerY), button));
        Post(window, new CGEvent(null, CGEventType.OtherMouseUp, new(PointerX, PointerY), button));
    }

    /// <summary>Checks that a trackpad scroll and a wheel scroll are reported.</summary>
    /// <param name="state">The window and its events.</param>
    /// <returns><see langword="true"/> when the step worked.</returns>
    private static bool Scroll(InputState state)
    {
        state.Log.Events.Clear();
        ScrollBy(state.Window, CGScrollEventUnit.Pixel, TrackpadVertical, TrackpadHorizontal);
        ScrollBy(state.Window, CGScrollEventUnit.Line, WheelVertical, -WheelHorizontal);
        return state.Log.Count(WindowEventKind.Scrolled) >= 1;
    }

    /// <summary>Posts the pointer leaving a tracking area that is not the window's, which the window reads without reporting.</summary>
    /// <param name="state">The window and its events.</param>
    /// <returns><see langword="true"/> when the window read it without failing.</returns>
    private static bool Exit(InputState state)
    {
        Post(state.Window, NSEvent.EnterExitEvent(NSEventType.MouseExited, new(PointerX, PointerY), 0, 0, (nint)state.Window.NativeHandle, null, 0, 1, 0));
        return true;
    }

    /// <summary>Checks that an event the window has no use for is not reported.</summary>
    /// <param name="state">The window and its events.</param>
    /// <returns><see langword="true"/> when nothing was reported.</returns>
    private static bool Unused(InputState state)
    {
        state.Log.Events.Clear();
        Post(state.Window, NSEvent.OtherEvent(SystemDefined, CGPoint.Empty, 0, 0, (nint)state.Window.NativeHandle, null, 0, 0, 0));
        return state.Log.Events.Count == 0;
    }

    /// <summary>Checks that keys are reported, that only printing keys type text, and that Command and Q asks once to close.</summary>
    /// <param name="state">The window and its events.</param>
    /// <returns><see langword="true"/> when the step worked.</returns>
    private static bool Keyboard(InputState state)
    {
        var (window, log) = state;
        log.Events.Clear();
        PostKey(window, NSEventType.KeyDown, LetterA, 0, "a");
        PostKey(window, NSEventType.KeyUp, LetterA, 0, "a");
        var typed = log.Count(WindowEventKind.TextInput) == 1 && log.First(WindowEventKind.TextInput).Code == 'a';
        var keys = log.First(WindowEventKind.KeyDown).Code == (uint)Key.A && log.Count(WindowEventKind.KeyUp) == 1;

        // An arrow key reports a private character, which is not text, and a shortcut types nothing.
        PostKey(window, NSEventType.KeyDown, LeftArrow, 0, "");
        PostKey(window, NSEventType.KeyDown, LetterC, NSEventModifierMask.CommandKeyMask, "c");
        var untyped = log.Count(WindowEventKind.TextInput) == 1 && log.Count(WindowEventKind.KeyDown) == 3;

        PostKey(window, NSEventType.KeyDown, LetterQ, NSEventModifierMask.CommandKeyMask, "q");
        PostKey(window, NSEventType.KeyDown, LetterQ, NSEventModifierMask.CommandKeyMask, "q");
        return typed && keys && untyped && log.Count(WindowEventKind.CloseRequested) == 1;
    }

    /// <summary>The window the input steps drive and the events it reported.</summary>
    /// <param name="Window">The window.</param>
    /// <param name="Log">The window's events.</param>
    private sealed record InputState(CocoaWindow Window, WindowEventLog Log);
}
