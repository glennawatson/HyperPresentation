// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Sends an X11 window the events a server and the other programs send it, and checks what it reports.</summary>
public sealed class X11WindowEventTests
{
    /// <summary>The X event type of a key press.</summary>
    private const int KeyPress = 2;

    /// <summary>The X event type of a key release.</summary>
    private const int KeyRelease = 3;

    /// <summary>The X event type of a button press.</summary>
    private const int ButtonPress = 4;

    /// <summary>The X event type of a button release.</summary>
    private const int ButtonRelease = 5;

    /// <summary>The X event type of a pointer move.</summary>
    private const int Motion = 6;

    /// <summary>The X event type of an expose.</summary>
    private const int Expose = 12;

    /// <summary>The X event type of a map notification, which the window ignores.</summary>
    private const int MapNotify = 19;

    /// <summary>The key code of the Return key on the usual keyboard map.</summary>
    private const uint ReturnCode = 36;

    /// <summary>The key code of a letter key on the usual keyboard map.</summary>
    private const uint LetterCode = 38;

    /// <summary>The key code of the left Shift key on the usual keyboard map.</summary>
    private const uint ShiftCode = 50;

    /// <summary>The state bit of Control.</summary>
    private const uint ControlState = 4;

    /// <summary>The state bit of the left button.</summary>
    private const uint LeftButtonState = 0x100;

    /// <summary>The pointer's x in the events.</summary>
    private const int PointerX = 31;

    /// <summary>The pointer's y in the events.</summary>
    private const int PointerY = 47;

    /// <summary>The number of events reported when a letter key goes down: the key and its text.</summary>
    private const int KeyAndText = 2;

    /// <summary>The number of events two presses and two releases, or three keys and the marker, come to.</summary>
    private const int FourEvents = 4;

    /// <summary>The width a server reports.</summary>
    private const int ReportedWidth = 320;

    /// <summary>The height a server reports.</summary>
    private const int ReportedHeight = 240;

    /// <summary>The button number of the wheel turning up.</summary>
    private const uint WheelUp = 4;

    /// <summary>The button number of a button the app has no use for.</summary>
    private const uint ExtraButton = 8;

    /// <summary>Verifies the root window changing is told as the displays changing, and the window hears the system.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RootConfigured_TellsOfTheDisplays()
    {
        // The window's monitor must not reach the machine's own system bus.
        using var system = new EnvironmentVariableScope("DBUS_SYSTEM_BUS_ADDRESS", "unix:path=/nonexistent/bus");
        using var harness = await X11WindowHarness.StartAsync();
        var monitor = harness.Window.SystemMonitor;

        harness.Peer.SendRootConfigured();
        var told = harness.PumpUntil(() => harness.Events.Any(static found => found.Kind == WindowEventKind.DisplaysChanged));

        await Assert.That(told).IsTrue();
        await Assert.That(harness.Window.SystemMonitor).IsSameReferenceAs(monitor);
    }

    /// <summary>Verifies the close message of the window manager is reported as a close request.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CloseMessage_IsACloseRequest()
    {
        using var harness = await X11WindowHarness.StartAsync();
        var close = harness.Peer.Atom("WM_DELETE_WINDOW");

        harness.Peer.SendMessage((nint)harness.Window.NativeHandle, new("WM_PROTOCOLS", close, 0, 0, 0, 0));

        await Assert.That(harness.Flush()).IsTrue();
        await Assert.That(harness.Events[0]).IsEqualTo(Reported(WindowEventKind.CloseRequested, 0, 0, 0, 0));
    }

    /// <summary>Verifies a message the window does not know is ignored.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnknownMessageAndEvent_AreIgnored()
    {
        using var harness = await X11WindowHarness.StartAsync();
        var target = (nint)harness.Window.NativeHandle;

        harness.Peer.SendMessage(target, new("WM_PROTOCOLS", 0, 0, 0, 0, 0));
        harness.Peer.SendPlain(target, MapNotify);

        await Assert.That(harness.Flush()).IsTrue();
        await Assert.That(harness.Events.Count).IsEqualTo(1);
        await Assert.That(harness.Events[0].Kind).IsEqualTo(WindowEventKind.PointerLeft);
    }

    /// <summary>Verifies a size change from the server resizes the window and the app is told.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Configure_ResizesTheWindow()
    {
        using var harness = await X11WindowHarness.StartAsync();

        harness.Peer.SendConfigure((nint)harness.Window.NativeHandle, ReportedWidth, ReportedHeight);

        await Assert.That(harness.Flush()).IsTrue();
        await Assert.That(harness.Events[0]).IsEqualTo(Reported(WindowEventKind.Resized, ReportedWidth, ReportedHeight, 0, 0));
        await Assert.That(harness.Window.ClientSize.Width).IsEqualTo(ReportedWidth);
        await Assert.That(harness.Window.ClientSize.Height).IsEqualTo(ReportedHeight);
    }

    /// <summary>Verifies an expose is reported.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Expose_IsReported()
    {
        using var harness = await X11WindowHarness.StartAsync();

        harness.Peer.SendPlain((nint)harness.Window.NativeHandle, Expose);

        await Assert.That(harness.Flush()).IsTrue();
        await Assert.That(harness.Events[0]).IsEqualTo(Reported(WindowEventKind.Exposed, 0, 0, 0, 0));
    }

    /// <summary>Verifies a pointer move reports its place, the buttons held and the modifiers.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Motion_ReportsPlaceButtonsAndModifiers()
    {
        using var harness = await X11WindowHarness.StartAsync();

        harness.Peer.SendInput((nint)harness.Window.NativeHandle, new(Motion, PointerX, PointerY, ControlState | LeftButtonState, 0));

        await Assert.That(harness.Flush()).IsTrue();
        await Assert.That(harness.Events[0]).IsEqualTo(Reported(WindowEventKind.PointerMoved, PointerX, PointerY, (uint)PointerButtons.Left, (uint)KeyModifiers.Control));
    }

    /// <summary>Verifies buttons go down and up, the wheel scrolls once, and extra buttons are left out.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Buttons_AndWheel_AreReported()
    {
        using var harness = await X11WindowHarness.StartAsync();
        var target = (nint)harness.Window.NativeHandle;

        harness.Peer.SendInput(target, new(ButtonPress, PointerX, PointerY, ControlState, 1));
        harness.Peer.SendInput(target, new(ButtonRelease, PointerX, PointerY, 0, 1));
        harness.Peer.SendInput(target, new(ButtonPress, PointerX, PointerY, 0, WheelUp));
        harness.Peer.SendInput(target, new(ButtonRelease, PointerX, PointerY, 0, WheelUp));
        harness.Peer.SendInput(target, new(ButtonPress, PointerX, PointerY, 0, ExtraButton));

        await Assert.That(harness.Flush()).IsTrue();
        await Assert.That(harness.Events.Count).IsEqualTo(FourEvents);
        await Assert.That(harness.Events[0]).IsEqualTo(Reported(WindowEventKind.PointerDown, PointerX, PointerY, (uint)PointerButtons.Left, (uint)KeyModifiers.Control));
        await Assert.That(harness.Events[1]).IsEqualTo(Reported(WindowEventKind.PointerUp, PointerX, PointerY, (uint)PointerButtons.Left, 0));
        await Assert.That(harness.Events[KeyAndText]).IsEqualTo(Reported(WindowEventKind.Scrolled, 0, WindowEvent.ScrollNotch, 0, 0));
    }

    /// <summary>Verifies a key that types a letter reports the key and then the text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Key_TypingALetter_ReportsTheKeyAndTheText()
    {
        using var harness = await X11WindowHarness.StartAsync();
        var target = (nint)harness.Window.NativeHandle;

        harness.Peer.SendInput(target, new(KeyPress, PointerX, PointerY, 0, LetterCode));
        harness.Peer.SendInput(target, new(KeyRelease, PointerX, PointerY, 0, LetterCode));

        await Assert.That(harness.Flush()).IsTrue();
        await Assert.That(harness.Events[0].Kind).IsEqualTo(WindowEventKind.KeyDown);
        await Assert.That(harness.Events[1].Kind).IsEqualTo(WindowEventKind.TextInput);
        await Assert.That(harness.Events[1].X).IsEqualTo(PointerX);
        await Assert.That(harness.Events[1].Code).IsNotEqualTo(0U);
        await Assert.That(harness.Events[KeyAndText].Kind).IsEqualTo(WindowEventKind.KeyUp);
    }

    /// <summary>Verifies a shortcut with Control reports the key but types nothing, and a key with no character types nothing either.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Key_WithControlOrWithoutACharacter_TypesNothing()
    {
        using var harness = await X11WindowHarness.StartAsync();
        var target = (nint)harness.Window.NativeHandle;

        harness.Peer.SendInput(target, new(KeyPress, PointerX, PointerY, ControlState, LetterCode));
        harness.Peer.SendInput(target, new(KeyPress, PointerX, PointerY, 0, ShiftCode));
        harness.Peer.SendInput(target, new(KeyPress, PointerX, PointerY, 0, ReturnCode));

        await Assert.That(harness.Flush()).IsTrue();
        await Assert.That(harness.Events.Count).IsEqualTo(FourEvents);
        await Assert.That(harness.Events[0].Held).IsEqualTo(KeyModifiers.Control);
        await Assert.That(harness.Events[1].Kind).IsEqualTo(WindowEventKind.KeyDown);
        await Assert.That(harness.Events[KeyAndText].Key).IsEqualTo(Key.Enter);
    }

    /// <summary>Verifies a key press of no key sent by another program types nothing and leaves the window working.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Key_OfNoKeySentByAnotherProgram_TypesNothing()
    {
        using var harness = await X11WindowHarness.StartAsync();
        var target = (nint)harness.Window.NativeHandle;

        harness.Peer.SendInput(target, new(KeyPress, PointerX, PointerY, 0, 0));
        harness.Peer.SendInput(target, new(KeyPress, PointerX, PointerY, 0, LetterCode));

        await Assert.That(harness.Flush()).IsTrue();
        await Assert.That(harness.Events.Count(static e => e.Kind == WindowEventKind.TextInput)).IsEqualTo(1);
    }

    /// <summary>Builds the event a test expects the window to report.</summary>
    /// <param name="kind">The kind.</param>
    /// <param name="x">The x value.</param>
    /// <param name="y">The y value.</param>
    /// <param name="code">The code.</param>
    /// <param name="modifiers">The modifiers.</param>
    /// <returns>The event.</returns>
    private static WindowEvent Reported(WindowEventKind kind, int x, int y, uint code, uint modifiers) => new(kind, x, y, code, modifiers);
}
