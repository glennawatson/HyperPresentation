// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Windowing.Windows;

/// <summary>A picture to put on, or read from, the clipboard.</summary>
/// <param name="Width">The width in pixels.</param>
/// <param name="Height">The height in pixels.</param>
/// <param name="Rgba">The rows from the top, four bytes a pixel in red, green, blue, alpha order, the alpha straight.</param>
[DebuggerDisplay("ClipboardImage {Width}x{Height}")]
public sealed record ClipboardImage(int Width, int Height, ReadOnlyMemory<byte> Rgba)
{
    /// <summary>Gets the number of bytes one pixel takes.</summary>
    public static int BytesPerPixel => sizeof(uint);

    /// <summary>Gets a value indicating whether the dimensions are positive and the pixels fill them exactly.</summary>
    public bool IsComplete => Width > 0 && Height > 0 && (long)Width * Height * BytesPerPixel == Rgba.Length;
}
