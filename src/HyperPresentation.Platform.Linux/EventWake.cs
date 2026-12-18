// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using HyperPresentation.Platform.Linux.Wayland;

namespace HyperPresentation.Platform.Linux;

/// <summary>Lets a window wait for its display connection without spinning, and lets any thread end that wait early.</summary>
[DebuggerDisplay("EventWake")]
public sealed class EventWake : IDisposable
{
    /// <summary>The eventfd flag that closes the descriptor in child processes.</summary>
    private const int CloseOnExec = 0x80000;

    /// <summary>The eventfd flag that makes reads return at once when the counter is zero.</summary>
    private const int NonBlocking = 0x800;

    /// <summary>The poll event bit for readable data.</summary>
    private const short Readable = 1;

    /// <summary>The poll status bit for a closed peer.</summary>
    private const short HungUp = 0x10;

    /// <summary>The size of one pollfd.</summary>
    private const int PollEntrySize = 8;

    /// <summary>The number of descriptors waited on: the display connection and the wake-up.</summary>
    private const int PollEntries = 2;

    /// <summary>The offset of the wanted events in a pollfd.</summary>
    private const int EventsOffset = 4;

    /// <summary>The offset of the returned events in a pollfd.</summary>
    private const int ReturnedOffset = 6;

    /// <summary>The size of the eventfd counter.</summary>
    private const int CounterSize = sizeof(ulong);

    /// <summary>The wake-up descriptor.</summary>
    private readonly int _descriptor;

    /// <summary>One once the descriptor is closed.</summary>
    private int _disposed;

    /// <summary>Initializes a new instance of the <see cref="EventWake"/> class.</summary>
    /// <exception cref="IOException">The kernel could not make the wake-up descriptor.</exception>
    public EventWake() =>
        _descriptor = NativeResult.Descriptor(NativeMethods.EventDescriptor(0, CloseOnExec | NonBlocking), "The wake-up descriptor could not be made.");

    /// <inheritdoc/>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) == 0)
        {
            _ = NativeMethods.Close(_descriptor);
        }
    }

    /// <summary>Ends a wait that is running now, or the next one. Safe from any thread.</summary>
    public void Signal()
    {
        if (Volatile.Read(ref _disposed) != 0)
        {
            return;
        }

        ReadOnlySpan<byte> one = [1, 0, 0, 0, 0, 0, 0, 0];
        _ = NativeMethods.Write(_descriptor, one, CounterSize);
    }

    /// <summary>Waits until the display connection has data, a wake-up arrives or the time runs out.</summary>
    /// <param name="connection">The descriptor of the display connection.</param>
    /// <param name="timeoutMilliseconds">The longest wait, or -1 for no limit.</param>
    /// <returns><see langword="true"/> when the display connection has data or a terminal status to read.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Wait(int connection, int timeoutMilliseconds) => Wait(connection, timeoutMilliseconds, out _);

    /// <summary>Waits for data, terminal status, or a wake-up.</summary>
    /// <param name="connection">The descriptor of the display connection.</param>
    /// <param name="timeoutMilliseconds">The longest wait, or -1 for no limit.</param>
    /// <param name="hungUp">Whether the peer closed, even if data remains to be read.</param>
    /// <returns>Whether the connection has data or a terminal status to read.</returns>
    public bool Wait(int connection, int timeoutMilliseconds, out bool hungUp)
    {
        hungUp = false;
        Span<byte> entries = stackalloc byte[PollEntrySize * PollEntries];
        entries.Clear();
        var wake = entries[PollEntrySize..];
        MemoryMarshal.Write(entries, connection);
        MemoryMarshal.Write(entries[EventsOffset..], Readable);
        MemoryMarshal.Write(wake, _descriptor);
        MemoryMarshal.Write(wake[EventsOffset..], Readable);
        if (NativeMethods.Poll(entries, PollEntries, timeoutMilliseconds) <= 0)
        {
            return false;
        }

        if ((MemoryMarshal.Read<short>(wake[ReturnedOffset..]) & Readable) != 0)
        {
            // Reading resets the counter, so one read answers every wake-up sent so far.
            Span<byte> counter = stackalloc byte[CounterSize];
            _ = NativeMethods.Read(_descriptor, counter, CounterSize);
        }

        var status = MemoryMarshal.Read<short>(entries[ReturnedOffset..]);
        hungUp = (status & HungUp) != 0;
        return status != 0;
    }
}
