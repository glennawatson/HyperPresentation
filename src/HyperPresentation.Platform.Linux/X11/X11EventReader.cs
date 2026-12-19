// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Platform.Linux.X11;

/// <summary>Reads the fields of an XEvent from its raw bytes on 64 bit Linux and translates them into the app's input types.</summary>
/// <remarks>
/// Part of the native layer: it is internal because the byte layout is Xlib's own, which outside code must never depend on. The public
/// types above it, such as <see cref="X11Window"/>, give the app <see cref="WindowEvent"/> values.
/// </remarks>
internal static class X11EventReader
{
    /// <summary>The XEvent type of a key press.</summary>
    private const int KeyPressType = 2;

    /// <summary>The XEvent type of a key release.</summary>
    private const int KeyReleaseType = 3;

    /// <summary>The XEvent type of a button press.</summary>
    private const int ButtonPressType = 4;

    /// <summary>The XEvent type of a button release.</summary>
    private const int ButtonReleaseType = 5;

    /// <summary>The XEvent type of a pointer move.</summary>
    private const int MotionNotifyType = 6;

    /// <summary>The XEvent type when the pointer leaves the window.</summary>
    private const int LeaveNotifyType = 8;

    /// <summary>The XEvent type of an expose.</summary>
    private const int ExposeType = 12;

    /// <summary>The XEvent type of a size or position change.</summary>
    private const int ConfigureNotifyType = 22;

    /// <summary>The XEvent type of a client message.</summary>
    private const int ClientMessageType = 33;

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

    /// <summary>Reads an XEvent into a window event.</summary>
    /// <param name="raw">The bytes of one XEvent union.</param>
    /// <param name="deleteAtom">The WM_DELETE_WINDOW atom.</param>
    /// <param name="windowEvent">Receives the event.</param>
    /// <returns><see langword="true"/> when the event is one the app handles.</returns>
    internal static bool TryRead(ReadOnlySpan<byte> raw, nint deleteAtom, out WindowEvent windowEvent)
    {
        var type = ReadInt(raw, 0);
        windowEvent = type switch
        {
            ClientMessageType when MemoryMarshal.Read<nint>(raw[MessageDataOffset..]) == deleteAtom => new(WindowEventKind.CloseRequested, 0, 0, 0, 0),
            ConfigureNotifyType => new(WindowEventKind.Resized, ReadInt(raw, ConfigureWidthOffset), ReadInt(raw, ConfigureHeightOffset), 0, 0),
            ExposeType => new(WindowEventKind.Exposed, 0, 0, 0, 0),
            KeyPressType => ReadKey(WindowEventKind.KeyDown, raw),
            KeyReleaseType => ReadKey(WindowEventKind.KeyUp, raw),
            ButtonPressType => ReadButton(raw, pressed: true),
            ButtonReleaseType => ReadButton(raw, pressed: false),
            MotionNotifyType => ReadMotion(raw),
            LeaveNotifyType => new(WindowEventKind.PointerLeft, 0, 0, 0, 0),
            _ => default,
        };
        return windowEvent != default;
    }

    /// <summary>Reads the character a key press types, when it types one.</summary>
    /// <param name="raw">The XEvent bytes of a key press.</param>
    /// <param name="typed">Receives the text event.</param>
    /// <returns><see langword="true"/> when the key types a character and neither Control nor Alt is held.</returns>
    internal static bool TryReadText(ReadOnlySpan<byte> raw, out WindowEvent typed)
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
        if (scalar == 0)
        {
            return false;
        }

        typed = new(WindowEventKind.TextInput, ReadInt(raw, InputXOffset), ReadInt(raw, InputYOffset), scalar, (uint)modifiers);
        return true;
    }

    /// <summary>Reads a key event. The key is the one on the key cap without Shift, so Control and a letter is found on any Latin layout.</summary>
    /// <param name="kind">Whether the key went down or came up.</param>
    /// <param name="raw">The XEvent bytes.</param>
    /// <returns>The event.</returns>
    private static WindowEvent ReadKey(WindowEventKind kind, ReadOnlySpan<byte> raw)
    {
        var symbol = (uint)NativeMethods.XLookupKeysym(raw, 0);
        var held = X11Input.HeldAfter(symbol, X11Input.ToModifiers(ReadUInt(raw, InputStateOffset)), kind == WindowEventKind.KeyDown);
        return new(kind, ReadInt(raw, InputXOffset), ReadInt(raw, InputYOffset), (uint)X11Input.ToKey(symbol), (uint)held);
    }

    /// <summary>Reads a button event. X11 reports the wheel as buttons, which become scroll events.</summary>
    /// <param name="raw">The XEvent bytes.</param>
    /// <param name="pressed">Whether the button went down.</param>
    /// <returns>The event, or the default for a wheel release or an extra button.</returns>
    private static WindowEvent ReadButton(ReadOnlySpan<byte> raw, bool pressed)
    {
        var detail = ReadUInt(raw, InputDetailOffset);
        var modifiers = (uint)X11Input.ToModifiers(ReadUInt(raw, InputStateOffset));
        var wheel = X11Input.ToWheel(detail);
        if (wheel != default)
        {
            return pressed ? new(WindowEventKind.Scrolled, wheel.Sideways, wheel.Upward, 0, modifiers) : default;
        }

        var button = (uint)X11Input.ToButton(detail);
        if (button == 0)
        {
            return default;
        }

        return new(pressed ? WindowEventKind.PointerDown : WindowEventKind.PointerUp, ReadInt(raw, InputXOffset), ReadInt(raw, InputYOffset), button, modifiers);
    }

    /// <summary>Reads a pointer move.</summary>
    /// <param name="raw">The XEvent bytes.</param>
    /// <returns>The event.</returns>
    private static WindowEvent ReadMotion(ReadOnlySpan<byte> raw)
    {
        var state = ReadUInt(raw, InputStateOffset);
        return new(
            WindowEventKind.PointerMoved,
            ReadInt(raw, InputXOffset),
            ReadInt(raw, InputYOffset),
            (uint)X11Input.ToHeldButtons(state),
            (uint)X11Input.ToModifiers(state));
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
