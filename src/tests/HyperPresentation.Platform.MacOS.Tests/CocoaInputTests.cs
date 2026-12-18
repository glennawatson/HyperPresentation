// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Input;
using HyperPresentation.Platform.MacOS.Cocoa;

namespace HyperPresentation.Platform.MacOS.Tests;

/// <summary>Translation of macOS key codes and modifier flags.</summary>
public sealed class CocoaInputTests
{
    /// <summary>The Shift flag.</summary>
    private const ulong Shift = 1 << 17;

    /// <summary>The Control flag.</summary>
    private const ulong Control = 1 << 18;

    /// <summary>The Option flag.</summary>
    private const ulong Option = 1 << 19;

    /// <summary>The Command flag.</summary>
    private const ulong Command = 1 << 20;

    /// <summary>Each key code the app uses finds its key.</summary>
    /// <param name="code">The key code.</param>
    /// <param name="expected">The key.</param>
    /// <returns>A task.</returns>
    [Test]
    [Arguments((ushort)123, Key.Left)]
    [Arguments((ushort)124, Key.Right)]
    [Arguments((ushort)126, Key.Up)]
    [Arguments((ushort)125, Key.Down)]
    [Arguments((ushort)116, Key.PageUp)]
    [Arguments((ushort)121, Key.PageDown)]
    [Arguments((ushort)115, Key.Home)]
    [Arguments((ushort)119, Key.End)]
    [Arguments((ushort)36, Key.Enter)]
    [Arguments((ushort)76, Key.Enter)]
    [Arguments((ushort)53, Key.Escape)]
    [Arguments((ushort)117, Key.Delete)]
    [Arguments((ushort)51, Key.Back)]
    [Arguments((ushort)48, Key.Tab)]
    [Arguments((ushort)49, Key.Space)]
    [Arguments((ushort)120, Key.F2)]
    [Arguments((ushort)24, Key.Plus)]
    [Arguments((ushort)69, Key.Plus)]
    [Arguments((ushort)27, Key.Minus)]
    [Arguments((ushort)78, Key.Minus)]
    [Arguments((ushort)0, Key.A)]
    [Arguments((ushort)8, Key.C)]
    [Arguments((ushort)3, Key.F)]
    [Arguments((ushort)31, Key.O)]
    [Arguments((ushort)1, Key.S)]
    [Arguments((ushort)13, Key.W)]
    [Arguments((ushort)9, Key.V)]
    [Arguments((ushort)7, Key.X)]
    [Arguments((ushort)0x0B, Key.B)]
    [Arguments((ushort)0x02, Key.D)]
    [Arguments((ushort)0x0E, Key.E)]
    [Arguments((ushort)0x05, Key.G)]
    [Arguments((ushort)0x04, Key.H)]
    [Arguments((ushort)0x2E, Key.M)]
    [Arguments((ushort)0x60, Key.F5)]
    [Arguments((ushort)0x67, Key.F11)]
    [Arguments((ushort)0x22, Key.I)]
    [Arguments((ushort)0x2D, Key.N)]
    [Arguments((ushort)0x23, Key.P)]
    [Arguments((ushort)0x11, Key.T)]
    [Arguments((ushort)0x10, Key.Y)]
    [Arguments((ushort)0x06, Key.Z)]
    [Arguments((ushort)0x2B, Key.Comma)]
    [Arguments((ushort)0x2F, Key.Period)]
    [Arguments((ushort)0x1D, Key.Digit0)]
    [Arguments((ushort)0x12, Key.Digit1)]
    [Arguments((ushort)0x13, Key.Digit2)]
    [Arguments((ushort)0x15, Key.Digit4)]
    [Arguments((ushort)0x63, Key.F3)]
    [Arguments((ushort)0x76, Key.F4)]
    [Arguments((ushort)0x61, Key.F6)]
    [Arguments((ushort)0x62, Key.F7)]
    [Arguments((ushort)0x65, Key.F9)]
    [Arguments((ushort)0x6D, Key.F10)]
    public async Task KeyCodeFindsItsKey(ushort code, Key expected) => await Assert.That(CocoaInput.ToKey(code)).IsEqualTo(expected);

    /// <summary>Each letter, figure and function key a shortcut or access key may use comes from its key code.</summary>
    /// <param name="code">The key code.</param>
    /// <param name="expected">The key.</param>
    /// <returns>A task.</returns>
    [Test]
    [Arguments((ushort)0x26, Key.J)]
    [Arguments((ushort)0x28, Key.K)]
    [Arguments((ushort)0x25, Key.L)]
    [Arguments((ushort)0x0C, Key.Q)]
    [Arguments((ushort)0x0F, Key.R)]
    [Arguments((ushort)0x20, Key.U)]
    [Arguments((ushort)0x14, Key.Digit3)]
    [Arguments((ushort)0x17, Key.Digit5)]
    [Arguments((ushort)0x16, Key.Digit6)]
    [Arguments((ushort)0x1A, Key.Digit7)]
    [Arguments((ushort)0x1C, Key.Digit8)]
    [Arguments((ushort)0x19, Key.Digit9)]
    [Arguments((ushort)0x7A, Key.F1)]
    [Arguments((ushort)0x64, Key.F8)]
    [Arguments((ushort)0x6F, Key.F12)]
    [Arguments((ushort)0x72, Key.Insert)]
    public Task MoreKeyCodesFindTheirKeys(ushort code, Key expected) => KeyCodeFindsItsKey(code, expected);

    /// <summary>A key code the app has no use for is the other key.</summary>
    /// <param name="code">A key code with no key.</param>
    /// <returns>A task.</returns>
    [Test]
    [Arguments((ushort)200)]
    [Arguments((ushort)2000)]
    public async Task UnknownKeyCodeIsOther(ushort code) => await Assert.That(CocoaInput.ToKey(code)).IsEqualTo(Key.Other);

    /// <summary>Command reads as Control and the Mac's Control reads as Meta.</summary>
    /// <param name="flags">The modifier flags.</param>
    /// <param name="expected">The modifiers.</param>
    /// <returns>A task.</returns>
    [Test]
    [Arguments(0UL, KeyModifiers.None)]
    [Arguments(Shift, KeyModifiers.Shift)]
    [Arguments(Command, KeyModifiers.Control)]
    [Arguments(Option, KeyModifiers.Alt)]
    [Arguments(Control, KeyModifiers.Meta)]
    [Arguments(Shift | Command | Option | Control, KeyModifiers.Shift | KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Meta)]
    public async Task FlagsBecomeModifiers(ulong flags, KeyModifiers expected) => await Assert.That(CocoaInput.ToModifiers(flags)).IsEqualTo(expected);

    /// <summary>Verifies only a Command key makes a key press one the menu bar may take.</summary>
    /// <param name="flags">The modifier flags.</param>
    /// <param name="expected">Whether the menu bar may take the key.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0UL, false)]
    [Arguments(Shift | Option | Control, false)]
    [Arguments(Command, true)]
    [Arguments(Shift | Command, true)]
    public async Task OnlyCommandMakesAKeyEquivalent(ulong flags, bool expected) => await Assert.That(CocoaInput.IsCommandChord(flags)).IsEqualTo(expected);
}
