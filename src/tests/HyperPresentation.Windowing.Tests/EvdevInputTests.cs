// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Input;
using HyperPresentation.Platform.Linux.Wayland;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks the tables that turn the kernel's key and button codes into the app's input types.</summary>
public sealed class EvdevInputTests
{
    /// <summary>The axis amount of one wheel notch.</summary>
    private const double NotchAmount = 15;

    /// <summary>The key code of the A key.</summary>
    private const uint LetterA = 30;

    /// <summary>A key code beyond the end of the character tables.</summary>
    private const uint BeyondTheTable = 1000;

    /// <summary>The key codes the app has a key for, and the key each one is.</summary>
    private static readonly SymbolKey[] Known =
    [
        new(105, Key.Left),
        new(106, Key.Right),
        new(103, Key.Up),
        new(108, Key.Down),
        new(104, Key.PageUp),
        new(109, Key.PageDown),
        new(102, Key.Home),
        new(107, Key.End),
        new(28, Key.Enter),
        new(96, Key.Enter),
        new(1, Key.Escape),
        new(111, Key.Delete),
        new(14, Key.Back),
        new(15, Key.Tab),
        new(57, Key.Space),
        new(60, Key.F2),
        new(13, Key.Plus),
        new(78, Key.Plus),
        new(12, Key.Minus),
        new(74, Key.Minus),
        new(30, Key.A),
        new(46, Key.C),
        new(33, Key.F),
        new(24, Key.O),
        new(31, Key.S),
        new(17, Key.W),
        new(47, Key.V),
        new(45, Key.X),
        new(0x30, Key.B),
        new(0x20, Key.D),
        new(0x12, Key.E),
        new(0x22, Key.G),
        new(0x23, Key.H),
        new(0x32, Key.M),
        new(0x3F, Key.F5),
        new(0x57, Key.F11),
        new(0x17, Key.I),
        new(0x31, Key.N),
        new(0x19, Key.P),
        new(0x14, Key.T),
        new(0x15, Key.Y),
        new(0x2C, Key.Z),
        new(0x24, Key.J),
        new(0x25, Key.K),
        new(0x26, Key.L),
        new(0x10, Key.Q),
        new(0x13, Key.R),
        new(0x16, Key.U),
        new(0x04, Key.Digit3),
        new(0x06, Key.Digit5),
        new(0x07, Key.Digit6),
        new(0x08, Key.Digit7),
        new(0x09, Key.Digit8),
        new(0x0A, Key.Digit9),
        new(0x3B, Key.F1),
        new(0x42, Key.F8),
        new(0x58, Key.F12),
        new(0x6E, Key.Insert),
        new(0x33, Key.Comma),
        new(0x34, Key.Period),
        new(0x0B, Key.Digit0),
        new(0x02, Key.Digit1),
        new(0x03, Key.Digit2),
        new(0x05, Key.Digit4),
        new(0x3D, Key.F3),
        new(0x3E, Key.F4),
        new(0x40, Key.F6),
        new(0x41, Key.F7),
        new(0x43, Key.F9),
        new(0x44, Key.F10),
        new(0x7F, Key.Menu),
    ];

    /// <summary>Verifies every key code the app knows becomes its key.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ToKey_NamesEveryKnownCode()
    {
        foreach (var known in Known)
        {
            await Assert.That(EvdevInput.ToKey(known.Symbol)).IsEqualTo(known.Key);
        }
    }

    /// <summary>Verifies a key code the app has no use for is the other key.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ToKey_GivesOtherForAnUnknownCode() => await Assert.That(EvdevInput.ToKey(BeyondTheTable)).IsEqualTo(default(Key));

    /// <summary>Verifies the three pointer buttons are named and an extra button is not.</summary>
    /// <param name="code">The button code.</param>
    /// <param name="expected">The pointer button.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0x110U, PointerButtons.Left)]
    [Arguments(0x112U, PointerButtons.Middle)]
    [Arguments(0x111U, PointerButtons.Right)]
    [Arguments(0x113U, PointerButtons.None)]
    public async Task ToButton_NamesTheThreeButtons(uint code, PointerButtons expected) => await Assert.That(EvdevInput.ToButton(code)).IsEqualTo(expected);

    /// <summary>Verifies a letter key types its letter, as a capital with Shift, and a key past the table types nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ToScalar_FindsTheCharacterByPosition()
    {
        await Assert.That(EvdevInput.ToScalar(LetterA, false)).IsEqualTo((uint)'a');
        await Assert.That(EvdevInput.ToScalar(LetterA, true)).IsEqualTo((uint)'A');
        await Assert.That(EvdevInput.ToScalar(BeyondTheTable, false)).IsEqualTo(0U);
        await Assert.That(EvdevInput.ToScalar(BeyondTheTable, true)).IsEqualTo(0U);
    }

    /// <summary>Verifies a wheel notch is one notch of scroll in the app's direction.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ToScroll_FlipsTheDirectionAndScalesToNotches()
    {
        await Assert.That(EvdevInput.ToScroll(NotchAmount)).IsEqualTo(-WindowEvent.ScrollNotch);
        await Assert.That(EvdevInput.ToScroll(-NotchAmount)).IsEqualTo(WindowEvent.ScrollNotch);
        await Assert.That(EvdevInput.ToScroll(0)).IsEqualTo(0);
    }
}
