// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.InteropServices;

namespace HyperPresentation.Platform.Linux.X11;

/// <summary>Reads the data another program put in a property of the window, a piece at a time when it sends it the <c>INCR</c> way.</summary>
/// <remarks>
/// Source: the Inter-Client Communication Conventions Manual, section 2.7.2, "INCR Properties". Deleting the property asks for the next
/// piece, and an empty piece ends the transfer. The property is looked at directly, so no other event is taken from the queue.
/// </remarks>
internal static class X11IncrementalReceive
{
    /// <summary>The most bytes taken: sixty four megabytes.</summary>
    internal const int MostBytes = 1 << 26;

    /// <summary>The most read at once, in 32-bit units.</summary>
    private const nint MostUnits = MostBytes / 4;

    /// <summary>The property format of bytes.</summary>
    private const int ByteFormat = 8;

    /// <summary>How long the owner has to write each piece, in milliseconds.</summary>
    private const int PieceMilliseconds = 2000;

    /// <summary>The longest a whole transfer may take, so an owner that writes a little at a time cannot hold the window.</summary>
    private const int TransferMilliseconds = 10_000;

    /// <summary>How long each look waits for the server, in milliseconds.</summary>
    private const int WaitMilliseconds = 20;

    /// <summary>The size of a pollfd in bytes.</summary>
    private const int PollSize = 8;

    /// <summary>The poll event for data to read.</summary>
    private const short PollIn = 1;

    /// <summary>Reads and removes a property of bytes, following an incremental transfer to its end.</summary>
    /// <param name="display">The display.</param>
    /// <param name="window">The window the property is on.</param>
    /// <param name="property">The property.</param>
    /// <param name="own">The window's own sends, moved along when the data is its own, or <see langword="null"/>.</param>
    /// <returns>The bytes, or <see langword="null"/> when the property holds none, is too long or the owner stops.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    internal static byte[]? Read(nint display, nint window, nint property, X11IncrementalSends? own) => Read(display, window, property, own, TransferMilliseconds);

    /// <summary>Reads and removes a property of bytes, following an incremental transfer to its end within a time limit.</summary>
    /// <param name="display">The display.</param>
    /// <param name="window">The window the property is on.</param>
    /// <param name="property">The property.</param>
    /// <param name="own">The window's own sends, or <see langword="null"/>.</param>
    /// <param name="total">The longest the whole transfer may take, in milliseconds.</param>
    /// <returns>The bytes, or <see langword="null"/>.</returns>
    internal static byte[]? Read(nint display, nint window, nint property, X11IncrementalSends? own, int total)
    {
        if (X11Property.Read(display, window, property, MostUnits, true, 0) is not { } first)
        {
            return null;
        }

        var incremental = NativeMethods.XInternAtom(display, "INCR\0"u8, 0);
        if (first.Type != incremental)
        {
            return first.Format == ByteFormat ? first.Data : null;
        }

        _ = own?.Continue(window, property);
        _ = NativeMethods.XFlush(display);
        return ReadPieces(display, window, property, own, total);
    }

    /// <summary>Takes the pieces of an incremental transfer until the empty one.</summary>
    /// <param name="display">The display.</param>
    /// <param name="window">The window.</param>
    /// <param name="property">The property.</param>
    /// <param name="own">The window's own sends, or <see langword="null"/>.</param>
    /// <param name="total">The longest all the pieces may take, in milliseconds.</param>
    /// <returns>The bytes, or <see langword="null"/>.</returns>
    private static byte[]? ReadPieces(nint display, nint window, nint property, X11IncrementalSends? own, int total)
    {
        Span<byte> wait = stackalloc byte[PollSize];
        wait.Clear();
        MemoryMarshal.Write(wait, NativeMethods.XConnectionNumber(display));
        MemoryMarshal.Write(wait[sizeof(int)..], PollIn);
        using var all = new MemoryStream();
        var moved = Stopwatch.GetTimestamp();
        var end = Environment.TickCount64 + total;
        while (Stopwatch.GetElapsedTime(moved).TotalMilliseconds < PieceMilliseconds && Environment.TickCount64 < end)
        {
            if (X11Property.Read(display, window, property, MostUnits, true, 0) is not { } piece)
            {
                _ = Wayland.NativeMethods.Poll(wait, 1, WaitMilliseconds);
                continue;
            }

            if (piece.Data.Length == 0)
            {
                return all.ToArray();
            }

            if (piece.Format != ByteFormat || all.Length + piece.Data.Length > MostBytes)
            {
                return null;
            }

            all.Write(piece.Data);
            _ = own?.Continue(window, property);
            _ = NativeMethods.XFlush(display);
            moved = Stopwatch.GetTimestamp();
        }

        return null;
    }
}
