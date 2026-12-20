// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Platform.Linux.X11;

/// <summary>Reads the fields of an XEvent from its raw bytes on 64 bit Linux and translates them into the app's input types.</summary>
/// <remarks>
/// Part of the native layer: it is internal because the byte layout is Xlib's own, which outside code must never depend on. The public
/// types above it, such as <see cref="X11Window"/>, give the app typed input.
/// </remarks>
internal static class X11EventReader
{
    /// <summary>The XEvent type of a key press.</summary>
    internal const int KeyPressType = 2;

    /// <summary>The XEvent type of a key release.</summary>
    internal const int KeyReleaseType = 3;

    /// <summary>The XEvent type of a button press.</summary>
    internal const int ButtonPressType = 4;

    /// <summary>The XEvent type of a button release.</summary>
    internal const int ButtonReleaseType = 5;

    /// <summary>The XEvent type of a pointer move.</summary>
    internal const int MotionNotifyType = 6;

    /// <summary>The XEvent type when the pointer leaves the window.</summary>
    internal const int LeaveNotifyType = 8;

    /// <summary>The XEvent type of an expose.</summary>
    internal const int ExposeType = 12;

    /// <summary>The XEvent type of a size or position change.</summary>
    internal const int ConfigureNotifyType = 22;

    /// <summary>The XEvent type of a client message.</summary>
    internal const int ClientMessageType = 33;

    /// <summary>The offset of the width in XConfigureEvent.</summary>
    private const int ConfigureWidthOffset = 56;

    /// <summary>The offset of the height in XConfigureEvent.</summary>
    private const int ConfigureHeightOffset = 60;

    /// <summary>The offset of the first data value in XClientMessageEvent.</summary>
    private const int MessageDataOffset = 56;

    /// <summary>The offset of x in the key, button and motion events.</summary>
    private const int InputXOffset = 64;

    /// <summary>The offset of y in the key, button and motion events.</summary>
    private const int InputYOffset = 68;

    /// <summary>The offset of the modifier and button state in the key, button and motion events.</summary>
    private const int InputStateOffset = 80;

    /// <summary>The offset of the key code or button number in the key and button events.</summary>
    private const int InputDetailOffset = 84;

    /// <summary>The bytes Xlib may write for the characters of one key.</summary>
    private const int TextBuffer = 16;

    /// <summary>Gets whether a client message is the window manager asking to close the window.</summary>
    /// <param name="raw">The XEvent bytes of a client message.</param>
    /// <param name="deleteAtom">The WM_DELETE_WINDOW atom.</param>
    /// <returns><see langword="true"/> for a request to close.</returns>
    internal static bool IsCloseRequest(ReadOnlySpan<byte> raw, nint deleteAtom) => MemoryMarshal.Read<nint>(raw[MessageDataOffset..]) == deleteAtom;

    /// <summary>Reads the size a configure event reports, which may be one no window can have.</summary>
    /// <param name="raw">The XEvent bytes of a configure event.</param>
    /// <returns>The size in pixels.</returns>
    internal static SurfaceSize ReadSize(ReadOnlySpan<byte> raw) => new(ReadInt(raw, ConfigureWidthOffset), ReadInt(raw, ConfigureHeightOffset));

    /// <summary>Reads the character a key press types, when it types one.</summary>
    /// <param name="raw">The XEvent bytes of a key press.</param>
    /// <param name="typed">Receives the character.</param>
    /// <returns><see langword="true"/> when the key types a character and neither Control nor Alt is held.</returns>
    internal static bool TryReadText(ReadOnlySpan<byte> raw, out TypedCharacter typed)
    {
        typed = default;
        var modifiers = X11Input.ToModifiers(ReadUInt(raw, InputStateOffset));
        if ((modifiers & (KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Meta)) != 0)
        {
            return false;
        }

        Span<byte> unused = stackalloc byte[TextBuffer];
        _ = NativeMethods.XLookupString(raw, unused, TextBuffer, out var symbol, 0);
        var scalar = X11Input.ToScalar((uint)symbol);
        if (scalar == 0 || !Rune.TryCreate(scalar, out var character))
        {
            return false;
        }

        typed = new(character, modifiers);
        return true;
    }

    /// <summary>Reads a key event. The key is the one on the key cap without Shift, so Control and a letter is found on any Latin layout.</summary>
    /// <param name="raw">The XEvent bytes.</param>
    /// <param name="pressed">Whether the key went down.</param>
    /// <returns>The key.</returns>
    internal static KeyInput ReadKey(ReadOnlySpan<byte> raw, bool pressed)
    {
        var symbol = (uint)NativeMethods.XLookupKeysym(raw, 0);
        return new(X11Input.ToKey(symbol), X11Input.HeldAfter(symbol, X11Input.ToModifiers(ReadUInt(raw, InputStateOffset)), pressed));
    }

    /// <summary>Reads the scroll of a button event, as X11 reports the wheel as buttons.</summary>
    /// <param name="raw">The XEvent bytes.</param>
    /// <param name="scroll">Receives the scroll.</param>
    /// <returns><see langword="true"/> when the button is the wheel.</returns>
    internal static bool TryReadWheel(ReadOnlySpan<byte> raw, out ScrollInput scroll)
    {
        var wheel = X11Input.ToWheel(ReadUInt(raw, InputDetailOffset));
        scroll = new(wheel.Sideways, wheel.Upward, X11Input.ToModifiers(ReadUInt(raw, InputStateOffset)));
        return wheel != default;
    }

    /// <summary>Reads a button event.</summary>
    /// <param name="raw">The XEvent bytes.</param>
    /// <param name="pointer">Receives the pointer, with the button that changed.</param>
    /// <returns><see langword="false"/> for the wheel and for a button the app has no use for.</returns>
    internal static bool TryReadButton(ReadOnlySpan<byte> raw, out PointerInput pointer)
    {
        var button = X11Input.ToButton(ReadUInt(raw, InputDetailOffset));
        pointer = new(ReadInt(raw, InputXOffset), ReadInt(raw, InputYOffset), button, X11Input.ToModifiers(ReadUInt(raw, InputStateOffset)));
        return button != PointerButtons.None;
    }

    /// <summary>Reads a pointer move.</summary>
    /// <param name="raw">The XEvent bytes.</param>
    /// <returns>The pointer, with the buttons held.</returns>
    internal static PointerInput ReadMotion(ReadOnlySpan<byte> raw)
    {
        var state = ReadUInt(raw, InputStateOffset);
        return new(ReadInt(raw, InputXOffset), ReadInt(raw, InputYOffset), X11Input.ToHeldButtons(state), X11Input.ToModifiers(state));
    }

    /// <summary>Reads a 32 bit integer field of an XEvent.</summary>
    /// <param name="raw">The XEvent bytes.</param>
    /// <param name="offset">The field's offset.</param>
    /// <returns>The value.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int ReadInt(ReadOnlySpan<byte> raw, int offset) => MemoryMarshal.Read<int>(raw[offset..]);

    /// <summary>Reads an unsigned 32 bit field of an XEvent.</summary>
    /// <param name="raw">The XEvent bytes.</param>
    /// <param name="offset">The field's offset.</param>
    /// <returns>The value.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static uint ReadUInt(ReadOnlySpan<byte> raw, int offset) => MemoryMarshal.Read<uint>(raw[offset..]);
}
