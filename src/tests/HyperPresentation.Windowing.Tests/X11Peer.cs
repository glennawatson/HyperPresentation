// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text;
using LinuxNative = HyperPresentation.Platform.Linux.X11.NativeMethods;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// A second connection to the X server that plays the other programs a window meets: it sends the window input and messages,
/// owns and asks for selections, and changes the desktop's settings on the root window.
/// </summary>
[DebuggerDisplay("X11Peer: window {Window}")]
internal sealed unsafe class X11Peer : IDisposable
{
    /// <summary>The size of an X event in bytes.</summary>
    private const int XEventSize = 192;

    /// <summary>The event type of a selection request.</summary>
    private const int SelectionRequestType = 30;

    /// <summary>The event type that says a selection was converted.</summary>
    private const int SelectionNotifyType = 31;

    /// <summary>The event type of a client message.</summary>
    private const int ClientMessageType = 33;

    /// <summary>The event type of a size or position change.</summary>
    private const int ConfigureNotifyType = 22;

    /// <summary>The offset of the window in a client message.</summary>
    private const int WindowOffset = 32;

    /// <summary>The offset of the message type in a client message.</summary>
    private const int MessageTypeOffset = 40;

    /// <summary>The offset of the format in a client message.</summary>
    private const int FormatOffset = 48;

    /// <summary>The offset of the first value in a client message.</summary>
    private const int DataOffset = 56;

    /// <summary>The offset of the window in a key, button or motion event.</summary>
    private const int InputWindowOffset = 32;

    /// <summary>The offset of x in a key, button or motion event.</summary>
    private const int InputXOffset = 64;

    /// <summary>The offset of y in a key, button or motion event.</summary>
    private const int InputYOffset = 68;

    /// <summary>The offset of the state in a key, button or motion event.</summary>
    private const int InputStateOffset = 80;

    /// <summary>The offset of the key code or button in a key or button event.</summary>
    private const int InputDetailOffset = 84;

    /// <summary>The offset of the window a configure event is about.</summary>
    private const int ConfigureWindowOffset = 40;

    /// <summary>The offset of the width in a configure event.</summary>
    private const int ConfigureWidthOffset = 56;

    /// <summary>The offset of the height in a configure event.</summary>
    private const int ConfigureHeightOffset = 60;

    /// <summary>The offset of the requestor in a selection request.</summary>
    private const int RequestorOffset = 40;

    /// <summary>The offset of the selection in a selection request.</summary>
    private const int RequestSelectionOffset = 48;

    /// <summary>The offset of the target in a selection request.</summary>
    private const int RequestTargetOffset = 56;

    /// <summary>The offset of the property in a selection request.</summary>
    private const int RequestPropertyOffset = 64;

    /// <summary>The offset of the requestor in a selection notify event.</summary>
    private const int NotifyRequestorOffset = 32;

    /// <summary>The offset of the selection in a selection notify event.</summary>
    private const int NotifySelectionOffset = 40;

    /// <summary>The offset of the target in a selection notify event.</summary>
    private const int NotifyTargetOffset = 48;

    /// <summary>The offset of the property in a selection notify event.</summary>
    private const int NotifyPropertyOffset = 56;

    /// <summary>The number of bits in each value of a client message.</summary>
    private const int ThirtyTwoBits = 32;

    /// <summary>The number of bits in each byte of text.</summary>
    private const int EightBits = 8;

    /// <summary>The place of the second value in a client message.</summary>
    private const int SecondValue = 1;

    /// <summary>The place of the third value in a client message.</summary>
    private const int ThirdValue = 2;

    /// <summary>The place of the fourth value in a client message.</summary>
    private const int FourthValue = 3;

    /// <summary>The place of the fifth value in a client message.</summary>
    private const int FifthValue = 4;

    /// <summary>The predefined atom of Latin-1 text.</summary>
    private const nint StringType = 31;

    /// <summary>The predefined atom of the type that lists atoms.</summary>
    private const nint AtomType = 4;

    /// <summary>The wish to be told when a window's structure changes, and to have a say in it.</summary>
    private const nint StructureMask = (1 << 20) | (1 << 19);

    /// <summary>The longest property read, in 32-bit units.</summary>
    private const nint MostUnits = 1 << 16;

    /// <summary>The connection.</summary>
    private readonly nint _display;

    /// <summary>The events taken while answering requests, which the next drain gives back.</summary>
    private readonly ConcurrentQueue<PeerEvent> _stashed = [];

    /// <summary>One once the connection is closed.</summary>
    private int _disposed;

    /// <summary>Initializes a new instance of the <see cref="X11Peer"/> class.</summary>
    /// <param name="name">The display name of the X server.</param>
    /// <exception cref="InvalidOperationException">The server cannot be reached.</exception>
    internal X11Peer(string name)
    {
        Platform.Linux.LinuxLibraries.Register();
        var bytes = Encoding.ASCII.GetBytes($"{name}\0");
        fixed (byte* text = bytes)
        {
            _display = LinuxNative.XOpenDisplay(text);
        }

        if (_display == 0)
        {
            throw new InvalidOperationException("The peer could not reach the X server.");
        }

        Window = LinuxNative.XCreateSimpleWindow(_display, Root, 0, 0, 1, 1, 0, 0, 0);
    }

    /// <summary>Finalizes an instance of the <see cref="X11Peer"/> class, closing a connection that was never let go.</summary>
    ~X11Peer() => Close();

    /// <summary>Gets the peer's connection to the server.</summary>
    internal nint Display => _display;

    /// <summary>Gets the peer's own window, which owns selections and receives replies.</summary>
    internal nint Window { get; }

    /// <summary>Gets the root window of the screen.</summary>
    internal nint Root => LinuxNative.XRootWindow(_display, 0);

    /// <summary>Gets how many events were set aside while requests were answered, which is safe to read from another thread.</summary>
    internal int StashedCount => _stashed.Count;

    /// <inheritdoc/>
    public void Dispose()
    {
        Close();
        GC.SuppressFinalize(this);
    }

    /// <summary>Gets an atom by name.</summary>
    /// <param name="name">The name.</param>
    /// <returns>The atom.</returns>
    internal nint Atom(string name)
    {
        var bytes = Encoding.ASCII.GetBytes($"{name}\0");
        fixed (byte* pointer = bytes)
        {
            return LinuxNative.XInternAtom(_display, pointer, 0);
        }
    }

    /// <summary>Sends a client message to a window.</summary>
    /// <param name="target">The window.</param>
    /// <param name="message">What the message says.</param>
    internal void SendMessage(nint target, in PeerMessage message)
    {
        var bytes = new byte[XEventSize];
        fixed (byte* raw = bytes)
        {
            *(int*)raw = ClientMessageType;
            *(nint*)(raw + WindowOffset) = target;
            *(nint*)(raw + MessageTypeOffset) = Atom(message.Type);
            *(int*)(raw + FormatOffset) = ThirtyTwoBits;
            var values = (long*)(raw + DataOffset);
            values[0] = message.First;
            values[SecondValue] = message.Second;
            values[ThirdValue] = message.Third;
            values[FourthValue] = message.Fourth;
            values[FifthValue] = message.Fifth;
            _ = LinuxNative.XSendEvent(_display, target, 0, 0, raw);
        }

        Sync();
    }

    /// <summary>Sends a key, button or motion event to a window.</summary>
    /// <param name="target">The window.</param>
    /// <param name="input">What the event says.</param>
    internal void SendInput(nint target, PeerInput input)
    {
        var bytes = new byte[XEventSize];
        fixed (byte* raw = bytes)
        {
            *(int*)raw = input.Type;
            *(nint*)(raw + InputWindowOffset) = target;
            *(int*)(raw + InputXOffset) = input.X;
            *(int*)(raw + InputYOffset) = input.Y;
            *(uint*)(raw + InputStateOffset) = input.State;
            *(uint*)(raw + InputDetailOffset) = input.Detail;
            _ = LinuxNative.XSendEvent(_display, target, 0, 0, raw);
        }

        Sync();
    }

    /// <summary>Sends an event that carries nothing but its type, such as an expose or a pointer leaving.</summary>
    /// <param name="target">The window.</param>
    /// <param name="type">The event type.</param>
    internal void SendPlain(nint target, int type)
    {
        var bytes = new byte[XEventSize];
        fixed (byte* raw = bytes)
        {
            *(int*)raw = type;
            *(nint*)(raw + WindowOffset) = target;
            _ = LinuxNative.XSendEvent(_display, target, 0, 0, raw);
        }

        Sync();
    }

    /// <summary>Sends a size change to a window, as the server reports one.</summary>
    /// <param name="target">The window.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    internal void SendConfigure(nint target, int width, int height)
    {
        var bytes = new byte[XEventSize];
        fixed (byte* raw = bytes)
        {
            *(int*)raw = ConfigureNotifyType;
            *(nint*)(raw + ConfigureWindowOffset) = target;
            *(int*)(raw + ConfigureWidthOffset) = width;
            *(int*)(raw + ConfigureHeightOffset) = height;
            _ = LinuxNative.XSendEvent(_display, target, 0, 0, raw);
        }

        Sync();
    }

    /// <summary>Sets a text property on the root window, as a desktop does with its resource text.</summary>
    /// <param name="property">The property name.</param>
    /// <param name="text">The text.</param>
    internal void SetRootText(string property, string text)
    {
        var bytes = Encoding.UTF8.GetBytes(text);
        fixed (byte* data = bytes)
        {
            _ = LinuxNative.XChangeProperty(_display, Root, Atom(property), StringType, EightBits, 0, data, bytes.Length);
        }

        Sync();
    }

    /// <summary>Sets a property of 32-bit numbers on the root window, which is not the text a desktop's resource property holds.</summary>
    /// <param name="property">The property name.</param>
    /// <param name="values">The numbers.</param>
    internal void SetRootNumbers(string property, long[] values)
    {
        fixed (long* data = values)
        {
            _ = LinuxNative.XChangeProperty(_display, Root, Atom(property), AtomType, ThirtyTwoBits, 0, (byte*)data, values.Length);
        }

        Sync();
    }

    /// <summary>Removes a property from the root window.</summary>
    /// <param name="property">The property name.</param>
    internal void RemoveRootProperty(string property)
    {
        nint type;
        int format;
        nuint count;
        nuint remaining;
        byte* data;
        if (LinuxNative.XGetWindowProperty(_display, Root, Atom(property), 0, MostUnits, 1, 0, &type, &format, &count, &remaining, &data) == 0 && data is not null)
        {
            _ = LinuxNative.XFree(data);
        }

        Sync();
    }

    /// <summary>Sets a property of 32-bit values on the peer's own window.</summary>
    /// <param name="property">The property name.</param>
    /// <param name="values">The values, which are atoms.</param>
    internal void SetOwnAtoms(string property, long[] values) => SetAtoms(Window, property, values);

    /// <summary>Sets a property of atoms on any window, as a window manager does with the state of a window.</summary>
    /// <param name="window">The window.</param>
    /// <param name="property">The property name.</param>
    /// <param name="values">The values, which are atoms.</param>
    internal void SetAtoms(nint window, string property, long[] values)
    {
        fixed (long* data = values)
        {
            _ = LinuxNative.XChangeProperty(_display, window, Atom(property), AtomType, ThirtyTwoBits, 0, (byte*)data, values.Length);
        }

        Sync();
    }

    /// <summary>Asks to be told about the structure messages sent to the root window, which is what a window manager receives.</summary>
    internal void WatchRoot()
    {
        _ = LinuxNative.XSelectInput(_display, Root, StructureMask);
        Sync();
    }

    /// <summary>Asks the server which window owns a selection now.</summary>
    /// <param name="selection">The name of the selection.</param>
    /// <returns>The owning window, or 0 when nothing owns it.</returns>
    internal nint SelectionOwner(string selection) => LinuxNative.XGetSelectionOwner(_display, Atom(selection));

    /// <summary>Takes a selection for the peer's window.</summary>
    /// <param name="selection">The name of the selection.</param>
    internal void OwnSelection(string selection)
    {
        _ = LinuxNative.XSetSelectionOwner(_display, Atom(selection), Window, 0);
        Sync();
    }

    /// <summary>Asks the owner of a selection for it, into a property of the peer's window.</summary>
    /// <param name="selection">The name of the selection.</param>
    /// <param name="target">The name of the type wanted.</param>
    /// <param name="property">The name of the property for the answer, or <see langword="null"/> to name none, as older programs do.</param>
    internal void RequestSelection(string selection, string target, string? property)
    {
        _ = LinuxNative.XConvertSelection(_display, Atom(selection), Atom(target), property is null ? 0 : Atom(property), Window, 0);
        Sync();
    }

    /// <summary>Reads a property of the peer's own window.</summary>
    /// <param name="property">The property name.</param>
    /// <returns>The property, or <see langword="null"/> when the window has none.</returns>
    internal PeerProperty? ReadOwnProperty(string property)
    {
        nint type;
        int format;
        nuint count;
        nuint remaining;
        byte* data;
        if (LinuxNative.XGetWindowProperty(_display, Window, Atom(property), 0, MostUnits, 1, 0, &type, &format, &count, &remaining, &data) != 0 || data is null)
        {
            return null;
        }

        // Xlib hands back each 32-bit value as a C long.
        var width = format == ThirtyTwoBits ? sizeof(long) : format / EightBits;
        var bytes = new ReadOnlySpan<byte>(data, checked((int)count * width)).ToArray();
        _ = LinuxNative.XFree(data);
        return new(format, bytes);
    }

    /// <summary>Takes every event waiting for the peer.</summary>
    /// <returns>The events, oldest first.</returns>
    internal List<PeerEvent> Drain()
    {
        var events = new List<PeerEvent>();
        while (_stashed.TryDequeue(out var stashed))
        {
            events.Add(stashed);
        }

        byte* raw = stackalloc byte[XEventSize];
        while (LinuxNative.XPending(_display) > 0)
        {
            _ = LinuxNative.XNextEvent(_display, raw);
            events.Add(Read(raw));
        }

        return events;
    }

    /// <summary>Answers every request for a selection that is waiting for the peer.</summary>
    /// <param name="mode">How requests are answered.</param>
    /// <param name="text">The text given when the mode is <see cref="PeerSelectionMode.Text"/>.</param>
    internal void AnswerPending(PeerSelectionMode mode, string text)
    {
        byte* raw = stackalloc byte[XEventSize];
        while (LinuxNative.XPending(_display) > 0)
        {
            _ = LinuxNative.XNextEvent(_display, raw);
            if (*(int*)raw != SelectionRequestType)
            {
                // Anything else is for the next Drain, such as the window's replies to a drag.
                _stashed.Enqueue(Read(raw));
            }
            else if (mode != PeerSelectionMode.Silent)
            {
                Reply(raw, mode, text);
            }
        }
    }

    /// <summary>Reads the fields of an event the tests look at.</summary>
    /// <param name="raw">The bytes of the X event.</param>
    /// <returns>The fields that were read.</returns>
    private static PeerEvent Read(byte* raw)
    {
        var type = *(int*)raw;
        if (type == ClientMessageType)
        {
            var values = (long*)(raw + DataOffset);
            return new(type, *(long*)(raw + MessageTypeOffset), values[SecondValue], values[FifthValue], 0, values[0]);
        }

        return new(type, 0, 0, 0, type == SelectionNotifyType ? *(long*)(raw + NotifyPropertyOffset) : 0, 0);
    }

    /// <summary>Sends the requests waiting and waits until the server has handled them, so what they changed can be seen from another connection.</summary>
    private void Sync()
    {
        // Asking who owns a selection always waits for the server's answer, which comes only after the requests sent before it. Interning
        // an atom does not do: Xlib answers a name it has seen before from its own cache, sending nothing.
        _ = LinuxNative.XGetSelectionOwner(_display, Atom("HYPERPRESENTATION_SYNC"));
    }

    /// <summary>Lets go of the X connection, which happens once however often it is asked.</summary>
    private void Close()
    {
        if (Interlocked.Exchange(ref _disposed, 1) == 0)
        {
            _ = LinuxNative.XCloseDisplay(_display);
        }
    }

    /// <summary>Answers one request for the selection.</summary>
    /// <param name="request">The selection request event.</param>
    /// <param name="mode">How the request is answered.</param>
    /// <param name="text">The text to give.</param>
    private void Reply(byte* request, PeerSelectionMode mode, string text)
    {
        var requestor = *(nint*)(request + RequestorOffset);
        var target = *(nint*)(request + RequestTargetOffset);
        var property = mode == PeerSelectionMode.Refuse ? 0 : *(nint*)(request + RequestPropertyOffset);
        if (property != 0 && mode != PeerSelectionMode.Missing)
        {
            Fill(requestor, target, property, mode, text);
        }

        var bytes = new byte[XEventSize];
        fixed (byte* notify = bytes)
        {
            *(int*)notify = SelectionNotifyType;
            *(nint*)(notify + NotifyRequestorOffset) = requestor;
            *(nint*)(notify + NotifySelectionOffset) = *(nint*)(request + RequestSelectionOffset);
            *(nint*)(notify + NotifyTargetOffset) = target;
            *(nint*)(notify + NotifyPropertyOffset) = property;
            _ = LinuxNative.XSendEvent(_display, requestor, 0, 0, notify);
        }

        Sync();
    }

    /// <summary>Writes the answer into the property the requestor named.</summary>
    /// <param name="requestor">The asking window.</param>
    /// <param name="target">The type asked for.</param>
    /// <param name="property">The property to fill.</param>
    /// <param name="mode">How the request is answered.</param>
    /// <param name="text">The text to give.</param>
    private void Fill(nint requestor, nint target, nint property, PeerSelectionMode mode, string text)
    {
        if (mode == PeerSelectionMode.WrongFormat)
        {
            long atom = target;
            _ = LinuxNative.XChangeProperty(_display, requestor, property, AtomType, ThirtyTwoBits, 0, (byte*)&atom, 1);
            return;
        }

        var bytes = Encoding.UTF8.GetBytes(text);
        fixed (byte* data = bytes)
        {
            _ = LinuxNative.XChangeProperty(_display, requestor, property, target, EightBits, 0, data, bytes.Length);
        }
    }
}
