// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Runtime.InteropServices;
using HyperPresentation.Controls.Icons;

namespace HyperPresentation.Platform.Linux.X11;

/// <summary>
/// Sets a window's <c>_NET_WM_ICON</c>, the property window managers and task bars read a window's icon from
/// (<see href="https://specifications.freedesktop.org/wm/latest/ar01s05.html"/>).
/// </summary>
public static class X11WindowIcon
{
    /// <summary>The atom of the CARDINAL type.</summary>
    private const nint Cardinal = 6;

    /// <summary>The format of 32 bit values, which Xlib takes as C longs.</summary>
    private const int LongFormat = 32;

    /// <summary>Puts the icon on a window.</summary>
    /// <param name="display">The display.</param>
    /// <param name="window">The window.</param>
    /// <param name="data">The data <see cref="WindowIcons"/> reads; when it holds no image the window is left as it is.</param>
    public static void Apply(nint display, nint window, ReadOnlySpan<byte> data)
    {
        if (WindowIcons.Images(data).Length == 0)
        {
            return;
        }

        var values = new nint[data.Length / sizeof(uint)];
        for (var i = 0; i < values.Length; i++)
        {
            values[i] = (nint)BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(i * sizeof(uint)));
        }

        var property = NativeMethods.XInternAtom(display, "_NET_WM_ICON\0"u8, 0);
        _ = NativeMethods.XChangeProperty(display, window, property, Cardinal, LongFormat, 0, MemoryMarshal.AsBytes(values.AsSpan()), values.Length);
    }
}
