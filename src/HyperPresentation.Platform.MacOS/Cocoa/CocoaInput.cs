// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Input;

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>
/// Turns macOS virtual key codes and modifier flags into the app's own input types. The key codes name key positions, so the
/// letter and sign keys are found where a US layout has them; the navigation keys are the same on every layout.
/// </summary>
internal static class CocoaInput
{
    /// <summary>The key code of the A key.</summary>
    private const ushort LetterA = 0;

    /// <summary>The key code of the C key.</summary>
    private const ushort LetterC = 8;

    /// <summary>The key code of the F key.</summary>
    private const ushort LetterF = 3;

    /// <summary>The key code of the O key.</summary>
    private const ushort LetterO = 31;

    /// <summary>The key code of the S key.</summary>
    private const ushort LetterS = 1;

    /// <summary>The key code of the W key.</summary>
    private const ushort LetterW = 13;

    /// <summary>The key code of the V key.</summary>
    private const ushort LetterV = 9;

    /// <summary>The key code of the X key.</summary>
    private const ushort LetterX = 7;

    /// <summary>The key code of the equals key, which is plus with Shift.</summary>
    private const ushort EqualsKey = 24;

    /// <summary>The key code of the minus key.</summary>
    private const ushort MinusKey = 27;

    /// <summary>The key code of Return.</summary>
    private const ushort ReturnKey = 36;

    /// <summary>The key code of Tab.</summary>
    private const ushort TabKey = 48;

    /// <summary>The key code of the space bar.</summary>
    private const ushort SpaceKey = 49;

    /// <summary>The key code of Delete, which removes the character before the caret.</summary>
    private const ushort BackspaceKey = 51;

    /// <summary>The key code of Escape.</summary>
    private const ushort EscapeKey = 53;

    /// <summary>The key code of plus on the number pad.</summary>
    private const ushort PadPlusKey = 69;

    /// <summary>The key code of Enter on the number pad.</summary>
    private const ushort PadEnterKey = 76;

    /// <summary>The key code of minus on the number pad.</summary>
    private const ushort PadMinusKey = 78;

    /// <summary>The key code of Home.</summary>
    private const ushort HomeKey = 115;

    /// <summary>The key code of Page Up.</summary>
    private const ushort PageUpKey = 116;

    /// <summary>The key code of Forward Delete.</summary>
    private const ushort ForwardDeleteKey = 117;

    /// <summary>The key code of End.</summary>
    private const ushort EndKey = 119;

    /// <summary>The key code of F2.</summary>
    private const ushort F2Key = 120;

    /// <summary>The key code of Page Down.</summary>
    private const ushort PageDownKey = 121;

    /// <summary>The key code of the left arrow.</summary>
    private const ushort LeftKey = 123;

    /// <summary>The key code of the right arrow.</summary>
    private const ushort RightKey = 124;

    /// <summary>The key code of the down arrow.</summary>
    private const ushort DownKey = 125;

    /// <summary>The key code of the up arrow.</summary>
    private const ushort UpKey = 126;

    /// <summary>The modifier flag of Shift.</summary>
    private const ulong ShiftFlag = 1 << 17;

    /// <summary>The modifier flag of Control.</summary>
    private const ulong ControlFlag = 1 << 18;

    /// <summary>The modifier flag of Option.</summary>
    private const ulong OptionFlag = 1 << 19;

    /// <summary>The modifier flag of Command.</summary>
    private const ulong CommandFlag = 1 << 20;

    /// <summary>The keys beyond the ones named above: the rest of the letters and digits the shortcuts use, the function keys and the menu key.</summary>
    private static readonly Dictionary<ushort, Key> MoreKeys = new()
    {
        [0x0B] = Key.B,
        [0x02] = Key.D,
        [0x0E] = Key.E,
        [0x05] = Key.G,
        [0x04] = Key.H,
        [0x2E] = Key.M,
        [0x60] = Key.F5,
        [0x67] = Key.F11,
        [0x22] = Key.I,
        [0x2D] = Key.N,
        [0x23] = Key.P,
        [0x11] = Key.T,
        [0x10] = Key.Y,
        [0x06] = Key.Z,
        [0x2B] = Key.Comma,
        [0x2F] = Key.Period,
        [0x1D] = Key.Digit0,
        [0x12] = Key.Digit1,
        [0x13] = Key.Digit2,
        [0x15] = Key.Digit4,
        [0x63] = Key.F3,
        [0x76] = Key.F4,
        [0x61] = Key.F6,
        [0x62] = Key.F7,
        [0x65] = Key.F9,
        [0x6D] = Key.F10,
    };

    /// <summary>Finds the app key of a key code.</summary>
    /// <param name="keyCode">The key code.</param>
    /// <returns>The key, or <see cref="Key.Other"/> for a key the app has no use for.</returns>
    internal static Key ToKey(ushort keyCode) => keyCode switch
    {
        LeftKey => Key.Left,
        RightKey => Key.Right,
        UpKey => Key.Up,
        DownKey => Key.Down,
        PageUpKey => Key.PageUp,
        PageDownKey => Key.PageDown,
        HomeKey => Key.Home,
        EndKey => Key.End,
        _ => ToEditKey(keyCode),
    };

    /// <summary>
    /// Turns modifier flags into the modifier keys held. Command does on a Mac what Control does elsewhere, such as copying and
    /// zooming, so Command is reported as Control and the Mac's own Control key as Meta.
    /// </summary>
    /// <param name="flags">The modifier flags of an event.</param>
    /// <returns>The modifiers.</returns>
    internal static KeyModifiers ToModifiers(ulong flags) =>
        ((flags & ShiftFlag) != 0 ? KeyModifiers.Shift : KeyModifiers.None)
        | ((flags & CommandFlag) != 0 ? KeyModifiers.Control : KeyModifiers.None)
        | ((flags & OptionFlag) != 0 ? KeyModifiers.Alt : KeyModifiers.None)
        | ((flags & ControlFlag) != 0 ? KeyModifiers.Meta : KeyModifiers.None);

    /// <summary>Finds the app key of a code that is not a navigation key.</summary>
    /// <param name="keyCode">The key code.</param>
    /// <returns>The key.</returns>
    private static Key ToEditKey(ushort keyCode) => keyCode switch
    {
        ReturnKey or PadEnterKey => Key.Enter,
        EscapeKey => Key.Escape,
        ForwardDeleteKey => Key.Delete,
        BackspaceKey => Key.Back,
        TabKey => Key.Tab,
        SpaceKey => Key.Space,
        F2Key => Key.F2,
        EqualsKey or PadPlusKey => Key.Plus,
        MinusKey or PadMinusKey => Key.Minus,
        _ => ToLetterKey(keyCode),
    };

    /// <summary>Finds the app key of a letter the app has a shortcut for.</summary>
    /// <param name="keyCode">The key code.</param>
    /// <returns>The key.</returns>
    private static Key ToLetterKey(ushort keyCode) => keyCode switch
    {
        LetterA => Key.A,
        LetterC => Key.C,
        LetterF => Key.F,
        LetterO => Key.O,
        LetterS => Key.S,
        LetterW => Key.W,
        LetterV => Key.V,
        LetterX => Key.X,
        _ => MoreKeys.GetValueOrDefault(keyCode),
    };
}
