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
public static class EvdevInput
{
    /// <summary>The code of the left pointer button.</summary>
    private const uint LeftButtonCode = 0x110;

    /// <summary>The code of the right pointer button.</summary>
    private const uint RightButtonCode = 0x111;

    /// <summary>The code of the middle pointer button.</summary>
    private const uint MiddleButtonCode = 0x112;

    /// <summary>The axis amount a compositor reports for one wheel notch.</summary>
    private const double AxisPerNotch = 15;

    /// <summary>The app key of each code the app has a use for: navigation and editing keys, the letters and digits the shortcuts use, the function keys and the menu key.</summary>
    private static readonly Dictionary<uint, Key> AppKeys = KeyCodes.Read(
        """
        Left=69 Right=6A Up=67 Down=6C PageUp=68 PageDown=6D Home=66 End=6B
        Enter=1C Enter=60 Escape=01 Delete=6F Back=0E Tab=0F Space=39 F2=3C
        Plus=0D Plus=4E Minus=0C Minus=4A A=1E C=2E F=21 O=18
        S=1F W=11 V=2F X=2D B=30 D=20 E=12 G=22
        H=23 M=32 F5=3F F11=57 I=17 N=31 P=19 T=14
        Y=15 Z=2C Comma=33 Period=34 Digit0=0B Digit1=02 Digit2=03 Digit4=05
        F3=3D F4=3E F6=40 F7=41 F9=43 F10=44 Menu=7F J=24
        K=25 L=26 Q=10 R=13 U=16 Digit3=04 Digit5=06 Digit6=07
        Digit7=08 Digit8=09 Digit9=0A F1=3B F8=42 F12=58 Insert=6E
        """);

    /// <summary>Gets the character of each key code without Shift, by position on a US keyboard, with 0 for keys that type nothing.</summary>
    private static ReadOnlySpan<byte> PlainCharacters => "\0\01234567890-=\0\0qwertyuiop[]\0\0asdfghjkl;'`\0\\zxcvbnm,./\0\0\0 "u8;

    /// <summary>Gets the character of each key code with Shift, by position on a US keyboard.</summary>
    private static ReadOnlySpan<byte> ShiftedCharacters => "\0\0!@#$%^&*()_+\0\0QWERTYUIOP{}\0\0ASDFGHJKL:\"~\0|ZXCVBNM<>?\0\0\0 "u8;

    /// <summary>Finds the app key of a key code.</summary>
    /// <param name="code">The key code.</param>
    /// <returns>The key, or <see cref="Key.Other"/> for a key the app has no use for.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Key ToKey(uint code) => AppKeys.GetValueOrDefault(code);

    /// <summary>Turns a button code into a pointer button.</summary>
    /// <param name="code">The button code.</param>
    /// <returns>The button, or <see cref="PointerButtons.None"/> for an extra button.</returns>
    public static PointerButtons ToButton(uint code) => code switch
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
    public static uint ToScalar(uint code, bool shift)
    {
        var table = shift ? ShiftedCharacters : PlainCharacters;
        return code < (uint)table.Length ? table[(int)code] : 0U;
    }

    /// <summary>Turns a wl_pointer axis amount into scroll units. Wayland counts down and right as positive, and the app counts up and left as positive.</summary>
    /// <param name="amount">The axis amount.</param>
    /// <returns>The scroll in notch units.</returns>
    public static int ToScroll(double amount) => (int)Math.Round(-amount * Windowing.Windows.WindowEvent.ScrollNotch / AxisPerNotch);
}
