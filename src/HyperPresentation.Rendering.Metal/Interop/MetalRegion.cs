// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.InteropServices;

namespace HyperPresentation.Rendering.Metal.Interop;

/// <summary>Metal's <c>MTLRegion</c>: an origin and a size of three <c>NSUInteger</c> values each, which are 64 bits wide on every Mac, 48 bytes in all.</summary>
/// <param name="X">The left edge in pixels.</param>
/// <param name="Y">The top edge in pixels.</param>
/// <param name="Z">The first slice.</param>
/// <param name="Width">The width in pixels.</param>
/// <param name="Height">The height in pixels.</param>
/// <param name="Depth">The number of slices.</param>
[StructLayout(LayoutKind.Sequential)]
[DebuggerDisplay("MetalRegion: {X}, {Y}, {Width} x {Height}")]
public readonly record struct MetalRegion(ulong X, ulong Y, ulong Z, ulong Width, ulong Height, ulong Depth)
{
    /// <summary>Gets the region of a whole two-dimensional texture: one slice from the top left corner.</summary>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <returns>The region.</returns>
    public static MetalRegion Whole(int width, int height) => new(0, 0, 0, (ulong)width, (ulong)height, 1);
}
