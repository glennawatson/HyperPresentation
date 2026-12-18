// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Platform.Windows.Win32;

/// <summary>Reads the files out of a drop, which Windows hands over as a handle.</summary>
[SupportedOSPlatform("windows")]
public static class Win32Drops
{
    /// <summary>The index that asks for the number of files instead of one of them.</summary>
    private const uint Count = 0xFFFFFFFF;

    /// <summary>The numbers in the header of a drop block: where the names start, a point of two, a flag for the point and one for the characters.</summary>
    private const int HeaderInts = 5;

    /// <summary>The place of the flag that says the names are UTF-16.</summary>
    private const int WideIndex = 4;

    /// <summary>The bytes of the header, which the names never start before.</summary>
    private const int HeaderBytes = HeaderInts * sizeof(int);

    /// <summary>Further than any drop block puts its names.</summary>
    private const int FurthestNames = 0x10000;

    /// <summary>Reads the place a drop was let go, which must be read before the drop is let go.</summary>
    /// <param name="drop">The handle from the drop message.</param>
    /// <returns>The place in the window's drawing area, in pixels.</returns>
    /// <remarks>Source: <c>DragQueryPoint</c> in shell32, which gives the point in client coordinates for a WM_DROPFILES drop.</remarks>
    public static DropPosition ReadPosition(nint drop)
    {
        Span<int> point = stackalloc int[2];
        point.Clear();
        if (IsDrop(drop))
        {
            _ = NativeMethods.DragQueryPoint(drop, point);
        }

        return new(point[0], point[1]);
    }

    /// <summary>Reads every path of a drop and lets the drop go.</summary>
    /// <param name="drop">The handle from the drop message.</param>
    /// <returns>The paths of the files dropped.</returns>
    public static string[] Read(nint drop)
    {
        if (!IsDrop(drop))
        {
            return [];
        }

        var files = NativeMethods.DragQueryFileLength(drop, Count, 0, 0);
        var paths = new string[files];
        for (uint i = 0; i < files; i++)
        {
            // The length does not count the terminator.
            var length = (int)NativeMethods.DragQueryFileLength(drop, i, 0, 0);
            var buffer = new char[length + 1];
            _ = NativeMethods.DragQueryFile(drop, i, MemoryMarshal.Cast<char, ushort>(buffer.AsSpan()), (uint)buffer.Length);

            paths[i] = new(buffer, 0, length);
        }

        NativeMethods.DragFinish(drop);

        // A block that holds no files can still be counted as holding one with no name.
        return Named(paths);
    }

    /// <summary>Leaves out the names with no characters.</summary>
    /// <param name="paths">The names the drop block counted.</param>
    /// <returns>The names that name something.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static string[] Named(string[] paths) => Array.FindAll(paths, static path => path.Length > 0);

    /// <summary>
    /// Tells whether a number is the handle of a drop block. Any program may send a drop message, and the shell reads the handle
    /// without checking it, so a number that is no handle would end the process.
    /// </summary>
    /// <param name="drop">The number from the drop message.</param>
    /// <returns><see langword="true"/> when it names memory that starts as a drop block does.</returns>
    internal static bool IsDrop(nint drop)
    {
        // Locking fails on a number that is no memory. Asking for its size instead would take it for a block of the heap and stop the process.
        var block = drop == 0 ? 0 : NativeMethods.GlobalLock(drop);
        if (block == 0)
        {
            return false;
        }

        Span<int> header = stackalloc int[HeaderInts];
        var read = NativeMethods.ReadProcessMemory(NativeMethods.CurrentProcess, block, MemoryMarshal.AsBytes(header), HeaderBytes, out _) != 0;
        _ = NativeMethods.GlobalUnlock(drop);
        return read && header[0] is >= HeaderBytes and < FurthestNames && header[WideIndex] is 0 or 1;
    }
}
