// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Input;

namespace HyperPresentation.Platform.Windows.Win32;

/// <summary>Turns Windows virtual key codes and mouse key state into the app's own input types.</summary>
internal static class Win32Input
{
    /// <summary>The virtual key code of Backspace.</summary>
    private const uint BackKey = 0x08;

    /// <summary>The virtual key code of Tab.</summary>
    private const uint TabKey = 0x09;

    /// <summary>The virtual key code of Enter.</summary>
    private const uint ReturnKey = 0x0D;

    /// <summary>The virtual key code of Escape.</summary>
    private const uint EscapeKey = 0x1B;

    /// <summary>The virtual key code of the space bar.</summary>
    private const uint SpaceKey = 0x20;

    /// <summary>The virtual key code of Page Up.</summary>
    private const uint PriorKey = 0x21;

    /// <summary>The virtual key code of Page Down.</summary>
    private const uint NextKey = 0x22;

    /// <summary>The virtual key code of End.</summary>
    private const uint EndKey = 0x23;

    /// <summary>The virtual key code of Home.</summary>
    private const uint HomeKey = 0x24;

    /// <summary>The virtual key code of the left arrow.</summary>
    private const uint LeftKey = 0x25;

    /// <summary>The virtual key code of the up arrow.</summary>
    private const uint UpKey = 0x26;

    /// <summary>The virtual key code of the right arrow.</summary>
    private const uint RightKey = 0x27;

    /// <summary>The virtual key code of the down arrow.</summary>
    private const uint DownKey = 0x28;

    /// <summary>The virtual key code of Delete.</summary>
    private const uint DeleteKey = 0x2E;

    /// <summary>The virtual key code of the A key.</summary>
    private const uint LetterA = 0x41;

    /// <summary>The virtual key code of the C key.</summary>
    private const uint LetterC = 0x43;

    /// <summary>The virtual key code of the F key.</summary>
    private const uint LetterF = 0x46;

    /// <summary>The virtual key code of the O key.</summary>
    private const uint LetterO = 0x4F;

    /// <summary>The virtual key code of the S key.</summary>
    private const uint LetterS = 0x53;

    /// <summary>The virtual key code of the W key.</summary>
    private const uint LetterW = 0x57;

    /// <summary>The virtual key code of the V key.</summary>
    private const uint LetterV = 0x56;

    /// <summary>The virtual key code of the X key.</summary>
    private const uint LetterX = 0x58;

    /// <summary>The virtual key code of plus on the number pad.</summary>
    private const uint AddKey = 0x6B;

    /// <summary>The virtual key code of minus on the number pad.</summary>
    private const uint SubtractKey = 0x6D;

    /// <summary>The virtual key code of F2.</summary>
    private const uint F2Key = 0x71;

    /// <summary>The virtual key code of the plus key on any layout.</summary>
    private const uint OemPlusKey = 0xBB;

    /// <summary>The virtual key code of the minus key on any layout.</summary>
    private const uint OemMinusKey = 0xBD;

    /// <summary>The mouse key state bit of the left button.</summary>
    private const nuint LeftHeld = 0x01;

    /// <summary>The mouse key state bit of the right button.</summary>
    private const nuint RightHeld = 0x02;

    /// <summary>The mouse key state bit of the middle button.</summary>
    private const nuint MiddleHeld = 0x10;

    /// <summary>The keys beyond the ones named above: the rest of the letters and digits the shortcuts use, the function keys and the menu key.</summary>
    private static readonly Dictionary<uint, Key> MoreKeys = new()
    {
        [0x42] = Key.B,
        [0x44] = Key.D,
        [0x45] = Key.E,
        [0x47] = Key.G,
        [0x48] = Key.H,
        [0x4D] = Key.M,
        [0x74] = Key.F5,
        [0x7A] = Key.F11,
        [0x49] = Key.I,
        [0x4E] = Key.N,
        [0x50] = Key.P,
        [0x54] = Key.T,
        [0x59] = Key.Y,
        [0x5A] = Key.Z,
        [0xBC] = Key.Comma,
        [0xBE] = Key.Period,
        [0x30] = Key.Digit0,
        [0x31] = Key.Digit1,
        [0x32] = Key.Digit2,
        [0x34] = Key.Digit4,
        [0x72] = Key.F3,
        [0x73] = Key.F4,
        [0x75] = Key.F6,
        [0x76] = Key.F7,
        [0x78] = Key.F9,
        [0x79] = Key.F10,
        [0x5D] = Key.Menu,
    };

    /// <summary>Finds the app key of a virtual key code.</summary>
    /// <param name="virtualKey">The virtual key code.</param>
    /// <returns>The key, or <see cref="Key.Other"/> for a key the app has no use for.</returns>
    internal static Key ToKey(uint virtualKey) => virtualKey switch
    {
        LeftKey => Key.Left,
        RightKey => Key.Right,
        UpKey => Key.Up,
        DownKey => Key.Down,
        PriorKey => Key.PageUp,
        NextKey => Key.PageDown,
        HomeKey => Key.Home,
        EndKey => Key.End,
        _ => ToEditKey(virtualKey),
    };

    /// <summary>Turns the mouse key state of a mouse message into the buttons held.</summary>
    /// <param name="keyState">The first parameter of the message.</param>
    /// <returns>The buttons.</returns>
    internal static PointerButtons ToHeldButtons(nuint keyState) =>
        ((keyState & LeftHeld) != 0 ? PointerButtons.Left : PointerButtons.None)
        | ((keyState & MiddleHeld) != 0 ? PointerButtons.Middle : PointerButtons.None)
        | ((keyState & RightHeld) != 0 ? PointerButtons.Right : PointerButtons.None);

    /// <summary>Finds the app key of a code that is not a navigation key.</summary>
    /// <param name="virtualKey">The virtual key code.</param>
    /// <returns>The key.</returns>
    private static Key ToEditKey(uint virtualKey) => virtualKey switch
    {
        ReturnKey => Key.Enter,
        EscapeKey => Key.Escape,
        DeleteKey => Key.Delete,
        BackKey => Key.Back,
        TabKey => Key.Tab,
        SpaceKey => Key.Space,
        F2Key => Key.F2,
        OemPlusKey or AddKey => Key.Plus,
        OemMinusKey or SubtractKey => Key.Minus,
        _ => ToLetterKey(virtualKey),
    };

    /// <summary>Finds the app key of a letter the app has a shortcut for.</summary>
    /// <param name="key">The virtual key code.</param>
    /// <returns>The key.</returns>
    private static Key ToLetterKey(uint key) => key switch
    {
        LetterA => Key.A,
        LetterC => Key.C,
        LetterF => Key.F,
        LetterO => Key.O,
        LetterS => Key.S,
        LetterW => Key.W,
        LetterV => Key.V,
        LetterX => Key.X,
        _ => MoreKeys.GetValueOrDefault(key),
    };
}
