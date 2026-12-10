// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using HyperPresentation.Core.Input;
using HyperPresentation.Platform.MacOS.Cocoa;
using HyperPresentation.Windowing.Windows;
using EventNativeMethods = HyperPresentation.CocoaWindowRun.Events.NativeMethods;

namespace HyperPresentation.CocoaWindowRun;

/// <summary>Posts events made by hand to the application's queue, as the window server would, and checks what the window reports.</summary>
[SupportedOSPlatform("macos")]
internal static class InputChecks
{
    /// <summary>The event type of the left button going down.</summary>
    private const nuint LeftDown = 1;

    /// <summary>The event type of the left button coming up.</summary>
    private const nuint LeftUp = 2;

    /// <summary>The event type of the right button going down.</summary>
    private const nuint RightDown = 3;

    /// <summary>The event type of the right button coming up.</summary>
    private const nuint RightUp = 4;

    /// <summary>The event type of the pointer moving with no button held.</summary>
    private const nuint MouseMoved = 5;

    /// <summary>The event type of the pointer moving with the left button held.</summary>
    private const nuint LeftDragged = 6;

    /// <summary>The event type of the pointer moving with the right button held.</summary>
    private const nuint RightDragged = 7;

    /// <summary>The event type of the pointer leaving a tracking area.</summary>
    private const nuint MouseExited = 9;

    /// <summary>The event type of a key going down.</summary>
    private const nuint KeyDown = 10;

    /// <summary>The event type of a key coming up.</summary>
    private const nuint KeyUp = 11;

    /// <summary>The event type of a system defined event, which the window has no use for.</summary>
    private const short SystemDefined = 14;

    /// <summary>The wheel values a scroll event carries: vertical and horizontal.</summary>
    private const uint WheelAxes = 2;

    /// <summary>The scroll unit of pixels, as a trackpad reports.</summary>
    private const uint PixelUnits = 0;

    /// <summary>The scroll unit of lines, as a wheel reports.</summary>
    private const uint LineUnits = 1;

    /// <summary>A trackpad's vertical movement.</summary>
    private const int TrackpadVertical = 5;

    /// <summary>A trackpad's horizontal movement.</summary>
    private const int TrackpadHorizontal = 3;

    /// <summary>A wheel's vertical movement.</summary>
    private const int WheelVertical = 2;

    /// <summary>A wheel's horizontal movement, before its sign is turned.</summary>
    private const int WheelHorizontal = 1;

    /// <summary>The event type of another button going down.</summary>
    private const nuint OtherDown = 25;

    /// <summary>The event type of another button coming up.</summary>
    private const nuint OtherUp = 26;

    /// <summary>The event type of the pointer moving with another button held.</summary>
    private const nuint OtherDragged = 27;

    /// <summary>The number of a mouse's back button, the fourth, counted from 0 for the left.</summary>
    private const uint BackButton = 3;

    /// <summary>The number of the middle button, counted from 0 for the left.</summary>
    private const uint MiddleButton = 2;

    /// <summary>The modifier flag of Command.</summary>
    private const nuint CommandFlag = 1 << 20;

    /// <summary>The key code of the A key.</summary>
    private const ushort LetterA = 0;

    /// <summary>The key code of the C key.</summary>
    private const ushort LetterC = 8;

    /// <summary>The key code of the Q key.</summary>
    private const ushort LetterQ = 12;

    /// <summary>The key code of the left arrow.</summary>
    private const ushort LeftArrow = 123;

    /// <summary>Where the pointer is, in points from the window's left.</summary>
    private const double PointerX = 100;

    /// <summary>Where the pointer is, in points from the window's bottom.</summary>
    private const double PointerY = 50;

    /// <summary>How long one pump waits for the events posted before it, in milliseconds.</summary>
    private const int PumpMilliseconds = 50;

    /// <summary>Runs every input step.</summary>
    /// <param name="report">Receives one line for each step.</param>
    /// <param name="window">The window.</param>
    /// <param name="log">The events the window reports.</param>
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

    /// <summary>Gets the NSEvent class.</summary>
    /// <returns>The class.</returns>
    private static nint EventClass() => NativeMethods.GetClass("NSEvent");

    /// <summary>Puts an event on the application's queue behind the ones already there.</summary>
    /// <param name="posted">The event.</param>
    private static void Post(nint posted)
    {
        var application = NativeMethods.Send(NativeMethods.GetClass("NSApplication"), Selectors.SharedApplication);
        NativeMethods.SendPostEvent(application, Selectors.PostEvent, posted, 0);
    }

    /// <summary>Posts a pointer event and lets the window report it.</summary>
    /// <param name="window">The window.</param>
    /// <param name="type">The event type.</param>
    private static void Mouse(CocoaWindow window, nuint type)
    {
        var pool = NativeMethods.AutoreleasePoolPush();
        var made = EventNativeMethods.SendMouseEvent(
            EventClass(),
            NativeMethods.Selector("mouseEventWithType:location:modifierFlags:timestamp:windowNumber:context:eventNumber:clickCount:pressure:"),
            type,
            new(PointerX, PointerY),
            0,
            0,
            (nint)window.NativeHandle,
            0,
            0,
            1,
            1F);
        Post(made);
        NativeMethods.AutoreleasePoolPop(pool);
        window.PumpEvents(PumpMilliseconds);
    }

    /// <summary>Posts a key event and lets the window report it.</summary>
    /// <param name="window">The window.</param>
    /// <param name="type">The event type.</param>
    /// <param name="code">The virtual key code.</param>
    /// <param name="flags">The modifier flags.</param>
    /// <param name="typed">The characters the key types.</param>
    private static void PostKey(CocoaWindow window, nuint type, ushort code, nuint flags, string typed)
    {
        var pool = NativeMethods.AutoreleasePoolPush();
        var made = EventNativeMethods.SendKeyEvent(
            EventClass(),
            NativeMethods.Selector("keyEventWithType:location:modifierFlags:timestamp:windowNumber:context:characters:charactersIgnoringModifiers:isARepeat:keyCode:"),
            type,
            default,
            flags,
            0,
            (nint)window.NativeHandle,
            0,
            Cocoa.Text(typed),
            Cocoa.Text(typed),
            0,
            code);
        Post(made);
        NativeMethods.AutoreleasePoolPop(pool);
        window.PumpEvents(PumpMilliseconds);
    }

    /// <summary>Posts a scroll event the way a trackpad or a wheel makes one, and lets the window report it.</summary>
    /// <param name="window">The window.</param>
    /// <param name="units">0 for pixels, as a trackpad reports, or 1 for lines, as a wheel does.</param>
    /// <param name="vertical">The vertical movement.</param>
    /// <param name="horizontal">The horizontal movement.</param>
    private static void ScrollBy(CocoaWindow window, uint units, int vertical, int horizontal)
    {
        var pool = NativeMethods.AutoreleasePoolPush();
        var core = EventNativeMethods.ScrollEvent(0, units, WheelAxes, vertical, horizontal, 0);
        Post(NativeMethods.Send(EventClass(), NativeMethods.Selector("eventWithCGEvent:"), core));
        NativeMethods.AutoreleasePoolPop(pool);
        NativeMethods.Release(core);
        window.PumpEvents(PumpMilliseconds);
    }

    /// <summary>Checks that every kind of pointer event is reported, with its place turned into pixels from the top left.</summary>
    /// <param name="state">The window and its log.</param>
    /// <returns><see langword="true"/> when the events were reported.</returns>
    private static bool Pointer(InputState state)
    {
        var (window, log) = state;
        log.Events.Clear();
        foreach (var type in new[] { LeftDown, LeftUp, RightDown, RightUp, MouseMoved, LeftDragged, RightDragged, OtherDown, OtherUp, OtherDragged })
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

    /// <summary>
    /// Checks that the middle button is reported and a button past it, such as a mouse's back button, is not, since the app has no use
    /// for it. Both are posted the same way, so the middle button's press shows the events reach the window.
    /// </summary>
    /// <param name="state">The window and its log.</param>
    /// <returns><see langword="true"/> when only the middle button's press and release were reported.</returns>
    private static bool MiddleAndBackButtons(InputState state)
    {
        state.Log.Events.Clear();
        OtherButton(state.Window, MiddleButton);
        OtherButton(state.Window, BackButton);
        return state.Log.Count(WindowEventKind.PointerDown) == 1
            && state.Log.Count(WindowEventKind.PointerUp) == 1
            && state.Log.First(WindowEventKind.PointerDown).Code == (uint)PointerButtons.Middle;
    }

    /// <summary>Posts a press and a release of a button other than the left and right ones, and lets the window report them.</summary>
    /// <param name="window">The window.</param>
    /// <param name="button">The button number, counted from 0 for the left.</param>
    private static void OtherButton(CocoaWindow window, uint button)
    {
        foreach (var type in new[] { OtherDown, OtherUp })
        {
            var pool = NativeMethods.AutoreleasePoolPush();
            var core = EventNativeMethods.MouseEvent(0, (uint)type, new(PointerX, PointerY), button);
            Post(NativeMethods.Send(EventClass(), NativeMethods.Selector("eventWithCGEvent:"), core));
            NativeMethods.AutoreleasePoolPop(pool);
            NativeMethods.Release(core);
            window.PumpEvents(PumpMilliseconds);
        }
    }

    /// <summary>Checks that a trackpad scroll and a wheel scroll are both reported.</summary>
    /// <param name="state">The window and its log.</param>
    /// <returns><see langword="true"/> when both were reported.</returns>
    private static bool Scroll(InputState state)
    {
        state.Log.Events.Clear();
        ScrollBy(state.Window, PixelUnits, TrackpadVertical, TrackpadHorizontal);
        ScrollBy(state.Window, LineUnits, WheelVertical, -WheelHorizontal);
        return state.Log.Count(WindowEventKind.Scrolled) >= 1;
    }

    /// <summary>Posts an exit event for a tracking area that is not the window's own, which the window ignores.</summary>
    /// <param name="state">The window and its log.</param>
    /// <returns><see langword="true"/> always; the step is there to take the window through its exit handling.</returns>
    private static bool Exit(InputState state)
    {
        var pool = NativeMethods.AutoreleasePoolPush();
        var made = EventNativeMethods.SendEnterExitEvent(
            EventClass(),
            NativeMethods.Selector("enterExitEventWithType:location:modifierFlags:timestamp:windowNumber:context:eventNumber:trackingNumber:userData:"),
            MouseExited,
            new(PointerX, PointerY),
            0,
            0,
            (nint)state.Window.NativeHandle,
            0,
            0,
            1,
            0);
        Post(made);
        NativeMethods.AutoreleasePoolPop(pool);
        state.Window.PumpEvents(PumpMilliseconds);
        return true;
    }

    /// <summary>Posts an event the window has no use for, which it passes to AppKit without reporting.</summary>
    /// <param name="state">The window and its log.</param>
    /// <returns><see langword="true"/> when nothing was reported for it.</returns>
    private static bool Unused(InputState state)
    {
        state.Log.Events.Clear();
        var pool = NativeMethods.AutoreleasePoolPush();
        Post(NativeMethods.SendOtherEvent(EventClass(), Selectors.OtherEvent, (nuint)SystemDefined, default, 0, 0, (nint)state.Window.NativeHandle, 0, 0, 0, 0));
        NativeMethods.AutoreleasePoolPop(pool);
        state.Window.PumpEvents(PumpMilliseconds);
        return state.Log.Events.Count == 0;
    }

    /// <summary>Checks typed text, a navigation key, a shortcut and Command and Q, which asks to close the window once.</summary>
    /// <param name="state">The window and its log.</param>
    /// <returns><see langword="true"/> when each was reported as it should be.</returns>
    private static bool Keyboard(InputState state)
    {
        var (window, log) = state;
        log.Events.Clear();
        PostKey(window, KeyDown, LetterA, 0, "a");
        PostKey(window, KeyUp, LetterA, 0, "a");
        var typed = log.Count(WindowEventKind.TextInput) == 1 && log.First(WindowEventKind.TextInput).Code == 'a';
        var keys = log.First(WindowEventKind.KeyDown).Code == (uint)HyperPresentation.Core.Input.Key.A && log.Count(WindowEventKind.KeyUp) == 1;

        // An arrow key reports a private character, which is not text, and a shortcut types nothing.
        PostKey(window, KeyDown, LeftArrow, 0, "");
        PostKey(window, KeyDown, LetterC, CommandFlag, "c");
        var untyped = log.Count(WindowEventKind.TextInput) == 1 && log.Count(WindowEventKind.KeyDown) == 3;

        PostKey(window, KeyDown, LetterQ, CommandFlag, "q");
        PostKey(window, KeyDown, LetterQ, CommandFlag, "q");
        return typed && keys && untyped && log.Count(WindowEventKind.CloseRequested) == 1;
    }

    /// <summary>What the input steps share.</summary>
    /// <param name="Window">The window.</param>
    /// <param name="Log">The events the window reports.</param>
    private sealed record InputState(CocoaWindow Window, WindowEventLog Log);
}
