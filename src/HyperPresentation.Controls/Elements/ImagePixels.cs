// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>A picture an app gives an image view: premultiplied BGRA pixels, rows top to bottom with no gap between them.</summary>
/// <param name="Width">The width in pixels.</param>
/// <param name="Height">The height in pixels.</param>
/// <param name="Bgra">The pixels, four bytes each.</param>
[DebuggerDisplay("ImagePixels {Width}x{Height}")]
public sealed record ImagePixels(int Width, int Height, ReadOnlyMemory<byte> Bgra)
{
    /// <summary>Gets the bytes in one row.</summary>
    public int Stride => Width * BytesPerPixel;

    /// <summary>Gets a value indicating whether the pixels fill the size given.</summary>
    public bool IsComplete => Width > 0 && Height > 0 && Bgra.Length >= Stride * Height;

    /// <summary>Gets the bytes in one pixel.</summary>
    private static int BytesPerPixel => sizeof(uint);
}
