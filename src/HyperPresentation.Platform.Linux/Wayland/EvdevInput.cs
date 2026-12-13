// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Core.Input;

namespace HyperPresentation.Platform.Linux.Wayland;

/// <summary>
/// Turns the Linux input codes a Wayland compositor reports into the app's own input types. The codes name key positions, so the
/// letter and sign keys are found where a US layout has them; the navigation keys are the same on every layout.
/// </summary>
internal static class EvdevInput
{
    /// <summary>The code of Escape.</summary>
    private const uint EscapeCode = 1;

    /// <summary>The code of the minus key.</summary>
    private const uint MinusCode = 12;

    /// <summary>The code of the equals key, which is plus with Shift.</summary>
    private const uint EqualsCode = 13;

    /// <summary>The code of Backspace.</summary>
    private const uint BackspaceCode = 14;

    /// <summary>The code of Tab.</summary>
    private const uint TabCode = 15;

    /// <summary>The code of Enter.</summary>
    private const uint EnterCode = 28;

    /// <summary>The code of the A key.</summary>
    private const uint LetterACode = 30;

    /// <summary>The code of the C key.</summary>
    private const uint LetterCCode = 46;

    /// <summary>The code of the F key.</summary>
    private const uint LetterFCode = 33;

    /// <summary>The code of the O key.</summary>
    private const uint LetterOCode = 24;

    /// <summary>The code of the S key.</summary>
    private const uint LetterSCode = 31;

    /// <summary>The code of the W key.</summary>
    private const uint LetterWCode = 17;

    /// <summary>The code of the V key.</summary>
    private const uint LetterVCode = 47;

    /// <summary>The code of the X key.</summary>
    private const uint LetterXCode = 45;

    /// <summary>The code of the space bar.</summary>
    private const uint SpaceCode = 57;

    /// <summary>The code of F2.</summary>
    private const uint F2Code = 60;

    /// <summary>The code of minus on the number pad.</summary>
    private const uint PadMinusCode = 74;

    /// <summary>The code of plus on the number pad.</summary>
    private const uint PadPlusCode = 78;

    /// <summary>The code of Enter on the number pad.</summary>
    private const uint PadEnterCode = 96;

    /// <summary>The code of Home.</summary>
    private const uint HomeCode = 102;

    /// <summary>The code of the up arrow.</summary>
    private const uint UpCode = 103;

    /// <summary>The code of Page Up.</summary>
    private const uint PageUpCode = 104;

    /// <summary>The code of the left arrow.</summary>
    private const uint LeftCode = 105;

    /// <summary>The code of the right arrow.</summary>
    private const uint RightCode = 106;

    /// <summary>The code of End.</summary>
    private const uint EndCode = 107;

    /// <summary>The code of the down arrow.</summary>
    private const uint DownCode = 108;

    /// <summary>The code of Page Down.</summary>
    private const uint PageDownCode = 109;

    /// <summary>The code of Delete.</summary>
    private const uint DeleteCode = 111;

    /// <summary>The code of the left pointer button.</summary>
    private const uint LeftButtonCode = 0x110;

    /// <summary>The code of the right pointer button.</summary>
    private const uint RightButtonCode = 0x111;

    /// <summary>The code of the middle pointer button.</summary>
    private const uint MiddleButtonCode = 0x112;

    /// <summary>The axis amount a compositor reports for one wheel notch.</summary>
    private const double AxisPerNotch = 15;

    /// <summary>The app key of each code the app has a use for: navigation and editing keys, the letters and digits the shortcuts use, the function keys and the menu key.</summary>
    private static readonly Dictionary<uint, Key> AppKeys = new()
    {
        [LeftCode] = Key.Left,
        [RightCode] = Key.Right,
        [UpCode] = Key.Up,
        [DownCode] = Key.Down,
        [PageUpCode] = Key.PageUp,
        [PageDownCode] = Key.PageDown,
        [HomeCode] = Key.Home,
        [EndCode] = Key.End,
        [EnterCode] = Key.Enter,
        [PadEnterCode] = Key.Enter,
        [EscapeCode] = Key.Escape,
        [DeleteCode] = Key.Delete,
        [BackspaceCode] = Key.Back,
        [TabCode] = Key.Tab,
        [SpaceCode] = Key.Space,
        [F2Code] = Key.F2,
        [EqualsCode] = Key.Plus,
        [PadPlusCode] = Key.Plus,
        [MinusCode] = Key.Minus,
        [PadMinusCode] = Key.Minus,
        [LetterACode] = Key.A,
        [LetterCCode] = Key.C,
        [LetterFCode] = Key.F,
        [LetterOCode] = Key.O,
        [LetterSCode] = Key.S,
        [LetterWCode] = Key.W,
        [LetterVCode] = Key.V,
        [LetterXCode] = Key.X,
        [0x30] = Key.B,
        [0x20] = Key.D,
        [0x12] = Key.E,
        [0x22] = Key.G,
        [0x23] = Key.H,
        [0x32] = Key.M,
        [0x3F] = Key.F5,
        [0x57] = Key.F11,
        [0x17] = Key.I,
        [0x31] = Key.N,
        [0x19] = Key.P,
        [0x14] = Key.T,
        [0x15] = Key.Y,
        [0x2C] = Key.Z,
        [0x33] = Key.Comma,
        [0x34] = Key.Period,
        [0x0B] = Key.Digit0,
        [0x02] = Key.Digit1,
        [0x03] = Key.Digit2,
        [0x05] = Key.Digit4,
        [0x3D] = Key.F3,
        [0x3E] = Key.F4,
        [0x40] = Key.F6,
        [0x41] = Key.F7,
        [0x43] = Key.F9,
        [0x44] = Key.F10,
        [0x7F] = Key.Menu,
        [0x24] = Key.J,
        [0x25] = Key.K,
        [0x26] = Key.L,
        [0x10] = Key.Q,
        [0x13] = Key.R,
        [0x16] = Key.U,
        [0x04] = Key.Digit3,
        [0x06] = Key.Digit5,
        [0x07] = Key.Digit6,
        [0x08] = Key.Digit7,
        [0x09] = Key.Digit8,
        [0x0A] = Key.Digit9,
        [0x3B] = Key.F1,
        [0x42] = Key.F8,
        [0x58] = Key.F12,
        [0x6E] = Key.Insert,
    };

    /// <summary>Gets the character of each key code without Shift, by position on a US keyboard, with 0 for keys that type nothing.</summary>
    private static ReadOnlySpan<byte> PlainCharacters => "\0\01234567890-=\0\0qwertyuiop[]\0\0asdfghjkl;'`\0\\zxcvbnm,./\0\0\0 "u8;

    /// <summary>Gets the character of each key code with Shift, by position on a US keyboard.</summary>
    private static ReadOnlySpan<byte> ShiftedCharacters => "\0\0!@#$%^&*()_+\0\0QWERTYUIOP{}\0\0ASDFGHJKL:\"~\0|ZXCVBNM<>?\0\0\0 "u8;

    /// <summary>Finds the app key of a key code.</summary>
    /// <param name="code">The key code.</param>
    /// <returns>The key, or <see cref="Key.Other"/> for a key the app has no use for.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static Key ToKey(uint code) => AppKeys.GetValueOrDefault(code);

    /// <summary>Turns a button code into a pointer button.</summary>
    /// <param name="code">The button code.</param>
    /// <returns>The button, or <see cref="PointerButtons.None"/> for an extra button.</returns>
    internal static PointerButtons ToButton(uint code) => code switch
    {
        LeftButtonCode => PointerButtons.Left,
        MiddleButtonCode => PointerButtons.Middle,
        RightButtonCode => PointerButtons.Right,
        _ => PointerButtons.None,
    };

    /// <summary>Finds the character a key types, by its position on a US keyboard.</summary>
    /// <param name="code">The evdev key code.</param>
    /// <param name="shift">Whether Shift is held.</param>
    /// <returns>The Unicode scalar value, or 0 for a key that types nothing.</returns>
    internal static uint ToScalar(uint code, bool shift)
    {
        var table = shift ? ShiftedCharacters : PlainCharacters;
        return code < (uint)table.Length ? table[(int)code] : 0U;
    }

    /// <summary>Turns a wl_pointer axis amount into scroll units. Wayland counts down and right as positive, and the app counts up and left as positive.</summary>
    /// <param name="amount">The axis amount.</param>
    /// <returns>The scroll in notch units.</returns>
    internal static int ToScroll(double amount) => (int)Math.Round(-amount * Windowing.Windows.WindowEvent.ScrollNotch / AxisPerNotch);
}
