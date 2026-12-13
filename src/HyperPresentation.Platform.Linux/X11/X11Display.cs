// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Platform.Linux.X11;

/// <summary>Opens and closes connections to an X server, and draws frames into its windows.</summary>
public static unsafe class X11Display
{
    /// <summary>The offset of the data pointer in an XImage.</summary>
    private const int ImageDataOffset = 16;

    /// <summary>Connects to an X server.</summary>
    /// <param name="displayName">The name of the server, or <see langword="null"/> for the one the environment names.</param>
    /// <returns>The connection, or 0 when the server cannot be reached.</returns>
    public static nint Open(string? displayName)
    {
        if (displayName is null)
        {
            return NativeMethods.XOpenDisplay(null);
        }

        var bytes = Encoding.ASCII.GetBytes($"{displayName}\0");
        fixed (byte* name = &bytes[0])
        {
            return NativeMethods.XOpenDisplay(name);
        }
    }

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
        *(byte**)(image + ImageDataOffset) = null;
        _ = NativeMethods.XDestroyImage(image);
        return true;
    }

    /// <summary>Gives the place the server reported for a window, or the screen's corner when it could not say.</summary>
    /// <param name="translated">What <c>XTranslateCoordinates</c> returned: 0 when the window is on another screen than the root.</param>
    /// <param name="x">The left edge it reported.</param>
    /// <param name="y">The top edge it reported.</param>
    /// <returns>The place.</returns>
    public static ScreenPoint OriginOf(int translated, int x, int y) => translated != 0 ? new(x, y) : default;
}
