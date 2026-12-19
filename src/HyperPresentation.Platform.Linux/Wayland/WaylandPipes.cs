// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace HyperPresentation.Platform.Linux.Wayland;

/// <summary>Moves clipboard and drag data through pipes.</summary>
internal static class WaylandPipes
{
    /// <summary>The size of a pollfd in bytes.</summary>
    private const int PollSize = 8;

    /// <summary>The poll event for data to read.</summary>
    private const short PollIn = 1;

    /// <summary>How long the owner of the clipboard has to write each piece of data, in milliseconds.</summary>
    private const int PasteWaitMilliseconds = 500;

    /// <summary>The poll event for room to write.</summary>
    private const short PollOut = 4;

    /// <summary>The bytes read from the pipe at a time.</summary>
    private const int ChunkSize = 4096;

    /// <summary>Reads a pipe to its end, giving up when nothing arrives for a while.</summary>
    /// <param name="descriptor">The read end.</param>
    /// <param name="most">The bytes after which no more are read.</param>
    /// <returns>The bytes read, or <see langword="null"/> when none arrived.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static byte[]? ReadPipe(int descriptor, int most) => ReadPipe(descriptor, most, WaylandClipboard.TransferMilliseconds);

    /// <summary>Reads a pipe to its end, giving up when nothing arrives for a while or the whole read takes too long.</summary>
    /// <param name="descriptor">The read end.</param>
    /// <param name="most">The bytes after which no more are read.</param>
    /// <param name="total">The longest the whole read may take, in milliseconds.</param>
    /// <returns>The bytes read, or <see langword="null"/> when none arrived.</returns>
    internal static byte[]? ReadPipe(int descriptor, int most, int total)
    {
        var end = Environment.TickCount64 + total;
        Span<byte> wait = stackalloc byte[PollSize];
        wait.Clear();
        MemoryMarshal.Write(wait, descriptor);
        MemoryMarshal.Write(wait[sizeof(int)..], PollIn);
        Span<byte> chunk = stackalloc byte[ChunkSize];
        using var all = new MemoryStream();
        while (all.Length < most && Environment.TickCount64 < end && NativeMethods.Poll(wait, 1, (int)Math.Min(PasteWaitMilliseconds, Math.Max(0, end - Environment.TickCount64))) > 0)
        {
            var count = NativeMethods.Read(descriptor, chunk, ChunkSize);
            if (count <= 0)
            {
                break;
            }

            all.Write(chunk[..(int)count]);
        }

        return all.Length == 0 ? null : all.ToArray();
    }

    /// <summary>Writes data into the pipe an application reads it from, then closes the pipe.</summary>
    /// <param name="descriptor">The write end of the pipe.</param>
    /// <param name="data">The data, or <see langword="null"/> for a kind that was not offered.</param>
    /// <param name="total">The longest the application may take to read it all, in milliseconds.</param>
    internal static void Write(int descriptor, byte[]? data, int total)
    {
        Span<byte> wait = stackalloc byte[PollSize];
        wait.Clear();
        MemoryMarshal.Write(wait, descriptor);
        MemoryMarshal.Write(wait[sizeof(int)..], PollOut);
        var end = Environment.TickCount64 + total;
        nint count = 0;
        for (var written = 0; data is not null && written < data.Length; written += (int)count)
        {
            // A blocking write of more than the pipe has room for never returns when the application does not read, so it waits for room first.
            var ready = NativeMethods.Poll(wait, 1, (int)Math.Max(0, end - Environment.TickCount64));
            count = ready > 0 ? NativeMethods.Write(descriptor, data.AsSpan(written), (nuint)Math.Min(ChunkSize, data.Length - written)) : 0;
            if (count <= 0)
            {
                // The application stopped reading, so the rest has nowhere to go.
                break;
            }
        }

        _ = NativeMethods.Close(descriptor);
    }

    /// <summary>Tells whether a data device event is a step of a drag.</summary>
    /// <param name="opcode">The event.</param>
    /// <returns><see langword="true"/> for enter, leave, motion and drop.</returns>
    internal static bool IsDragStep(int opcode) =>
        opcode is WaylandProtocol.DataDeviceEnter or WaylandProtocol.DataDeviceLeave or WaylandProtocol.DataDeviceDrop or WaylandProtocol.DataDeviceMotion;
}
