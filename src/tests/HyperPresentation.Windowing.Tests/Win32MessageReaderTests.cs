// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using HyperPresentation.Core.Input;
using HyperPresentation.Platform.Windows.Win32;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Checks how a Win32 window message becomes a window event. The reader is plain managed code, so these run on every system; the class
/// carries the Windows annotation only because the assembly it tests does.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class Win32MessageReaderTests
{
    /// <summary>The modifiers passed through to the events that carry them.</summary>
    private const uint Held = (uint)KeyModifiers.Shift;

    /// <summary>The WM_KEYDOWN message.</summary>
    private const uint KeyDown = 0x0100;

    /// <summary>The WM_KEYUP message.</summary>
    private const uint KeyUp = 0x0101;

    /// <summary>The WM_CHAR message.</summary>
    private const uint Character = 0x0102;

    /// <summary>The WM_SYSKEYDOWN message.</summary>
    private const uint SysKeyDown = 0x0104;

    /// <summary>The WM_SYSKEYUP message.</summary>
    private const uint SysKeyUp = 0x0105;

    /// <summary>The WM_MOUSEMOVE message.</summary>
    private const uint MouseMove = 0x0200;

    /// <summary>The WM_LBUTTONDOWN message.</summary>
    private const uint LeftDown = 0x0201;

    /// <summary>The WM_LBUTTONUP message.</summary>
    private const uint LeftUp = 0x0202;

    /// <summary>The WM_RBUTTONDOWN message.</summary>
    private const uint RightDown = 0x0204;

    /// <summary>The WM_RBUTTONUP message.</summary>
    private const uint RightUp = 0x0205;

    /// <summary>The WM_MBUTTONDOWN message.</summary>
    private const uint MiddleDown = 0x0207;

    /// <summary>The WM_MBUTTONUP message.</summary>
    private const uint MiddleUp = 0x0208;

    /// <summary>The WM_MOUSEWHEEL message.</summary>
    private const uint MouseWheel = 0x020A;

    /// <summary>The WM_MOUSEHWHEEL message.</summary>
    private const uint MouseHorizontalWheel = 0x020E;

    /// <summary>The WM_MOUSELEAVE message.</summary>
    private const uint MouseLeave = 0x02A3;

    /// <summary>A message no window event comes from.</summary>
    private const uint Unknown = 0x7777;

    /// <summary>The virtual key of the left arrow.</summary>
    private const nuint LeftArrow = 0x25;

    /// <summary>The x coordinate packed into <see cref="Position"/>.</summary>
    private const int PositionX = 30;

    /// <summary>The y coordinate packed into <see cref="Position"/>.</summary>
    private const int PositionY = 40;

    /// <summary>The bit shift of the high word.</summary>
    private const int HighWord = 16;

    /// <summary>The coordinates packed as a message parameter.</summary>
    private const nint Position = (PositionY << HighWord) | PositionX;

    /// <summary>A negative x coordinate.</summary>
    private const int NegativeX = -7;

    /// <summary>A negative y coordinate.</summary>
    private const int NegativeY = -5;

    /// <summary>The negative coordinates packed as a message parameter.</summary>
    private const nint NegativePosition = (unchecked((ushort)NegativeY) << HighWord) | unchecked((ushort)NegativeX);

    /// <summary>The wheel delta of one notch.</summary>
    private const int Notch = 120;

    /// <summary>One notch up, in the high word of the first parameter.</summary>
    private const nuint NotchUp = (nuint)Notch << HighWord;

    /// <summary>One notch down, in the high word of the first parameter.</summary>
    private const nuint NotchDown = (nuint)0xFF88 << HighWord;

    /// <summary>The key state with the left and right buttons held.</summary>
    private const nuint LeftAndRightHeld = 0x03;

    /// <summary>The first parameter of a size message that carries a minimise.</summary>
    private const nuint Minimized = 1;

    /// <summary>The printing character used.</summary>
    private const char Letter = 'a';

    /// <summary>A control code, which is not text.</summary>
    private const nuint Backspace = 0x08;

    /// <summary>Half of a surrogate pair, which is not a whole character.</summary>
    private const nuint HighSurrogate = 0xD83D;

    /// <summary>Verifies that the close, paint and size messages become their events and a minimise is ignored.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WindowMessages_BecomeWindowEvents()
    {
        await Assert.That(Win32MessageReader.Read(Win32MessageReader.Close, 0, 0, Held)).IsEqualTo(Expect(WindowEventKind.CloseRequested, 0, 0, 0, 0));
        await Assert.That(Win32MessageReader.Read(Win32MessageReader.Paint, 0, 0, Held)).IsEqualTo(Expect(WindowEventKind.Exposed, 0, 0, 0, 0));
        await Assert.That(Win32MessageReader.Read(Win32MessageReader.Size, 0, Position, Held)).IsEqualTo(Expect(WindowEventKind.Resized, PositionX, PositionY, 0, 0));
        await Assert.That(Win32MessageReader.Read(Win32MessageReader.Size, Minimized, Position, Held).Kind).IsEqualTo(WindowEventKind.None);
    }

    /// <summary>Verifies that key presses and releases, normal and system, carry the key and the held modifiers.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task KeyMessages_CarryTheKeyAndModifiers()
    {
        var down = Expect(WindowEventKind.KeyDown, 0, 0, (uint)Key.Left, Held);
        var up = Expect(WindowEventKind.KeyUp, 0, 0, (uint)Key.Left, Held);

        await Assert.That(Win32MessageReader.Read(KeyDown, LeftArrow, 0, Held)).IsEqualTo(down);
        await Assert.That(Win32MessageReader.Read(SysKeyDown, LeftArrow, 0, Held)).IsEqualTo(down);
        await Assert.That(Win32MessageReader.Read(KeyUp, LeftArrow, 0, Held)).IsEqualTo(up);
        await Assert.That(Win32MessageReader.Read(SysKeyUp, LeftArrow, 0, Held)).IsEqualTo(up);
    }

    /// <summary>Verifies that whole printing characters become typed text and control codes and surrogate halves do not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CharacterMessages_BecomeTypedText()
    {
        await Assert.That(Win32MessageReader.Read(Character, Letter, 0, Held)).IsEqualTo(Expect(WindowEventKind.TextInput, 0, 0, Letter, Held));
        await Assert.That(Win32MessageReader.Read(Character, Backspace, 0, Held).Kind).IsEqualTo(WindowEventKind.None);
        await Assert.That(Win32MessageReader.Read(Character, HighSurrogate, 0, Held).Kind).IsEqualTo(WindowEventKind.None);
    }

    /// <summary>Verifies that a mouse move carries its signed position and the held buttons, and that leaving the window is reported.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MouseMoves_CarryPositionAndButtons()
    {
        var moved = Expect(WindowEventKind.PointerMoved, NegativeX, NegativeY, (uint)(PointerButtons.Left | PointerButtons.Right), Held);

        await Assert.That(Win32MessageReader.Read(MouseMove, LeftAndRightHeld, NegativePosition, Held)).IsEqualTo(moved);
        await Assert.That(Win32MessageReader.Read(MouseLeave, 0, 0, Held)).IsEqualTo(Expect(WindowEventKind.PointerLeft, 0, 0, 0, 0));
    }

    /// <summary>Verifies that each button press and release carries the button and where it happened.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ButtonMessages_CarryTheButton()
    {
        await Assert.That(Win32MessageReader.Read(LeftDown, 0, Position, Held)).IsEqualTo(Button(WindowEventKind.PointerDown, PointerButtons.Left));
        await Assert.That(Win32MessageReader.Read(LeftUp, 0, Position, Held)).IsEqualTo(Button(WindowEventKind.PointerUp, PointerButtons.Left));
        await Assert.That(Win32MessageReader.Read(RightDown, 0, Position, Held)).IsEqualTo(Button(WindowEventKind.PointerDown, PointerButtons.Right));
        await Assert.That(Win32MessageReader.Read(RightUp, 0, Position, Held)).IsEqualTo(Button(WindowEventKind.PointerUp, PointerButtons.Right));
        await Assert.That(Win32MessageReader.Read(MiddleDown, 0, Position, Held)).IsEqualTo(Button(WindowEventKind.PointerDown, PointerButtons.Middle));
        await Assert.That(Win32MessageReader.Read(MiddleUp, 0, Position, Held)).IsEqualTo(Button(WindowEventKind.PointerUp, PointerButtons.Middle));
    }

    /// <summary>Verifies that the wheels scroll by their signed notch, and the sideways wheel scrolls the opposite way.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WheelMessages_CarryTheSignedDelta()
    {
        await Assert.That(Win32MessageReader.Read(MouseWheel, NotchUp, 0, Held)).IsEqualTo(Expect(WindowEventKind.Scrolled, 0, Notch, 0, Held));
        await Assert.That(Win32MessageReader.Read(MouseWheel, NotchDown, 0, Held)).IsEqualTo(Expect(WindowEventKind.Scrolled, 0, -Notch, 0, Held));
        await Assert.That(Win32MessageReader.Read(MouseHorizontalWheel, NotchUp, 0, Held)).IsEqualTo(Expect(WindowEventKind.Scrolled, -Notch, 0, 0, Held));
    }

    /// <summary>Verifies that a message the reader does not know gives no event.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnknownMessage_GivesNoEvent() => await Assert.That(Win32MessageReader.Read(Unknown, 0, 0, Held).Kind).IsEqualTo(WindowEventKind.None);

    /// <summary>Makes the event a message is expected to give.</summary>
    /// <param name="kind">The kind.</param>
    /// <param name="x">The first number.</param>
    /// <param name="y">The second number.</param>
    /// <param name="code">The key, button or character.</param>
    /// <param name="modifiers">The held modifiers.</param>
    /// <returns>The event.</returns>
    private static WindowEvent Expect(WindowEventKind kind, int x, int y, uint code, uint modifiers) => new(kind, x, y, code, modifiers);

    /// <summary>Makes the event a button message at the packed position is expected to give.</summary>
    /// <param name="kind">The kind.</param>
    /// <param name="button">The button.</param>
    /// <returns>The event.</returns>
    private static WindowEvent Button(WindowEventKind kind, PointerButtons button) => Expect(kind, PositionX, PositionY, (uint)button, Held);
}
