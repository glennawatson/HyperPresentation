// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.InteropServices;
using LinuxNative = HyperPresentation.Platform.Linux.X11.NativeMethods;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Plays the owner of a selection that sends its data the <c>INCR</c> way, as the ICCCM describes it.</summary>
/// <param name="peer">The peer.</param>
/// <param name="data">The data.</param>
/// <param name="stopAfter">The most pieces sent before the peer goes quiet, as a program that hangs does.</param>
[DebuggerDisplay("X11IncrementalPeer: {_sent} bytes sent")]
internal sealed class X11IncrementalPeer(X11Peer peer, byte[] data, int stopAfter)
{
    /// <summary>The size of an X event in bytes.</summary>
    private const int XEventSize = 192;

    /// <summary>The event type of a property change.</summary>
    private const int PropertyNotifyType = 28;

    /// <summary>The event type of a selection request.</summary>
    private const int SelectionRequestType = 30;

    /// <summary>The event type that answers a selection request.</summary>
    private const int SelectionNotifyType = 31;

    /// <summary>The offset of the window in a property event.</summary>
    private const int PropertyWindowOffset = 32;

    /// <summary>The offset of the atom in a property event.</summary>
    private const int PropertyAtomOffset = 40;

    /// <summary>The offset of the state in a property event.</summary>
    private const int PropertyStateOffset = 56;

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

    /// <summary>The state of a deleted property.</summary>
    private const int Deleted = 1;

    /// <summary>The wish to be told when a property changes.</summary>
    private const nint PropertyChangeMask = 1 << 22;

    /// <summary>The bytes of each piece.</summary>
    private const int PieceBytes = 1 << 18;

    /// <summary>The property format of bytes.</summary>
    private const int ByteFormat = 8;

    /// <summary>The property format of 32-bit values.</summary>
    private const int LongFormat = 32;

    /// <summary>How long between looks for events, in milliseconds.</summary>
    private const int ServeMilliseconds = 1;

    /// <summary>The window asking.</summary>
    private nint _requestor;

    /// <summary>The property written.</summary>
    private nint _property;

    /// <summary>The type asked for.</summary>
    private nint _target;

    /// <summary>The bytes sent.</summary>
    private int _sent;

    /// <summary>The pieces sent.</summary>
    private int _pieces;

    /// <summary>Whether the empty piece went.</summary>
    private bool _done;

    /// <summary>Gets the number of bits in each item of the pieces sent; text and files travel as eight.</summary>
    internal int Format { get; init; } = ByteFormat;

    /// <summary>Answers requests until cancelled.</summary>
    /// <param name="token">Cancelled when the test is done.</param>
    /// <returns>A task representing the serving.</returns>
    internal async Task ServeAsync(CancellationToken token)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(ServeMilliseconds));
        try
        {
            while (await timer.WaitForNextTickAsync(token).ConfigureAwait(false))
            {
                Take();
            }
        }
        catch (OperationCanceledException)
        {
            // Cancelling is how the caller says the transfer is over.
        }
    }

    /// <summary>Takes every event waiting.</summary>
    private void Take()
    {
        Span<byte> raw = stackalloc byte[XEventSize];
        while (LinuxNative.XPending(peer.Display) > 0)
        {
            _ = LinuxNative.XNextEvent(peer.Display, raw);
            var type = MemoryMarshal.Read<int>(raw);
            if (type == SelectionRequestType)
            {
                Start(raw);
                continue;
            }

            if (type == PropertyNotifyType && IsDelete(raw))
            {
                Send();
            }
        }

        _ = LinuxNative.XFlush(peer.Display);
    }

    /// <summary>Tells whether an event deletes the property being written.</summary>
    /// <param name="raw">The event.</param>
    /// <returns><see langword="true"/> for the delete that asks for the next piece.</returns>
    private bool IsDelete(ReadOnlySpan<byte> raw) =>
        !_done
        && MemoryMarshal.Read<nint>(raw[PropertyWindowOffset..]) == _requestor
        && MemoryMarshal.Read<nint>(raw[PropertyAtomOffset..]) == _property
        && MemoryMarshal.Read<int>(raw[PropertyStateOffset..]) == Deleted;

    /// <summary>Begins a transfer.</summary>
    /// <param name="raw">The selection request.</param>
    private void Start(ReadOnlySpan<byte> raw)
    {
        _requestor = MemoryMarshal.Read<nint>(raw[RequestorOffset..]);
        _property = MemoryMarshal.Read<nint>(raw[RequestPropertyOffset..]);
        _target = MemoryMarshal.Read<nint>(raw[RequestTargetOffset..]);
        _sent = 0;
        _pieces = 0;
        _done = false;
        _ = LinuxNative.XSelectInput(peer.Display, _requestor, PropertyChangeMask);
        ReadOnlySpan<nint> size = [data.Length];
        _ = LinuxNative.XChangeProperty(peer.Display, _requestor, _property, peer.Atom("INCR"), LongFormat, 0, MemoryMarshal.AsBytes(size), 1);

        var notify = new byte[XEventSize];
        MemoryMarshal.Write(notify, SelectionNotifyType);
        MemoryMarshal.Write(notify.AsSpan(NotifyRequestorOffset), _requestor);
        MemoryMarshal.Write(notify.AsSpan(NotifySelectionOffset), MemoryMarshal.Read<nint>(raw[RequestSelectionOffset..]));
        MemoryMarshal.Write(notify.AsSpan(NotifyTargetOffset), _target);
        MemoryMarshal.Write(notify.AsSpan(NotifyPropertyOffset), _property);
        _ = LinuxNative.XSendEvent(peer.Display, _requestor, 0, 0, notify);
    }

    /// <summary>Writes the next piece.</summary>
    private void Send()
    {
        if (_pieces >= stopAfter)
        {
            return;
        }

        _pieces++;
        var count = Math.Min(PieceBytes, data.Length - _sent);
        _ = LinuxNative.XChangeProperty(peer.Display, _requestor, _property, _target, Format, 0, data.AsSpan(_sent, count), count / (Format == LongFormat ? sizeof(long) : 1));
        _sent += count;
        _done = count == 0;
    }
}
