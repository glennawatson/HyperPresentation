// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace HyperPresentation.Platform.Linux.X11;

/// <summary>Hands data too large for one request to another program a piece at a time, the <c>INCR</c> way.</summary>
/// <param name="display">The display.</param>
/// <param name="window">The window that owns the selection.</param>
/// <remarks>
/// Source: the Inter-Client Communication Conventions Manual, section 2.7.2, "INCR Properties". The owner writes an <c>INCR</c> property
/// with a lower bound of the size; each time the other program deletes the property the owner writes the next piece, and ends with an
/// empty one. A program that stops deleting is forgotten after a minute.
/// </remarks>
[DebuggerDisplay("X11IncrementalSends: {_transfers.Count} under way")]
public sealed class X11IncrementalSends(nint display, nint window)
{
    /// <summary>The most bytes written at a time, whatever the server takes.</summary>
    private const int MostPieceBytes = 1 << 18;

    /// <summary>The room a request's own fields take.</summary>
    private const int RequestOverhead = 128;

    /// <summary>The bytes of a unit of the request size.</summary>
    private const int UnitBytes = 4;

    /// <summary>The property format of bytes.</summary>
    private const int ByteFormat = 8;

    /// <summary>The property format of 32-bit values, which Xlib passes as C longs.</summary>
    private const int LongFormat = 32;

    /// <summary>The wish to be told when a property of a window changes.</summary>
    private const nint PropertyChangeMask = 1 << 22;

    /// <summary>How long a transfer the other program does not move is kept, in milliseconds.</summary>
    private const long StaleMilliseconds = 60_000;

    /// <summary>The transfers under way, by the window and property they write to.</summary>
    private readonly Dictionary<PropertyKey, Transfer> _transfers = [];

    /// <summary>Gets how many transfers are under way.</summary>
    public int Count => _transfers.Count;

    /// <summary>Gets the most bytes written in one request, asked of the server the first time.</summary>
    public int PieceBytes
    {
        get
        {
            if (field == 0)
            {
                var units = NativeMethods.XExtendedMaxRequestSize(display);
                units = (nint)Units(units, NativeMethods.XMaxRequestSize(display));
                field = (int)Math.Min(MostPieceBytes, (units * UnitBytes) - RequestOverhead);
            }

            return field;
        }
    }

    /// <summary>Writes data into a property, in one go when it fits and incrementally when it does not.</summary>
    /// <param name="requestor">The window asking.</param>
    /// <param name="property">The property to write.</param>
    /// <param name="type">The type of the data.</param>
    /// <param name="data">The data, which must not change while the transfer runs.</param>
    public void Write(nint requestor, nint property, nint type, byte[] data)
    {
        ArgumentNullException.ThrowIfNull(data);
        if (data.Length <= PieceBytes)
        {
            _ = NativeMethods.XChangeProperty(display, requestor, property, type, ByteFormat, 0, data, data.Length);
            return;
        }

        Forget(Environment.TickCount64);

        // Watching starts before the property is written, so the delete that asks for the first piece is not missed. The window's own
        // events are already chosen and must not be replaced.
        if (requestor != window)
        {
            _ = NativeMethods.XSelectInput(display, requestor, PropertyChangeMask);
        }

        _transfers[new(requestor, property)] = new(type, data, 0, Environment.TickCount64);
        ReadOnlySpan<nint> size = [data.Length];
        var incremental = NativeMethods.XInternAtom(display, "INCR\0"u8, 0);
        _ = NativeMethods.XChangeProperty(display, requestor, property, incremental, LongFormat, 0, MemoryMarshal.AsBytes(size), 1);
    }

    /// <summary>Writes the next piece after the other program deleted the property.</summary>
    /// <param name="requestor">The window.</param>
    /// <param name="property">The property deleted.</param>
    /// <returns><see langword="true"/> when the property belonged to a transfer.</returns>
    public bool Continue(nint requestor, nint property)
    {
        PropertyKey key = new(requestor, property);
        if (!_transfers.TryGetValue(key, out var transfer))
        {
            return false;
        }

        var count = Math.Min(PieceBytes, transfer.Data.Length - transfer.Sent);
        _ = NativeMethods.XChangeProperty(display, requestor, property, (nint)transfer.Type, ByteFormat, 0, transfer.Data.AsSpan(transfer.Sent, count), count);
        if (count == 0)
        {
            // The empty piece ends the transfer.
            _ = _transfers.Remove(key);
            StopWatching(requestor);
        }
        else
        {
            _transfers[key] = transfer with { Sent = transfer.Sent + count, Moved = Environment.TickCount64 };
        }

        _ = NativeMethods.XFlush(display);
        return true;
    }

    /// <summary>Picks the longest request the server takes, in units of four bytes.</summary>
    /// <param name="extended">The length with big requests, or 0 when the server has none.</param>
    /// <param name="core">The length every server takes.</param>
    /// <returns>The units.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static long Units(long extended, long core) => extended > 0 ? extended : core;

    /// <summary>Forgets transfers the other program stopped moving.</summary>
    /// <param name="now">The time in milliseconds since the system started.</param>
    internal void Forget(long now)
    {
        var oldest = now - StaleMilliseconds;
        foreach (var (key, transfer) in _transfers)
        {
            // A dictionary may have entries removed while it is walked.
            if (transfer.Moved < oldest)
            {
                _ = _transfers.Remove(key);
            }
        }
    }

    /// <summary>Stops watching another program's window, unless another transfer still writes to it.</summary>
    /// <param name="requestor">The window.</param>
    private void StopWatching(nint requestor)
    {
        if (requestor == window)
        {
            return;
        }

        foreach (var key in _transfers.Keys)
        {
            if (key.Requestor == requestor)
            {
                return;
            }
        }

        _ = NativeMethods.XSelectInput(display, requestor, 0);
    }

    /// <summary>Where a transfer writes.</summary>
    /// <param name="Requestor">The window.</param>
    /// <param name="Property">The property.</param>
    private readonly record struct PropertyKey(long Requestor, long Property);

    /// <summary>A transfer under way.</summary>
    /// <param name="Type">The type of the data.</param>
    /// <param name="Data">The data.</param>
    /// <param name="Sent">The bytes written so far.</param>
    /// <param name="Moved">When a piece was last written, in milliseconds since the system started.</param>
    private sealed record Transfer(long Type, byte[] Data, int Sent, long Moved);
}
