// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Input;
using HyperPresentation.Platform.Linux.X11;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks the tables that turn X11 key symbols, buttons and state bits into the app's input types.</summary>
public sealed class X11InputTests
{
    /// <summary>The button number of the wheel turning up.</summary>
    private const uint WheelUp = 4;

    /// <summary>The button number of the wheel turning down.</summary>
    private const uint WheelDown = 5;

    /// <summary>The button number of the wheel tilting left.</summary>
    private const uint WheelLeft = 6;

    /// <summary>The button number of the wheel tilting right.</summary>
    private const uint WheelRight = 7;

    /// <summary>The key symbols the app has a key for, and the key each one is.</summary>
    private static readonly SymbolKey[] Known =
    [
        new(0xFF51, Key.Left),
        new(0xFF53, Key.Right),
        new(0xFF52, Key.Up),
        new(0xFF54, Key.Down),
        new(0xFF55, Key.PageUp),
        new(0xFF56, Key.PageDown),
        new(0xFF50, Key.Home),
        new(0xFF57, Key.End),
        new(0xFF0D, Key.Enter),
        new(0xFF8D, Key.Enter),
        new(0xFF1B, Key.Escape),
        new(0xFFFF, Key.Delete),
        new(0xFF08, Key.Back),
        new(0xFF09, Key.Tab),
        new(0xFE20, Key.Tab),
        new(0x20, Key.Space),
        new(0xFFBF, Key.F2),
        new(0x2B, Key.Plus),
        new(0x3D, Key.Plus),
        new(0xFFAB, Key.Plus),
        new(0x2D, Key.Minus),
        new(0xFFAD, Key.Minus),
        new(0x61, Key.A),
        new(0x41, Key.A),
        new(0x63, Key.C),
        new(0x66, Key.F),
        new(0x6F, Key.O),
        new(0x73, Key.S),
        new(0x77, Key.W),
        new(0x76, Key.V),
        new(0x78, Key.X),
        new(0x62, Key.B),
        new(0x64, Key.D),
        new(0x65, Key.E),
        new(0x67, Key.G),
        new(0x68, Key.H),
        new(0x69, Key.I),
        new(0x6D, Key.M),
        new(0x6E, Key.N),
        new(0x70, Key.P),
        new(0x74, Key.T),
        new(0x79, Key.Y),
        new(0x7A, Key.Z),
        new(0x6A, Key.J),
        new(0x6B, Key.K),
        new(0x6C, Key.L),
        new(0x71, Key.Q),
        new(0x72, Key.R),
        new(0x75, Key.U),
        new(0x33, Key.Digit3),
        new(0x35, Key.Digit5),
        new(0x36, Key.Digit6),
        new(0x37, Key.Digit7),
        new(0x38, Key.Digit8),
        new(0x39, Key.Digit9),
        new(0xFFBE, Key.F1),
        new(0xFFC5, Key.F8),
        new(0xFFC9, Key.F12),
        new(0xFF63, Key.Insert),
        new(0xFF9E, Key.Insert),
        new(0x2C, Key.Comma),
        new(0x2E, Key.Period),
        new(0x30, Key.Digit0),
        new(0x31, Key.Digit1),
        new(0x32, Key.Digit2),
        new(0x34, Key.Digit4),
        new(0xFFC0, Key.F3),
        new(0xFFC1, Key.F4),
        new(0xFFC2, Key.F5),
        new(0xFFC3, Key.F6),
        new(0xFFC4, Key.F7),
        new(0xFFC6, Key.F9),
        new(0xFFC7, Key.F10),
        new(0xFFC8, Key.F11),
        new(0xFF67, Key.Menu),
    ];

    /// <summary>Verifies every key symbol the app knows becomes its key.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ToKey_NamesEveryKnownSymbol()
    {
        foreach (var known in Known)
        {
            await Assert.That(X11Input.ToKey(known.Symbol)).IsEqualTo(known.Key);
        }
    }

    /// <summary>Verifies a symbol the app has no use for is the other key.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ToKey_GivesOtherForAnUnknownSymbol() => await Assert.That(X11Input.ToKey(0xFFFE)).IsEqualTo(default(Key));

    /// <summary>
    /// Verifies the characters a symbol types: Latin text, Unicode symbols, other scripts' symbols looked up in libX11, and nothing
    /// for function keys or a symbol libX11 maps to a control character.
    /// </summary>
    /// <param name="symbol">The key symbol.</param>
    /// <param name="scalar">The character it types, or 0.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0x41U, 0x41U)]
    [Arguments(0x7EU, 0x7EU)]
    [Arguments(0xE9U, 0xE9U)]
    [Arguments(0x010020ACU, 0x20ACU)]
    [Arguments(0xFF51U, 0U)]
    [Arguments(0x1FU, 0U)]
    [Arguments(0x7FU, 0U)]
    [Arguments(0x01110000U, 0U)]
    [Arguments(0x07E1U, 0x03B1U)]
    [Arguments(0xFCFFU, 0U)]
    public async Task ToScalar_FindsTheCharacterASymbolTypes(uint symbol, uint scalar) => await Assert.That(X11Input.ToScalar(symbol)).IsEqualTo(scalar);

    /// <summary>Verifies each state bit is its modifier and that none gives none.</summary>
    /// <param name="state">The state bits.</param>
    /// <param name="expected">The modifiers.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0U, KeyModifiers.None)]
    [Arguments(1U, KeyModifiers.Shift)]
    [Arguments(4U, KeyModifiers.Control)]
    [Arguments(8U, KeyModifiers.Alt)]
    [Arguments(0x40U, KeyModifiers.Meta)]
    [Arguments(0x4DU, KeyModifiers.Shift | KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Meta)]
    public async Task ToModifiers_ReadsTheStateBits(uint state, KeyModifiers expected) => await Assert.That(X11Input.ToModifiers(state)).IsEqualTo(expected);

    /// <summary>Verifies the press of a modifier counts itself as held and its release does not, and other keys leave the modifiers alone.</summary>
    /// <param name="symbol">The key's symbol.</param>
    /// <param name="own">The modifier the key is.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0xFFE1U, KeyModifiers.Shift)]
    [Arguments(0xFFE2U, KeyModifiers.Shift)]
    [Arguments(0xFFE3U, KeyModifiers.Control)]
    [Arguments(0xFFE4U, KeyModifiers.Control)]
    [Arguments(0xFFE9U, KeyModifiers.Alt)]
    [Arguments(0xFFEAU, KeyModifiers.Alt)]
    [Arguments(0xFFEBU, KeyModifiers.Meta)]
    [Arguments(0xFFECU, KeyModifiers.Meta)]
    [Arguments(0x61U, KeyModifiers.None)]
    public async Task HeldAfter_CountsTheKeyItself(uint symbol, KeyModifiers own)
    {
        const KeyModifiers All = KeyModifiers.Shift | KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Meta;

        await Assert.That(X11Input.HeldAfter(symbol, KeyModifiers.None, true)).IsEqualTo(own);
        await Assert.That(X11Input.HeldAfter(symbol, All, false)).IsEqualTo(All & ~own);
        await Assert.That(X11Input.HeldAfter(symbol, All, true)).IsEqualTo(All);
    }

    /// <summary>Verifies each button state bit is its held button.</summary>
    /// <param name="state">The state bits.</param>
    /// <param name="expected">The held buttons.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0U, PointerButtons.None)]
    [Arguments(0x100U, PointerButtons.Left)]
    [Arguments(0x200U, PointerButtons.Middle)]
    [Arguments(0x400U, PointerButtons.Right)]
    [Arguments(0x700U, PointerButtons.Left | PointerButtons.Middle | PointerButtons.Right)]
    public async Task ToHeldButtons_ReadsTheStateBits(uint state, PointerButtons expected) => await Assert.That(X11Input.ToHeldButtons(state)).IsEqualTo(expected);

    /// <summary>Verifies the three buttons are named and the wheel and extra buttons are not.</summary>
    /// <param name="button">The button number.</param>
    /// <param name="expected">The pointer button.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(1U, PointerButtons.Left)]
    [Arguments(2U, PointerButtons.Middle)]
    [Arguments(3U, PointerButtons.Right)]
    [Arguments(4U, PointerButtons.None)]
    [Arguments(9U, PointerButtons.None)]
    public async Task ToButton_NamesTheThreeButtons(uint button, PointerButtons expected) => await Assert.That(X11Input.ToButton(button)).IsEqualTo(expected);

    /// <summary>Verifies the four wheel buttons scroll one notch each way and other buttons do not scroll.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ToWheel_ScrollsOneNotchForEachWheelButton()
    {
        var notch = WindowEvent.ScrollNotch;

        await Assert.That(X11Input.ToWheel(WheelUp).Upward).IsEqualTo(notch);
        await Assert.That(X11Input.ToWheel(WheelDown).Upward).IsEqualTo(-notch);
        await Assert.That(X11Input.ToWheel(WheelLeft).Sideways).IsEqualTo(notch);
        await Assert.That(X11Input.ToWheel(WheelRight).Sideways).IsEqualTo(-notch);
        await Assert.That(X11Input.ToWheel(1).Upward).IsEqualTo(0);
        await Assert.That(X11Input.ToWheel(1).Sideways).IsEqualTo(0);
    }
}
