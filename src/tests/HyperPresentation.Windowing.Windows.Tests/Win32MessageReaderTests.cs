// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using HyperPresentation.Core.Input;
using HyperPresentation.Platform.Windows.Win32;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Checks what is read from a Win32 window message. The reader is plain managed code, so these run on every system; the class
/// carries the Windows annotation only because the assembly it tests does.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class Win32MessageReaderTests
{
    /// <summary>The modifiers passed through to the input that carries them.</summary>
    private const KeyModifiers Held = KeyModifiers.Shift;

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

    /// <summary>A message that is no button.</summary>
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

    /// <summary>Verifies that a size message carries the new size, and a minimise is not a size.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SizeMessages_CarryTheSizeUnlessMinimised()
    {
        await Assert.That(Win32MessageReader.HasSize(0)).IsTrue();
        await Assert.That(Win32MessageReader.HasSize(Minimized)).IsFalse();
        await Assert.That(Win32MessageReader.ReadSize(Position)).IsEqualTo(new(PositionX, PositionY));
    }

    /// <summary>Verifies that whole printing characters are typed text and control codes and surrogate halves are not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CharacterMessages_BecomeTypedText()
    {
        var isText = Win32MessageReader.TryReadText(Letter, Held, out var typed);

        await Assert.That(isText).IsTrue();
        await Assert.That(typed).IsEqualTo(new(new(Letter), Held));
        await Assert.That(Win32MessageReader.TryReadText(Backspace, Held, out _)).IsFalse();
        await Assert.That(Win32MessageReader.TryReadText(HighSurrogate, Held, out _)).IsFalse();
    }

    /// <summary>Verifies that a mouse move carries its signed position and the held buttons.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MouseMoves_CarryPositionAndButtons() =>
        await Assert.That(Win32MessageReader.ReadMove(LeftAndRightHeld, NegativePosition, Held))
            .IsEqualTo(new(NegativeX, NegativeY, PointerButtons.Left | PointerButtons.Right, Held));

    /// <summary>Verifies that each button message is a press or a release of its own button, and carries where it happened.</summary>
    /// <param name="message">The message.</param>
    /// <param name="pressed">The button it presses.</param>
    /// <param name="released">The button it releases.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(LeftDown, PointerButtons.Left, PointerButtons.None)]
    [Arguments(LeftUp, PointerButtons.None, PointerButtons.Left)]
    [Arguments(RightDown, PointerButtons.Right, PointerButtons.None)]
    [Arguments(RightUp, PointerButtons.None, PointerButtons.Right)]
    [Arguments(MiddleDown, PointerButtons.Middle, PointerButtons.None)]
    [Arguments(MiddleUp, PointerButtons.None, PointerButtons.Middle)]
    [Arguments(Unknown, PointerButtons.None, PointerButtons.None)]
    public async Task ButtonMessages_CarryTheButton(uint message, PointerButtons pressed, PointerButtons released)
    {
        await Assert.That(Win32MessageReader.Pressed(message)).IsEqualTo(pressed);
        await Assert.That(Win32MessageReader.Released(message)).IsEqualTo(released);
        await Assert.That(Win32MessageReader.ReadPointer(Position, pressed | released, Held)).IsEqualTo(new(PositionX, PositionY, pressed | released, Held));
    }

    /// <summary>Verifies that the wheels scroll by their signed notch, and the sideways wheel scrolls the opposite way.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WheelMessages_CarryTheSignedNotches()
    {
        await Assert.That(Win32MessageReader.ReadWheel(MouseWheel, NotchUp, Held)).IsEqualTo(new(0, 1, Held));
        await Assert.That(Win32MessageReader.ReadWheel(MouseWheel, NotchDown, Held)).IsEqualTo(new(0, -1, Held));
        await Assert.That(Win32MessageReader.ReadWheel(MouseHorizontalWheel, NotchUp, Held)).IsEqualTo(new(-1, 0, Held));
    }
}
