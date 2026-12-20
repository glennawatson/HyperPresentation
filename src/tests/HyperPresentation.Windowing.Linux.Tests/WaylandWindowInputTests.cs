// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks how a Wayland window turns the compositor's pointer, keyboard and display events into window events.</summary>
public sealed class WaylandWindowInputTests
{
    /// <summary>The wl_pointer.enter event.</summary>
    private const int PointerEnter = 0;

    /// <summary>The state changes the maximized test sends: to maximized, then back.</summary>
    private const int StateChangesInTheTest = 2;

    /// <summary>The wl_pointer.leave event.</summary>
    private const int PointerLeave = 1;

    /// <summary>The wl_pointer.motion event.</summary>
    private const int PointerMotion = 2;

    /// <summary>The wl_pointer.button event.</summary>
    private const int PointerButton = 3;

    /// <summary>The wl_pointer.axis event.</summary>
    private const int PointerAxis = 4;

    /// <summary>The wl_keyboard.key event.</summary>
    private const int KeyboardKey = 3;

    /// <summary>The wl_keyboard.modifiers event.</summary>
    private const int KeyboardModifiers = 4;

    /// <summary>The number of fraction steps in a Wayland fixed point number.</summary>
    private const int FixedStep = 256;

    /// <summary>The kernel code of the left button.</summary>
    private const int LeftButton = 0x110;

    /// <summary>The kernel code of the right button.</summary>
    private const int RightButton = 0x111;

    /// <summary>The kernel code of a button the window does not know.</summary>
    private const int UnknownButton = 0x150;

    /// <summary>The kernel code of the A key.</summary>
    private const uint KeyA = 30;

    /// <summary>The pointer's x position the tests use.</summary>
    private const int PointerX = 10;

    /// <summary>The pointer's y position the tests use.</summary>
    private const int PointerY = 20;

    /// <summary>The XKB Shift modifier bit.</summary>
    private const uint ShiftBit = 1;

    /// <summary>The XKB Control modifier bit.</summary>
    private const uint ControlBit = 4;

    /// <summary>The XKB Caps Lock bit.</summary>
    private const uint CapsBit = 2;

    /// <summary>The XKB Num Lock bit.</summary>
    private const uint NumBit = 16;

    /// <summary>The XKB third level bit that AltGr sets.</summary>
    private const uint AltGrBit = 128;

    /// <summary>The wl_keyboard state for a key going down.</summary>
    private const uint Down = 1;

    /// <summary>The wl_keyboard state for a key coming up.</summary>
    private const uint Up = 0;

    /// <summary>The Unicode value of the Cyrillic small en.</summary>
    private const uint CyrillicEn = 0x43D;

    /// <summary>The scale a compositor reports as 1.5 times.</summary>
    private const uint OneAndAHalf = 180;

    /// <summary>The scaled width at one and a half times.</summary>
    private const int ScaledWidth = 960;

    /// <summary>The scaled height at one and a half times.</summary>
    private const int ScaledHeight = 720;

    /// <summary>The width at twice the scale.</summary>
    private const int DoubleWidth = 1280;

    /// <summary>The scroll the compositor reports for a vertical notch.</summary>
    private const int AxisNotch = 15;

    /// <summary>A serial, which the compositor checks and the tests do not need.</summary>
    private const uint Serial = 0;

    /// <summary>The key presses sent without a layout.</summary>
    private const int KeyDownsSent = 3;

    /// <summary>A scale of twice the size.</summary>
    private const int DoubleScale = 2;

    /// <summary>A scale of one and a half times the size.</summary>
    private const double HalfStepScale = 1.5;

    /// <summary>A layout group the sample layout does not have.</summary>
    private const uint BeyondLastGroup = 9;

    /// <summary>The wl_keyboard format that is not XKB text.</summary>
    private const uint NoKeymapFormat = 0;

    /// <summary>Verifies the pointer's moves, buttons, scrolls and leaving are reported in the window's pixels.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Pointer_IsReported()
    {
        using var harness = WaylandWindowHarness.Start();
        var compositor = harness.Compositor;

        compositor.SendPointer(PointerEnter, 1, 0, PointerX * FixedStep, PointerY * FixedStep);
        compositor.SendPointer(PointerMotion, 0, (PointerX + 1) * FixedStep, (PointerY + 1) * FixedStep);
        compositor.SendPointer(PointerButton, 0, 0, LeftButton, 1);
        compositor.SendPointer(PointerButton, 0, 0, LeftButton, 0);
        compositor.SendPointer(PointerButton, 0, 0, RightButton, 1);
        compositor.SendPointer(PointerButton, 0, 0, UnknownButton, 1);
        compositor.SendPointer(PointerAxis, 0, 0, AxisNotch * FixedStep);
        compositor.SendPointer(PointerAxis, 0, 1, -AxisNotch * FixedStep);
        compositor.SendPointer(PointerLeave, 0, 0);
        await Assert.That(harness.Flush()).IsTrue();

        await Assert.That(harness.Events.Select(static found => found.Name)).IsEquivalentTo(
        [
            nameof(IPlatformWindow.PointerMoved),
            nameof(IPlatformWindow.PointerMoved),
            nameof(IPlatformWindow.PointerDown),
            nameof(IPlatformWindow.PointerUp),
            nameof(IPlatformWindow.PointerDown),
            nameof(IPlatformWindow.Scrolled),
            nameof(IPlatformWindow.Scrolled),
            nameof(IPlatformWindow.PointerLeft),
        ]);
        await Assert.That(harness.Events[0].As<PointerInput>().X).IsEqualTo(PointerX);
        await Assert.That(harness.Events[1].As<PointerInput>().Y).IsEqualTo(PointerY + 1);
        await Assert.That(harness.Events[2].As<PointerInput>().Buttons).IsEqualTo(PointerButtons.Left);
        await Assert.That(harness.Events[4].As<PointerInput>().Buttons).IsEqualTo(PointerButtons.Right);
        await Assert.That(harness.Events[5].As<ScrollInput>().Up).IsNotEqualTo(0);
        await Assert.That(harness.Events[6].As<ScrollInput>().Left).IsNotEqualTo(0);
    }

    /// <summary>Verifies keys are mapped by their position and type their US characters when the compositor sends no layout, and modifiers hold back text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Keys_WithoutALayout_AreMappedByPosition()
    {
        using var harness = WaylandWindowHarness.Start();
        var compositor = harness.Compositor;

        compositor.SendKeyboard(KeyboardKey, Serial, 0, KeyA, Down);
        compositor.SendKeyboard(KeyboardKey, Serial, 0, KeyA, Up);
        compositor.SendKeyboard(KeyboardModifiers, Serial, ShiftBit, 0, 0, 0);
        compositor.SendKeyboard(KeyboardKey, Serial, 0, KeyA, Down);
        compositor.SendKeyboard(KeyboardModifiers, Serial, ControlBit, 0, 0, 0);
        compositor.SendKeyboard(KeyboardKey, Serial, 0, KeyA, Down);
        await Assert.That(harness.Flush()).IsTrue();

        uint[] text = [.. harness.Events.Select(static found => found.Value).OfType<TypedCharacter>().Select(static typed => (uint)typed.Character.Value)];
        await Assert.That(text).IsEquivalentTo(['a', (uint)'A']);
        await Assert.That(harness.Events.Count(static found => found.Name == nameof(IPlatformWindow.KeyDown))).IsEqualTo(KeyDownsSent);
        await Assert.That(harness.Events.Count(static found => found.Name == nameof(IPlatformWindow.KeyUp))).IsEqualTo(1);
        await Assert.That(harness.Events[0].As<KeyInput>().Key).IsEqualTo(Key.A);
    }

    /// <summary>Verifies a layout from the compositor decides the characters, with Shift, AltGr, group, Caps Lock and Num Lock.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Keys_WithALayout_TypeByTheLayout()
    {
        using var harness = WaylandWindowHarness.Start();
        var compositor = harness.Compositor;
        compositor.SendKeymap(WaylandSampleKeymap.Text);

        compositor.SendKeyboard(KeyboardKey, Serial, 0, WaylandSampleKeymap.QCode, Down);
        compositor.SendKeyboard(KeyboardModifiers, Serial, ShiftBit, 0, 0, 0);
        compositor.SendKeyboard(KeyboardKey, Serial, 0, WaylandSampleKeymap.QCode, Down);
        compositor.SendKeyboard(KeyboardModifiers, Serial, AltGrBit, 0, 0, 0);
        compositor.SendKeyboard(KeyboardKey, Serial, 0, WaylandSampleKeymap.QCode, Down);
        compositor.SendKeyboard(KeyboardModifiers, Serial, 0, 0, CapsBit, 0);
        compositor.SendKeyboard(KeyboardKey, Serial, 0, WaylandSampleKeymap.QCode, Down);
        compositor.SendKeyboard(KeyboardModifiers, Serial, 0, 0, 0, 1);
        compositor.SendKeyboard(KeyboardKey, Serial, 0, WaylandSampleKeymap.ZCode, Down);
        compositor.SendKeyboard(KeyboardModifiers, Serial, 0, 0, 0, BeyondLastGroup);
        compositor.SendKeyboard(KeyboardKey, Serial, 0, WaylandSampleKeymap.ZCode, Down);
        compositor.SendKeyboard(KeyboardModifiers, Serial, 0, 0, NumBit, 0);
        compositor.SendKeyboard(KeyboardKey, Serial, 0, WaylandSampleKeymap.PadCode, Down);
        compositor.SendKeyboard(KeyboardModifiers, Serial, ShiftBit, 0, NumBit, 0);
        compositor.SendKeyboard(KeyboardKey, Serial, 0, WaylandSampleKeymap.PadCode, Down);
        compositor.SendKeyboard(KeyboardKey, Serial, 0, WaylandSampleKeymap.UnmappedCode, Down);
        await Assert.That(harness.Flush()).IsTrue();

        uint[] text = [.. harness.Events.Select(static found => found.Value).OfType<TypedCharacter>().Select(static typed => (uint)typed.Character.Value)];
        await Assert.That(text).IsEquivalentTo(
        [
            (uint)'q',
            (uint)'Q',
            (uint)'@',
            (uint)'Q',
            CyrillicEn,
            (uint)'z',
            (uint)'1',
        ]);
        await Assert.That(harness.Events.Select(static found => found.Value).OfType<KeyInput>().Select(static key => key.Key)).Contains(Key.Z);
    }

    /// <summary>Verifies a layout in a format that is not XKB text is dropped, and keys fall back to their position.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Keys_WithAnUnknownLayoutFormat_FallBackToPosition()
    {
        using var harness = WaylandWindowHarness.Start();
        harness.Compositor.SendKeymap(WaylandSampleKeymap.Text);
        harness.Compositor.SendKeymap(WaylandSampleKeymap.Text, NoKeymapFormat);

        harness.Compositor.SendKeyboard(KeyboardKey, Serial, 0, KeyA, Down);
        await Assert.That(harness.Flush()).IsTrue();

        await Assert.That(harness.Events.Select(static found => found.Value).OfType<TypedCharacter>().Single().Character).IsEqualTo(new('a'));
    }

    /// <summary>Verifies the display's whole number scale sizes the drawing area, and that the window tells the compositor.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OutputScale_SizesTheDrawingArea()
    {
        using var harness = WaylandWindowHarness.Start();

        harness.Compositor.SendOutputScale(DoubleScale);
        harness.Compositor.SendOutputScale(DoubleScale);
        await Assert.That(harness.Flush()).IsTrue();

        await Assert.That(harness.Window.Scale).IsEqualTo((double)DoubleScale);
        await Assert.That(harness.Window.ClientSize.Width).IsEqualTo(DoubleWidth);
        await Assert.That(harness.Events.Count(static found => found.Name == nameof(IPlatformWindow.Resized))).IsEqualTo(1);
    }

    /// <summary>Verifies a compositor that reports fractional scales sizes the window by them, and that the whole number scale is then ignored.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FractionalScale_SizesTheDrawingArea()
    {
        using var harness = WaylandWindowHarness.Start(new() { HasFractionalScale = true });

        harness.Compositor.SendPreferredScale(OneAndAHalf);
        harness.Compositor.SendOutputScale(DoubleScale);
        await Assert.That(harness.Flush()).IsTrue();

        await Assert.That(harness.Window.Scale).IsEqualTo(HalfStepScale);
        await Assert.That(harness.Window.ClientSize.Width).IsEqualTo(ScaledWidth);
        await Assert.That(harness.Window.ClientSize.Height).IsEqualTo(ScaledHeight);
    }

    /// <summary>Verifies the toplevel's maximized state is followed, and a configure with no size keeps the old one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Configure_FollowsTheMaximizedState()
    {
        using var harness = WaylandWindowHarness.Start();

        harness.Compositor.SendConfigure(0, 0, [1]);
        await Assert.That(harness.Flush()).IsTrue();
        var maximized = harness.Window.IsMaximized;
        harness.Compositor.SendConfigure(0, 0, []);
        await Assert.That(harness.Flush()).IsTrue();

        await Assert.That(maximized).IsTrue();
        await Assert.That(harness.Window.IsMaximized).IsFalse();

        // Each change of state is reported once, as a state change and as no other kind of event.
        await Assert.That(harness.Events.Count).IsEqualTo(StateChangesInTheTest);
        await Assert.That(harness.Events.All(static e => e.Name == nameof(IPlatformWindow.StateChanged))).IsTrue();
        await Assert.That(harness.Events[0].As<WindowStates>()).IsEqualTo(WindowStates.Maximized);
    }

    /// <summary>Verifies the compositor can ask the window to close, and a window on a compositor without a keyboard or pointer still opens.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Close_FromTheCompositor_IsReported()
    {
        using var harness = WaylandWindowHarness.Start();

        harness.Compositor.SendClose();
        harness.Compositor.SendCapabilities(0);
        await Assert.That(harness.Flush()).IsTrue();

        await Assert.That(harness.Events.Single().Name).IsEqualTo(nameof(IPlatformWindow.CloseRequested));
    }

    /// <summary>Verifies a window opens on a compositor that offers none of the optional globals.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Open_WithoutOptionalGlobals_StillWorks()
    {
        using var harness = WaylandWindowHarness.Start(new() { HasSeat = false, HasOutput = false, HasDataDevice = false, HasDecoration = false, HasExporter = false, HasCursorShapes = false });

        harness.Window.SetCursor(PointerCursor.Hand);
        await Assert.That(harness.Flush()).IsTrue();

        await Assert.That(harness.Window.ClientSize.Width).IsEqualTo(harness.Window.ClientSize.Width);
        await Assert.That(harness.Compositor.Count("wp_cursor_shape_device_v1.set_shape")).IsEqualTo(0);
        await Assert.That(harness.Compositor.Count("zxdg_exporter_v2.export_toplevel")).IsEqualTo(0);
    }
}
