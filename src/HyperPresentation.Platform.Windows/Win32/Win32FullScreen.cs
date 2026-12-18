// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace HyperPresentation.Platform.Windows.Win32;

/// <summary>Makes a window fill the screen it is on with nothing round it, and puts it back as it was.</summary>
[SupportedOSPlatform("windows")]
public static class Win32FullScreen
{
    /// <summary>The index of the window style in the window's long values.</summary>
    private const int StyleIndex = -16;

    /// <summary>The WS_OVERLAPPEDWINDOW style: the border, the title bar and the buttons.</summary>
    private const nint Frame = 0x00CF0000;

    /// <summary>The flag that picks the screen the window is mostly on.</summary>
    private const uint NearestMonitor = 2;

    /// <summary>Keeps the stacking order, and makes the window draw its frame again.</summary>
    private const uint FrameChanged = 0x0200 | 0x0020;

    /// <summary>The size of the monitor information in bytes.</summary>
    private const int MonitorInfoSize = 40;

    /// <summary>The offset of the screen's rectangle in the monitor information.</summary>
    private const int MonitorRectOffset = 4;

    /// <summary>The ints in a rectangle.</summary>
    private const int RectInts = 4;

    /// <summary>The index of the right edge in a rectangle.</summary>
    private const int RightIndex = 2;

    /// <summary>The index of the bottom edge in a rectangle.</summary>
    private const int BottomIndex = 3;

    /// <summary>Makes the window fill its screen.</summary>
    /// <param name="window">The window.</param>
    /// <returns>Where the window was and how it looked, to put it back with.</returns>
    public static Win32Placement Enter(nint window)
    {
        var style = NativeMethods.GetWindowLongPtr(window, StyleIndex);
        Span<int> rect = stackalloc int[RectInts];
        _ = NativeMethods.GetWindowRect(window, rect);
        var before = new Win32Placement((long)style, rect[0], rect[1], rect[RightIndex] - rect[0], rect[BottomIndex] - rect[1]);
        Span<byte> info = stackalloc byte[MonitorInfoSize];
        info.Clear();
        BinaryPrimitives.WriteInt32LittleEndian(info, MonitorInfoSize);
        var monitor = NativeMethods.MonitorFromWindow(window, NearestMonitor);
        var read = NativeMethods.GetMonitorInfo(monitor, info);
        _ = FillScreen(window, style, read, MemoryMarshal.Cast<byte, int>(info.Slice(MonitorRectOffset, RectInts * sizeof(int))));
        return before;
    }

    /// <summary>Takes the window's frame away and stretches it over its screen, when the screen's size was read.</summary>
    /// <param name="window">The window.</param>
    /// <param name="style">The window's style before.</param>
    /// <param name="read">What GetMonitorInfo returned: 0 when it could not read the screen.</param>
    /// <param name="screen">The screen's left, top, right and bottom, read only when <paramref name="read"/> is not 0, so it may be empty then.</param>
    /// <returns><see langword="true"/> when the window now fills its screen.</returns>
    public static bool FillScreen(nint window, nint style, int read, ReadOnlySpan<int> screen)
    {
        if (read == 0)
        {
            return false;
        }

        _ = NativeMethods.SetWindowLongPtr(window, StyleIndex, style & ~Frame);
        _ = NativeMethods.SetWindowPos(window, 0, screen[0], screen[1], screen[RightIndex] - screen[0], screen[BottomIndex] - screen[1], FrameChanged);
        return true;
    }

    /// <summary>Puts the window back as it was before it filled the screen.</summary>
    /// <param name="window">The window.</param>
    /// <param name="before">Where the window was and how it looked.</param>
    public static void Leave(nint window, Win32Placement before)
    {
        _ = NativeMethods.SetWindowLongPtr(window, StyleIndex, (nint)before.Style);
        _ = NativeMethods.SetWindowPos(window, 0, before.X, before.Y, before.Width, before.Height, FrameChanged);
    }
}
