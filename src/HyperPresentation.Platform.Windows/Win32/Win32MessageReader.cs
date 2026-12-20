// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using System.Text;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Platform.Windows.Win32;

/// <summary>Reads the parameters of Win32 window messages as typed input.</summary>
[SupportedOSPlatform("windows")]
public static class Win32MessageReader
{
    /// <summary>The WM_CLOSE message.</summary>
    /// <remarks>Internal: a visible const is copied into callers, and a switch here needs it as a const.</remarks>
    internal const uint Close = 0x0010;

    /// <summary>The WM_SIZE message.</summary>
    /// <remarks>Internal: a visible const is copied into callers, and a switch here needs it as a const.</remarks>
    internal const uint Size = 0x0005;

    /// <summary>The WM_PAINT message.</summary>
    /// <remarks>Internal: a visible const is copied into callers, and a switch here needs it as a const.</remarks>
    internal const uint Paint = 0x000F;

    /// <summary>The WM_KEYDOWN message.</summary>
    internal const uint KeyDown = 0x0100;

    /// <summary>The WM_KEYUP message.</summary>
    internal const uint KeyUp = 0x0101;

    /// <summary>The WM_SYSKEYDOWN message, sent for keys pressed with Alt.</summary>
    internal const uint SysKeyDown = 0x0104;

    /// <summary>The WM_SYSKEYUP message.</summary>
    internal const uint SysKeyUp = 0x0105;

    /// <summary>The WM_MOUSEMOVE message.</summary>
    internal const uint MouseMove = 0x0200;

    /// <summary>The message sent once when the pointer leaves the client area.</summary>
    internal const uint MouseLeave = 0x02A3;

    /// <summary>The WM_MOUSEWHEEL message.</summary>
    internal const uint MouseWheel = 0x020A;

    /// <summary>The WM_MOUSEHWHEEL message.</summary>
    internal const uint MouseHorizontalWheel = 0x020E;

    /// <summary>The WM_CHAR message, which carries one UTF-16 unit of typed text.</summary>
    internal const uint Character = 0x0102;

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

    /// <summary>The first character that prints. The ones below it are control codes, such as the one Control and a letter make.</summary>
    private const nuint FirstPrinting = 0x20;

    /// <summary>The amount Windows reports for one notch of the wheel.</summary>
    /// <remarks>Source: <c>WHEEL_DELTA</c> in winuser.h.</remarks>
    private const double NotchDelta = 120;

    /// <summary>The primary value of WM_SIZE when the window is minimised.</summary>
    private const nuint SizeMinimized = 1;

    /// <summary>The bits in a 16 bit half word.</summary>
    private const int HalfWord = 16;

    /// <summary>The mask of a 16 bit half word.</summary>
    private const int HalfMask = 0xFFFF;

    /// <summary>Gets whether a size message gives a size, as one sent for a minimised window does not.</summary>
    /// <param name="primary">The first parameter of <c>WM_SIZE</c>.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    public static bool HasSize(nuint primary) => primary != SizeMinimized;

    /// <summary>Reads the size of a size message, which may be one no window can have.</summary>
    /// <param name="secondary">The second parameter of <c>WM_SIZE</c>.</param>
    /// <returns>The size in pixels.</returns>
    public static SurfaceSize ReadSize(nint secondary) => new(LowWord(secondary), HighWord(secondary));

    /// <summary>Gets the button a message says went down.</summary>
    /// <param name="message">The message number.</param>
    /// <returns>The button, or <see cref="PointerButtons.None"/> for another message.</returns>
    public static PointerButtons Pressed(uint message) => message switch
    {
        LeftDown => PointerButtons.Left,
        RightDown => PointerButtons.Right,
        MiddleDown => PointerButtons.Middle,
        _ => PointerButtons.None,
    };

    /// <summary>Gets the button a message says came up.</summary>
    /// <param name="message">The message number.</param>
    /// <returns>The button, or <see cref="PointerButtons.None"/> for another message.</returns>
    public static PointerButtons Released(uint message) => message switch
    {
        LeftUp => PointerButtons.Left,
        RightUp => PointerButtons.Right,
        MiddleUp => PointerButtons.Middle,
        _ => PointerButtons.None,
    };

    /// <summary>Reads the pointer of a button message.</summary>
    /// <param name="secondary">The second parameter, which holds the position.</param>
    /// <param name="button">The button that changed.</param>
    /// <param name="held">The modifier keys held.</param>
    /// <returns>The pointer.</returns>
    public static PointerInput ReadPointer(nint secondary, PointerButtons button, KeyModifiers held) =>
        new(SignedLowWord(secondary), SignedHighWord(secondary), button, held);

    /// <summary>Reads the pointer of a move message.</summary>
    /// <param name="primary">The first parameter, which holds the buttons down.</param>
    /// <param name="secondary">The second parameter, which holds the position.</param>
    /// <param name="held">The modifier keys held.</param>
    /// <returns>The pointer.</returns>
    public static PointerInput ReadMove(nuint primary, nint secondary, KeyModifiers held) =>
        new(SignedLowWord(secondary), SignedHighWord(secondary), Win32Input.ToHeldButtons(primary), held);

    /// <summary>Reads a turn of the wheel. Windows counts a tilt to the right as positive, and the app counts left as positive.</summary>
    /// <param name="message">The wheel message.</param>
    /// <param name="primary">The first parameter, which holds the amount.</param>
    /// <param name="held">The modifier keys held.</param>
    /// <returns>The scroll.</returns>
    public static ScrollInput ReadWheel(uint message, nuint primary, KeyModifiers held)
    {
        var notches = WheelDelta(primary) / NotchDelta;
        return message == MouseWheel ? new(0, notches, held) : new(-notches, 0, held);
    }

    /// <summary>Reads the character of a character message.</summary>
    /// <param name="primary">The first parameter, which holds one UTF-16 unit.</param>
    /// <param name="held">The modifier keys held.</param>
    /// <param name="typed">Receives the character.</param>
    /// <returns><see langword="true"/> for a character that prints.</returns>
    public static bool TryReadText(nuint primary, KeyModifiers held, out TypedCharacter typed)
    {
        typed = default;

        // Windows sends a character outside the basic plane as two halves, which no window control types yet, so only whole characters pass.
        if (primary < FirstPrinting || !Rune.TryCreate((char)primary, out var character))
        {
            return false;
        }

        typed = new(character, held);
        return true;
    }

    /// <summary>Gets the low 16 bits, unsigned.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The low word.</returns>
    private static int LowWord(nint value) => (int)(value & HalfMask);

    /// <summary>Gets the high 16 bits of the low 32 bits, unsigned.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The high word.</returns>
    private static int HighWord(nint value) => (int)((value >> HalfWord) & HalfMask);

    /// <summary>Gets the low 16 bits, signed, as mouse coordinates are on a multi monitor desktop.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The low word.</returns>
    private static int SignedLowWord(nint value) => (short)(value & HalfMask);

    /// <summary>Gets the high 16 bits of the low 32 bits, signed.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The high word.</returns>
    private static int SignedHighWord(nint value) => (short)((value >> HalfWord) & HalfMask);

    /// <summary>Gets the wheel amount, which is in the high word of primary and signed.</summary>
    /// <param name="primary">The first parameter.</param>
    /// <returns>The wheel amount.</returns>
    private static int WheelDelta(nuint primary) => (short)((primary >> HalfWord) & HalfMask);
}
