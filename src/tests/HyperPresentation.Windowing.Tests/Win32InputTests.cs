// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using HyperPresentation.Core.Input;
using HyperPresentation.Platform.Windows.Win32;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Checks how Windows virtual key codes and mouse key states become HyperPresentation keys and buttons. The tables are plain managed code, so these
/// run on every system; the class carries the Windows annotation only because the assembly it tests does.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class Win32InputTests
{
    /// <summary>A virtual key code the window does not know.</summary>
    private const uint UnknownKey = 0xFF;

    /// <summary>The key state with only the left button held.</summary>
    private const nuint LeftHeld = 0x01;

    /// <summary>The key state with only the right button held.</summary>
    private const nuint RightHeld = 0x02;

    /// <summary>The key state with only the middle button held.</summary>
    private const nuint MiddleHeld = 0x10;

    /// <summary>The key state with the shift key held, which is not a button.</summary>
    private const nuint ShiftHeld = 0x04;

    /// <summary>Every virtual key code the window knows, with the key it becomes.</summary>
    private static readonly KeyCase[] KnownKeys =
    [
        new(0x25, Key.Left),
        new(0x27, Key.Right),
        new(0x26, Key.Up),
        new(0x28, Key.Down),
        new(0x21, Key.PageUp),
        new(0x22, Key.PageDown),
        new(0x24, Key.Home),
        new(0x23, Key.End),
        new(0x0D, Key.Enter),
        new(0x1B, Key.Escape),
        new(0x2E, Key.Delete),
        new(0x08, Key.Back),
        new(0x09, Key.Tab),
        new(0x20, Key.Space),
        new(0x71, Key.F2),
        new(0xBB, Key.Plus),
        new(0x6B, Key.Plus),
        new(0xBD, Key.Minus),
        new(0x6D, Key.Minus),
        new(0x41, Key.A),
        new(0x43, Key.C),
        new(0x46, Key.F),
        new(0x4F, Key.O),
        new(0x53, Key.S),
        new(0x57, Key.W),
        new(0x56, Key.V),
        new(0x58, Key.X),
        new(0x42, Key.B),
        new(0x44, Key.D),
        new(0x45, Key.E),
        new(0x47, Key.G),
        new(0x48, Key.H),
        new(0x4D, Key.M),
        new(0x74, Key.F5),
        new(0x7A, Key.F11),
        new(0x49, Key.I),
        new(0x4E, Key.N),
        new(0x50, Key.P),
        new(0x54, Key.T),
        new(0x59, Key.Y),
        new(0x5A, Key.Z),
        new(0x4A, Key.J),
        new(0x4B, Key.K),
        new(0x4C, Key.L),
        new(0x51, Key.Q),
        new(0x52, Key.R),
        new(0x55, Key.U),
        new(0x33, Key.Digit3),
        new(0x35, Key.Digit5),
        new(0x36, Key.Digit6),
        new(0x37, Key.Digit7),
        new(0x38, Key.Digit8),
        new(0x39, Key.Digit9),
        new(0x70, Key.F1),
        new(0x77, Key.F8),
        new(0x7B, Key.F12),
        new(0x2D, Key.Insert),
        new(0xBC, Key.Comma),
        new(0xBE, Key.Period),
        new(0x30, Key.Digit0),
        new(0x31, Key.Digit1),
        new(0x32, Key.Digit2),
        new(0x34, Key.Digit4),
        new(0x72, Key.F3),
        new(0x73, Key.F4),
        new(0x75, Key.F6),
        new(0x76, Key.F7),
        new(0x78, Key.F9),
        new(0x79, Key.F10),
        new(0x5D, Key.Menu),
    ];

    /// <summary>Verifies that every known virtual key code becomes its key.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task KnownVirtualKeys_BecomeTheirKeys()
    {
        foreach (var known in KnownKeys)
        {
            await Assert.That(Win32Input.ToKey(known.VirtualKey)).IsEqualTo(known.Expected);
        }
    }

    /// <summary>Verifies that a virtual key code the window does not know becomes the other key.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnknownVirtualKey_BecomesTheOtherKey() => await Assert.That(Win32Input.ToKey(UnknownKey)).IsEqualTo(Key.Other);

    /// <summary>Verifies that each mouse button in the key state is found alone, together and with other keys held.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HeldButtons_AreReadFromTheKeyState()
    {
        await Assert.That(Win32Input.ToHeldButtons(0)).IsEqualTo(PointerButtons.None);
        await Assert.That(Win32Input.ToHeldButtons(LeftHeld)).IsEqualTo(PointerButtons.Left);
        await Assert.That(Win32Input.ToHeldButtons(RightHeld)).IsEqualTo(PointerButtons.Right);
        await Assert.That(Win32Input.ToHeldButtons(MiddleHeld)).IsEqualTo(PointerButtons.Middle);
        await Assert.That(Win32Input.ToHeldButtons(ShiftHeld)).IsEqualTo(PointerButtons.None);
        await Assert.That(Win32Input.ToHeldButtons(LeftHeld | RightHeld | MiddleHeld)).IsEqualTo(PointerButtons.Left | PointerButtons.Right | PointerButtons.Middle);
    }

    /// <summary>A virtual key code and the key it becomes.</summary>
    /// <param name="VirtualKey">The virtual key code.</param>
    /// <param name="Expected">The key.</param>
    private readonly record struct KeyCase(uint VirtualKey, Key Expected);
}
