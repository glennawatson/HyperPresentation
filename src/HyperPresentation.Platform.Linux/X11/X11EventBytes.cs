// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;

namespace HyperPresentation.Platform.Linux.X11;

/// <summary>Reads and writes the raw bytes of the X events the clipboard and drag and drop code works with, on 64 bit Linux.</summary>
/// <remarks>
/// Part of the native layer: it is internal because the byte layout is Xlib's own, which outside code must never depend on.
/// <see cref="X11Clipboard"/> and <see cref="X11Drops"/> are the public types above it, and they take and give
/// <see cref="X11SelectionRequest"/> and <see cref="X11DropMessage"/>.
/// </remarks>
internal static class X11EventBytes
{
    /// <summary>The size of an XEvent union in bytes.</summary>
    internal const int XEventSize = 192;

    /// <summary>The XEvent type of a window gaining the keyboard focus.</summary>
    internal const int FocusInType = 9;

    /// <summary>The XEvent type of a window losing the keyboard focus.</summary>
    internal const int FocusOutType = 10;

    /// <summary>The XEvent type of a window's new size or place.</summary>
    internal const int ConfigureNotifyType = 22;

    /// <summary>The XEvent type of a property change.</summary>
    internal const int PropertyNotifyType = 28;

    /// <summary>The XEvent type of the answer to a selection request.</summary>
    internal const int SelectionNotifyType = 31;

    /// <summary>The XEvent type of a client message.</summary>
    internal const int ClientMessageType = 33;

    /// <summary>The offset of the window in XPropertyEvent.</summary>
    private const int PropertyWindowOffset = 32;

    /// <summary>The offset of the property in XPropertyEvent.</summary>
    private const int PropertyAtomOffset = 40;

    /// <summary>Where a configure event keeps the window that changed.</summary>
    private const int ConfiguredWindowOffset = 40;

    /// <summary>The offset of the state in XPropertyEvent.</summary>
    private const int PropertyStateOffset = 56;

    /// <summary>The state of a deleted property.</summary>
    private const int PropertyDeleted = 1;

    /// <summary>The offset of the requesting window in XSelectionRequestEvent.</summary>
    private const int RequestorOffset = 40;

    /// <summary>The offset of the selection in XSelectionRequestEvent.</summary>
    private const int RequestSelectionOffset = 48;

    /// <summary>The offset of the wanted type in XSelectionRequestEvent.</summary>
    private const int RequestTargetOffset = 56;

    /// <summary>The offset of the property to fill in XSelectionRequestEvent.</summary>
    private const int RequestPropertyOffset = 64;

    /// <summary>The offset of the time in XSelectionRequestEvent.</summary>
    private const int RequestTimeOffset = 72;

    /// <summary>The offset of the requesting window in XSelectionEvent.</summary>
    private const int NotifyRequestorOffset = 32;

    /// <summary>The offset of the selection in XSelectionEvent.</summary>
    private const int NotifySelectionOffset = 40;

    /// <summary>The offset of the type in XSelectionEvent.</summary>
    private const int NotifyTargetOffset = 48;

    /// <summary>The offset of the property in XSelectionEvent.</summary>
    private const int NotifyPropertyOffset = 56;

    /// <summary>The offset of the time in XSelectionEvent.</summary>
    private const int NotifyTimeOffset = 64;

    /// <summary>The offset of x_root in XMotionEvent and XButtonEvent.</summary>
    private const int RootXOffset = 72;

    /// <summary>The offset of y_root in XMotionEvent and XButtonEvent.</summary>
    private const int RootYOffset = 76;

    /// <summary>The offset of the window in a client message.</summary>
    private const int WindowOffset = 32;

    /// <summary>The offset of the message type in a client message.</summary>
    private const int MessageTypeOffset = 40;

    /// <summary>The offset of the format in a client message.</summary>
    private const int FormatOffset = 48;

    /// <summary>The offset of the first value in a client message.</summary>
    private const int DataOffset = 56;

    /// <summary>The number of bits in each value of a client message.</summary>
    private const int ThirtyTwoBits = 32;

    /// <summary>The place of the source window in the values of a message.</summary>
    private const int SourceValue = 0;

    /// <summary>The place of the flags in the values of an enter message.</summary>
    private const int FlagsValue = 1;

    /// <summary>The place of the first offered type in the values of an enter message, and of the time in a drop message.</summary>
    private const int FirstTypeValue = 2;

    /// <summary>The place of the second offered type in the values of an enter message, and of the time in a position message.</summary>
    private const int SecondTypeValue = 3;

    /// <summary>The place of the third and last offered type in the values of an enter message, and of the action in a status message.</summary>
    private const int LastTypeValue = 4;

    /// <summary>The shift that finds the left position in the packed position of a position message.</summary>
    private const int PositionShift = 16;

    /// <summary>The mask that keeps one 16 bit half of the packed position.</summary>
    private const long PositionMask = 0xFFFF;

    /// <summary>Tells whether an event says a window has a new size or place.</summary>
    /// <param name="raw">The event.</param>
    /// <param name="window">The window.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    internal static bool IsConfigureOf(ReadOnlySpan<byte> raw, long window) =>
        raw.Length >= ConfiguredWindowOffset + sizeof(long)
        && MemoryMarshal.Read<int>(raw) == ConfigureNotifyType
        && MemoryMarshal.Read<long>(raw[WindowOffset..]) == window
        && MemoryMarshal.Read<long>(raw[ConfiguredWindowOffset..]) == window;

    /// <summary>Reads a focus change event.</summary>
    /// <param name="raw">The XFocusChangeEvent bytes.</param>
    /// <param name="gained">Receives whether the window gained the focus (FocusIn) or lost it (FocusOut).</param>
    /// <returns><see langword="true"/> when the event is a focus change of a window.</returns>
    internal static bool TryReadFocus(ReadOnlySpan<byte> raw, out bool gained)
    {
        var type = raw.Length < sizeof(int) ? 0 : MemoryMarshal.Read<int>(raw);
        gained = type == FocusInType;
        return type is FocusInType or FocusOutType;
    }

    /// <summary>Reads a property change event.</summary>
    /// <param name="raw">The XPropertyEvent bytes, <see cref="XEventSize"/> of them.</param>
    /// <param name="window">Receives the window whose property changed.</param>
    /// <param name="atom">Receives the property.</param>
    /// <returns><see langword="true"/> when the bytes hold a property change.</returns>
    internal static bool TryReadPropertyChange(ReadOnlySpan<byte> raw, out long window, out long atom)
    {
        window = 0;
        atom = 0;
        if (raw.Length < XEventSize || MemoryMarshal.Read<int>(raw) != PropertyNotifyType)
        {
            return false;
        }

        window = MemoryMarshal.Read<long>(raw[PropertyWindowOffset..]);
        atom = MemoryMarshal.Read<long>(raw[PropertyAtomOffset..]);
        return true;
    }

    /// <summary>Reads a property change that deleted the property.</summary>
    /// <param name="raw">The XPropertyEvent bytes, <see cref="XEventSize"/> of them.</param>
    /// <param name="window">Receives the window.</param>
    /// <param name="atom">Receives the property.</param>
    /// <returns><see langword="true"/> when the bytes say a property was deleted.</returns>
    internal static bool TryReadPropertyDeleted(ReadOnlySpan<byte> raw, out long window, out long atom) =>
        TryReadPropertyChange(raw, out window, out atom) && MemoryMarshal.Read<int>(raw[PropertyStateOffset..]) == PropertyDeleted;

    /// <summary>Reads a selection request.</summary>
    /// <param name="raw">The XSelectionRequestEvent bytes, <see cref="XEventSize"/> of them.</param>
    /// <param name="request">Receives the request.</param>
    /// <returns><see langword="true"/> when the bytes were long enough to hold a request.</returns>
    internal static bool TryReadSelectionRequest(ReadOnlySpan<byte> raw, out X11SelectionRequest request)
    {
        if (raw.Length < XEventSize)
        {
            request = default;
            return false;
        }

        request = new(
            MemoryMarshal.Read<long>(raw[RequestorOffset..]),
            MemoryMarshal.Read<long>(raw[RequestSelectionOffset..]),
            MemoryMarshal.Read<long>(raw[RequestTargetOffset..]),
            MemoryMarshal.Read<long>(raw[RequestPropertyOffset..]),
            MemoryMarshal.Read<long>(raw[RequestTimeOffset..]));
        return true;
    }

    /// <summary>Writes the answer to a selection request.</summary>
    /// <param name="notify">Receives the XSelectionEvent, <see cref="XEventSize"/> bytes.</param>
    /// <param name="request">The request being answered.</param>
    /// <param name="filled">Whether the property was filled; when not, the answer tells the application the request was refused.</param>
    internal static void WriteSelectionNotify(Span<byte> notify, in X11SelectionRequest request, bool filled)
    {
        notify.Clear();
        MemoryMarshal.Write(notify, SelectionNotifyType);
        MemoryMarshal.Write(notify[NotifyRequestorOffset..], request.Requestor);
        MemoryMarshal.Write(notify[NotifySelectionOffset..], request.Selection);
        MemoryMarshal.Write(notify[NotifyTargetOffset..], request.Target);

        // A property of none tells the application its request was refused.
        MemoryMarshal.Write(notify[NotifyPropertyOffset..], filled ? request.Property : 0);
        MemoryMarshal.Write(notify[NotifyTimeOffset..], request.Time);
    }

    /// <summary>Reads a step of the drag and drop protocol.</summary>
    /// <param name="raw">The XEvent bytes, <see cref="XEventSize"/> of them.</param>
    /// <param name="atoms">The atoms of the protocol.</param>
    /// <param name="message">Receives the step.</param>
    /// <returns><see langword="true"/> when the event is a step of the protocol.</returns>
    internal static bool TryReadDropMessage(ReadOnlySpan<byte> raw, in X11DropAtoms atoms, out X11DropMessage message)
    {
        message = default;
        if (raw.Length < XEventSize)
        {
            return false;
        }

        var type = MemoryMarshal.Read<int>(raw);
        if (type == SelectionNotifyType)
        {
            message = new(
                X11DropMessageKind.Converted,
                0,
                0,
                0,
                0,
                0,
                0,
                0,
                0,
                MemoryMarshal.Read<long>(raw[NotifySelectionOffset..]),
                MemoryMarshal.Read<long>(raw[NotifyPropertyOffset..]));
            return true;
        }

        return type == ClientMessageType && TryReadClientMessage(raw, in atoms, out message);
    }

    /// <summary>Writes a reply to the source of a drag.</summary>
    /// <param name="message">Receives the client message, <see cref="XEventSize"/> bytes.</param>
    /// <param name="target">The window the reply is for, which is the source of the drag.</param>
    /// <param name="reply">What the reply says.</param>
    internal static void WriteDropReply(Span<byte> message, long target, in X11DropReply reply)
    {
        message.Clear();
        MemoryMarshal.Write(message, ClientMessageType);
        MemoryMarshal.Write(message[WindowOffset..], target);
        MemoryMarshal.Write(message[MessageTypeOffset..], reply.Type);
        MemoryMarshal.Write(message[FormatOffset..], ThirtyTwoBits);
        var values = MemoryMarshal.Cast<byte, long>(message[DataOffset..]);
        values[SourceValue] = reply.Sender;
        values[FlagsValue] = reply.Flags;

        // The place of the action in a status message is the last of its five values.
        values[LastTypeValue] = reply.Action;
    }

    /// <summary>Writes a client message of five 32 bit values, as the drag and drop protocol sends.</summary>
    /// <param name="message">Receives the message, <see cref="XEventSize"/> bytes.</param>
    /// <param name="target">The window the message is for.</param>
    /// <param name="type">The atom of the message type.</param>
    /// <param name="values">The five values.</param>
    internal static void WriteClientMessage(Span<byte> message, long target, long type, ReadOnlySpan<long> values)
    {
        message.Clear();
        MemoryMarshal.Write(message, ClientMessageType);
        MemoryMarshal.Write(message[WindowOffset..], target);
        MemoryMarshal.Write(message[MessageTypeOffset..], type);
        MemoryMarshal.Write(message[FormatOffset..], ThirtyTwoBits);
        values.CopyTo(MemoryMarshal.Cast<byte, long>(message[DataOffset..]));
    }

    /// <summary>Reads the type and the first two values of a client message.</summary>
    /// <param name="raw">The XEvent bytes.</param>
    /// <param name="type">Receives the atom of the message type.</param>
    /// <param name="source">Receives the first value, the window that sent it.</param>
    /// <param name="flags">Receives the second value.</param>
    /// <returns><see langword="true"/> when the bytes hold a client message.</returns>
    internal static bool TryReadReply(ReadOnlySpan<byte> raw, out long type, out long source, out long flags)
    {
        if (raw.Length < XEventSize || MemoryMarshal.Read<int>(raw) != ClientMessageType)
        {
            type = 0;
            source = 0;
            flags = 0;
            return false;
        }

        type = MemoryMarshal.Read<long>(raw[MessageTypeOffset..]);
        var values = MemoryMarshal.Cast<byte, long>(raw[DataOffset..]);
        source = values[SourceValue];
        flags = values[FlagsValue];
        return true;
    }

    /// <summary>Reads where the pointer is, in root window coordinates, from a motion or button event.</summary>
    /// <param name="raw">The XEvent bytes.</param>
    /// <param name="x">Receives the root x.</param>
    /// <param name="y">Receives the root y.</param>
    /// <returns><see langword="true"/> when the bytes are long enough.</returns>
    internal static bool TryReadRootPoint(ReadOnlySpan<byte> raw, out int x, out int y)
    {
        if (raw.Length < XEventSize)
        {
            x = 0;
            y = 0;
            return false;
        }

        x = MemoryMarshal.Read<int>(raw[RootXOffset..]);
        y = MemoryMarshal.Read<int>(raw[RootYOffset..]);
        return true;
    }

    /// <summary>Names the step a client message type stands for.</summary>
    /// <param name="type">The atom of the message type.</param>
    /// <param name="atoms">The atoms of the protocol.</param>
    /// <param name="kind">Receives the step.</param>
    /// <returns><see langword="true"/> when the type is one of the protocol's steps.</returns>
    private static bool TryKindOf(long type, in X11DropAtoms atoms, out X11DropMessageKind kind)
    {
        if (type == atoms.Enter)
        {
            kind = X11DropMessageKind.Enter;
        }
        else if (type == atoms.Position)
        {
            kind = X11DropMessageKind.Position;
        }
        else if (type == atoms.Leave)
        {
            kind = X11DropMessageKind.Leave;
        }
        else if (type == atoms.Drop)
        {
            kind = X11DropMessageKind.Drop;
        }
        else
        {
            kind = default;
            return false;
        }

        return true;
    }

    /// <summary>Reads a client message that is a step of the drag and drop protocol.</summary>
    /// <param name="raw">The XEvent bytes.</param>
    /// <param name="atoms">The atoms of the protocol.</param>
    /// <param name="message">Receives the step.</param>
    /// <returns><see langword="true"/> when the message is one of the protocol's.</returns>
    private static bool TryReadClientMessage(ReadOnlySpan<byte> raw, in X11DropAtoms atoms, out X11DropMessage message)
    {
        var type = MemoryMarshal.Read<long>(raw[MessageTypeOffset..]);
        var data = MemoryMarshal.Cast<byte, long>(raw[DataOffset..]);
        if (!TryKindOf(type, in atoms, out var kind))
        {
            message = default;
            return false;
        }

        message = StepOf(kind, data);
        return true;
    }

    /// <summary>Reads the values one step of the protocol carries.</summary>
    /// <param name="kind">The step.</param>
    /// <param name="data">The message's values.</param>
    /// <returns>The step; leaving carries its source alone.</returns>
    private static X11DropMessage StepOf(X11DropMessageKind kind, ReadOnlySpan<long> data)
    {
        var source = data[SourceValue];
        if (kind == X11DropMessageKind.Enter)
        {
            return new(kind, source, data[FlagsValue], data[FirstTypeValue], data[SecondTypeValue], data[LastTypeValue], 0, 0, 0, 0, 0);
        }

        if (kind == X11DropMessageKind.Position)
        {
            var x = (int)((data[FirstTypeValue] >> PositionShift) & PositionMask);
            var y = (int)(data[FirstTypeValue] & PositionMask);
            return new(kind, source, 0, 0, 0, 0, x, y, data[SecondTypeValue], 0, 0);
        }

        var time = kind == X11DropMessageKind.Drop ? data[FirstTypeValue] : 0;
        return new(kind, source, 0, 0, 0, 0, 0, 0, time, 0, 0);
    }
}
