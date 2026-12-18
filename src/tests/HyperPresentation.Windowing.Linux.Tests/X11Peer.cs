// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using HyperPresentation.Platform.Linux.X11;
using Microsoft.Extensions.Logging.Abstractions;
using LinuxNative = HyperPresentation.Platform.Linux.X11.NativeMethods;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// A second connection to the X server that plays the other programs a window meets: it sends the window input and messages,
/// owns and asks for selections, and changes the desktop's settings on the root window.
/// </summary>
[DebuggerDisplay("X11Peer: window {Window}")]
internal sealed class X11Peer : IDisposable
{
    /// <summary>The most of a property read as text, in 32-bit units.</summary>
    private const int TextUnits = 1024;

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

    /// <summary>Where a configure event keeps the window it is told on.</summary>
    private const int ConfigureEventOffset = 32;

    /// <summary>The mask of those watching a window's size.</summary>
    private const nint RootStructureMask = 1 << 17;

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
        _display = LinuxNative.XOpenDisplay(Encoding.ASCII.GetBytes($"{name}\0"));
        if (_display == 0)
        {
            throw new InvalidOperationException("The peer could not reach the X server.");
        }

        // The peer asks about windows that are gone on purpose, so the errors the server gives it are the peer's own and are dropped.
        X11ErrorHandler.Register(_display, NullLogger.Instance);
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
    internal nint Atom(string name) => LinuxNative.XInternAtom(_display, Encoding.ASCII.GetBytes($"{name}\0"), 0);

    /// <summary>Sends a client message to a window.</summary>
    /// <param name="target">The window.</param>
    /// <param name="message">What the message says.</param>
    internal void SendMessage(nint target, in PeerMessage message)
    {
        var raw = new byte[XEventSize];
        MemoryMarshal.Write(raw, ClientMessageType);
        MemoryMarshal.Write(raw.AsSpan(WindowOffset), target);
        MemoryMarshal.Write(raw.AsSpan(MessageTypeOffset), Atom(message.Type));
        MemoryMarshal.Write(raw.AsSpan(FormatOffset), ThirtyTwoBits);
        var values = MemoryMarshal.Cast<byte, long>(raw.AsSpan(DataOffset));
        values[0] = message.First;
        values[SecondValue] = message.Second;
        values[ThirdValue] = message.Third;
        values[FourthValue] = message.Fourth;
        values[FifthValue] = message.Fifth;
        _ = LinuxNative.XSendEvent(_display, target, 0, 0, raw);
        Sync();
    }

    /// <summary>Sends a key, button or motion event to a window.</summary>
    /// <param name="target">The window.</param>
    /// <param name="input">What the event says.</param>
    internal void SendInput(nint target, PeerInput input)
    {
        var raw = new byte[XEventSize];
        MemoryMarshal.Write(raw, input.Type);
        MemoryMarshal.Write(raw.AsSpan(InputWindowOffset), target);
        MemoryMarshal.Write(raw.AsSpan(InputXOffset), input.X);
        MemoryMarshal.Write(raw.AsSpan(InputYOffset), input.Y);
        MemoryMarshal.Write(raw.AsSpan(InputStateOffset), input.State);
        MemoryMarshal.Write(raw.AsSpan(InputDetailOffset), input.Detail);
        _ = LinuxNative.XSendEvent(_display, target, 0, 0, raw);
        Sync();
    }

    /// <summary>Sends an event that carries nothing but its type, such as an expose or a pointer leaving.</summary>
    /// <param name="target">The window.</param>
    /// <param name="type">The event type.</param>
    internal void SendPlain(nint target, int type)
    {
        var raw = new byte[XEventSize];
        MemoryMarshal.Write(raw, type);
        MemoryMarshal.Write(raw.AsSpan(WindowOffset), target);
        _ = LinuxNative.XSendEvent(_display, target, 0, 0, raw);
        Sync();
    }

    /// <summary>Sends a size change to a window, as the server reports one.</summary>
    /// <param name="target">The window.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    internal void SendConfigure(nint target, int width, int height)
    {
        var raw = new byte[XEventSize];
        MemoryMarshal.Write(raw, ConfigureNotifyType);
        MemoryMarshal.Write(raw.AsSpan(ConfigureWindowOffset), target);
        MemoryMarshal.Write(raw.AsSpan(ConfigureWidthOffset), width);
        MemoryMarshal.Write(raw.AsSpan(ConfigureHeightOffset), height);
        _ = LinuxNative.XSendEvent(_display, target, 0, 0, raw);
        Sync();
    }

    /// <summary>Tells those watching the root window that it changed, as the server does when the displays change.</summary>
    internal void SendRootConfigured()
    {
        var raw = new byte[XEventSize];
        MemoryMarshal.Write(raw, ConfigureNotifyType);
        MemoryMarshal.Write(raw.AsSpan(ConfigureEventOffset), Root);
        MemoryMarshal.Write(raw.AsSpan(ConfigureWindowOffset), Root);
        _ = LinuxNative.XSendEvent(_display, Root, 0, RootStructureMask, raw);
        Sync();
    }

    /// <summary>Sets a text property on the root window, as a desktop does with its resource text.</summary>
    /// <param name="property">The property name.</param>
    /// <param name="text">The text.</param>
    internal void SetRootText(string property, string text)
    {
        var bytes = Encoding.UTF8.GetBytes(text);
        _ = LinuxNative.XChangeProperty(_display, Root, Atom(property), StringType, EightBits, 0, bytes, bytes.Length);
        Sync();
    }

    /// <summary>Sets a property of 32-bit numbers on the root window, which is not the text a desktop's resource property holds.</summary>
    /// <param name="property">The property name.</param>
    /// <param name="values">The numbers.</param>
    internal void SetRootNumbers(string property, long[] values)
    {
        _ = LinuxNative.XChangeProperty(_display, Root, Atom(property), AtomType, ThirtyTwoBits, 0, MemoryMarshal.AsBytes(values.AsSpan()), values.Length);
        Sync();
    }

    /// <summary>Removes a property from the root window.</summary>
    /// <param name="property">The property name.</param>
    internal void RemoveRootProperty(string property)
    {
        if (LinuxNative.XGetWindowProperty(_display, Root, Atom(property), 0, MostUnits, 1, 0, out _, out _, out _, out _, out var data) == 0 && data != 0)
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
        _ = LinuxNative.XChangeProperty(_display, window, Atom(property), AtomType, ThirtyTwoBits, 0, MemoryMarshal.AsBytes(values.AsSpan()), values.Length);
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

    /// <summary>Takes the whole server for the peer, so it serves no other client until <see cref="Ungrab"/>.</summary>
    internal void Grab()
    {
        _ = X11GrabCalls.NativeMethods.XGrabServer(_display);
        Sync();
    }

    /// <summary>Lets the server serve everyone again.</summary>
    internal void Ungrab()
    {
        _ = X11GrabCalls.NativeMethods.XUngrabServer(_display);
        Sync();
    }

    /// <summary>Reads a window property that holds text.</summary>
    /// <param name="window">The window.</param>
    /// <param name="property">The name of the property.</param>
    /// <returns>The text, empty when the property is not there.</returns>
    internal string ReadText(nint window, string property) =>
        X11Property.Read(_display, window, Atom(property), TextUnits, false, 0) is { } read ? Encoding.UTF8.GetString(read.Data) : string.Empty;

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
        if (LinuxNative.XGetWindowProperty(_display, Window, Atom(property), 0, MostUnits, 1, 0, out _, out var format, out var count, out _, out var data) != 0 || data == 0)
        {
            return null;
        }

        // Xlib hands back each 32-bit value as a C long.
        var width = format == ThirtyTwoBits ? sizeof(long) : format / EightBits;
        var bytes = new byte[checked((int)count * width)];
        Marshal.Copy(data, bytes, 0, bytes.Length);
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

        Span<byte> raw = stackalloc byte[XEventSize];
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
        Span<byte> raw = stackalloc byte[XEventSize];
        while (LinuxNative.XPending(_display) > 0)
        {
            _ = LinuxNative.XNextEvent(_display, raw);
            if (MemoryMarshal.Read<int>(raw) != SelectionRequestType)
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
    private static PeerEvent Read(ReadOnlySpan<byte> raw)
    {
        var type = MemoryMarshal.Read<int>(raw);
        if (type == ClientMessageType)
        {
            var values = MemoryMarshal.Cast<byte, long>(raw[DataOffset..]);
            return new(type, MemoryMarshal.Read<long>(raw[MessageTypeOffset..]), values[SecondValue], values[FifthValue], 0, values[0]);
        }

        return new(type, 0, 0, 0, type == SelectionNotifyType ? MemoryMarshal.Read<long>(raw[NotifyPropertyOffset..]) : 0, 0);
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
    private void Reply(ReadOnlySpan<byte> request, PeerSelectionMode mode, string text)
    {
        var requestor = MemoryMarshal.Read<nint>(request[RequestorOffset..]);
        var target = MemoryMarshal.Read<nint>(request[RequestTargetOffset..]);
        var property = mode == PeerSelectionMode.Refuse ? 0 : MemoryMarshal.Read<nint>(request[RequestPropertyOffset..]);
        if (property != 0 && mode != PeerSelectionMode.Missing)
        {
            Fill(requestor, target, property, mode, text);
        }

        var notify = new byte[XEventSize];
        MemoryMarshal.Write(notify, SelectionNotifyType);
        MemoryMarshal.Write(notify.AsSpan(NotifyRequestorOffset), requestor);
        MemoryMarshal.Write(notify.AsSpan(NotifySelectionOffset), MemoryMarshal.Read<nint>(request[RequestSelectionOffset..]));
        MemoryMarshal.Write(notify.AsSpan(NotifyTargetOffset), target);
        MemoryMarshal.Write(notify.AsSpan(NotifyPropertyOffset), property);
        _ = LinuxNative.XSendEvent(_display, requestor, 0, 0, notify);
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
            ReadOnlySpan<long> atom = [target];
            _ = LinuxNative.XChangeProperty(_display, requestor, property, AtomType, ThirtyTwoBits, 0, MemoryMarshal.AsBytes(atom), 1);
            return;
        }

        var bytes = Encoding.UTF8.GetBytes(text);
        _ = LinuxNative.XChangeProperty(_display, requestor, property, target, EightBits, 0, bytes, bytes.Length);
    }
}
