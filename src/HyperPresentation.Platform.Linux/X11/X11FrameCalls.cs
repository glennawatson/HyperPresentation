// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Platform.Linux.X11;

/// <summary>Draws a frame into an X11 window.</summary>
/// <remarks>
/// Part of the native layer: it is internal because the XImage keeps the raw address of the frame until it is destroyed, so the frame is
/// pinned across the calls, and outside code must never touch that address. <see cref="X11Window"/> is the public type above it. It stays
/// unsafe because the pin must last from <c>XCreateImage</c> to <c>XPutImage</c>, which a marshalled parameter does not do (it pins only for
/// one call), and the frame is not copied first so a frame costs no allocation or copy.
/// </remarks>
internal static unsafe class X11FrameCalls
{
    /// <summary>The Xlib image format for packed pixels.</summary>
    private const int ZPixmap = 2;

    /// <summary>The bits per pixel and scan line pad of the BGRA frame.</summary>
    private const int BitsPerPixel = 32;

    /// <summary>Wraps a frame in an XImage, draws it into the window and frees the image, leaving the frame alone.</summary>
    /// <param name="display">The display.</param>
    /// <param name="ids">The window, its visual and its graphics context.</param>
    /// <param name="depth">The depth of the window.</param>
    /// <param name="pixels">The premultiplied BGRA frame.</param>
    /// <param name="size">The frame size.</param>
    /// <param name="stride">The bytes per line.</param>
    /// <returns><see langword="true"/> when the image was drawn.</returns>
    internal static bool PutFrame(nint display, in X11Ids ids, uint depth, ReadOnlySpan<byte> pixels, SurfaceSize size, int stride)
    {
        fixed (byte* data = pixels)
        {
            var image = NativeMethods.XCreateImage(display, (nint)ids.Visual, depth, ZPixmap, 0, (nint)data, (uint)size.Width, (uint)size.Height, BitsPerPixel, stride);
            return X11Display.PutImage(display, in ids, image, size);
        }
    }
}
