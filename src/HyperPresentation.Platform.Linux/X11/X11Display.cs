// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Platform.Linux.X11;

/// <summary>Opens and closes connections to an X server, and draws frames into its windows.</summary>
public static class X11Display
{
    /// <summary>The offset of the data pointer in an XImage.</summary>
    private const int ImageDataOffset = 16;

    /// <summary>How long a server has to answer a new connection, in seconds. A server reached over a network can take a while.</summary>
    private const int ConnectSeconds = 10;

    /// <summary>Connects to an X server, giving up on one that does not answer.</summary>
    /// <param name="displayName">The name of the server, or <see langword="null"/> for the one the environment names.</param>
    /// <returns>The connection, or 0 when the server cannot be reached or does not answer in time.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static nint Open(string? displayName) =>
        Open(
            () => Connect(displayName),
            Close,
            TimeSpan.FromSeconds(ConnectSeconds));

    /// <summary>Closes a connection to an X server, which frees everything made on it.</summary>
    /// <param name="display">The connection, or 0 when the server could not be reached and there is nothing to close.</param>
    public static void Close(nint display)
    {
        if (display != 0)
        {
            _ = NativeMethods.XCloseDisplay(display);
        }
    }

    /// <summary>Draws an image of a frame into a window and frees the image, leaving the frame's own memory alone.</summary>
    /// <param name="display">The display.</param>
    /// <param name="ids">The window and its graphics context.</param>
    /// <param name="image">The image Xlib made, or 0 when it could not make one, such as when it is out of memory.</param>
    /// <param name="size">The size of the frame.</param>
    /// <returns><see langword="true"/> when the image was drawn.</returns>
    public static bool PutImage(nint display, in X11Ids ids, nint image, SurfaceSize size)
    {
        if (image == 0)
        {
            return false;
        }

        _ = NativeMethods.XPutImage(display, (nint)ids.Window, (nint)ids.Gc, image, 0, 0, 0, 0, (uint)size.Width, (uint)size.Height);

        // XDestroyImage frees the pixel memory it finds, and this memory belongs to the backend, so the image lets go of it first.
        Marshal.WriteIntPtr(image, ImageDataOffset, 0);
        _ = NativeMethods.XDestroyImage(image);
        return true;
    }

    /// <summary>Gives the place the server reported for a window, or the screen's corner when it could not say.</summary>
    /// <param name="translated">What <c>XTranslateCoordinates</c> returned: 0 when the window is on another screen than the root.</param>
    /// <param name="x">The left edge it reported.</param>
    /// <param name="y">The top edge it reported.</param>
    /// <returns>The place.</returns>
    public static ScreenPoint OriginOf(int translated, int x, int y) => translated != 0 ? new(x, y) : default;

    /// <summary>Connects to an X server, waiting as long as the server takes.</summary>
    /// <param name="displayName">The name of the server, or <see langword="null"/>.</param>
    /// <returns>The connection, or 0 when the server cannot be reached.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static nint Connect(string? displayName) =>
        X11IOErrors.Open(
            () => displayName is null ? NativeMethods.XOpenDefaultDisplay(0) : NativeMethods.XOpenDisplay(Encoding.ASCII.GetBytes($"{displayName}\0")));

    /// <summary>Connects on a thread of its own and waits a limited time. Internal so tests can use a short limit and their own connection.</summary>
    /// <param name="connect">Connects, returning the connection or 0.</param>
    /// <param name="abandon">Closes a connection that arrived too late.</param>
    /// <param name="patience">How long to wait.</param>
    /// <returns>The connection, or 0.</returns>
    internal static nint Open(Func<nint> connect, Action<nint> abandon, TimeSpan patience)
    {
        var opening = new X11Opening(connect, abandon);
        var thread = new Thread(opening.Run) { IsBackground = true, Name = X11IOErrors.OpeningThreadName };
        thread.Start();
        _ = thread.Join(patience);
        return opening.Take();
    }
}
