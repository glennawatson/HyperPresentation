// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using System.Runtime.CompilerServices;

namespace HyperPresentation.Rendering.Cpu;

/// <summary>Sizes the scaled copies of pictures and gives back their memory.</summary>
internal static class ScaledCopies
{
    /// <summary>
    /// The most pixels a kept scaling may have. A page picture of the side panel stays under it at twice the usual scale. The picture
    /// that stands in for a whole page while its tiles are made does not at the usual zoom, and must not be kept: it is shown for a
    /// few frames only, so keeping it costs a copy as large as the page for nothing.
    /// </summary>
    private const long MaxPixels = 1L << 18;

    /// <summary>Says whether a draw is one whose scaling may be kept: smooth, scaled, and small.</summary>
    /// <param name="surface">The surface.</param>
    /// <param name="request">Where the surface goes and how.</param>
    /// <returns><see langword="true"/> when its scaling may be kept.</returns>
    internal static bool IsKept(CpuPixelSurface surface, in BlitRequest request) =>
        request.Smooth
        && request.Width > 0
        && request.Height > 0
        && (request.Width != surface.Width || request.Height != surface.Height)
        && (long)request.Width * request.Height <= MaxPixels;

    /// <summary>Gets the bytes a kept scaling holds.</summary>
    /// <param name="key">The scaling.</param>
    /// <returns>The bytes of its pixels.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static long SizeOf(in ScaledCopyKey key) => (long)key.Width * key.Height * ScaledCopyCache.BytesPerPixel;

    /// <summary>Gives scaled pixels back to the pool.</summary>
    /// <param name="pixels">The pixels.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void Return(byte[] pixels) => ArrayPool<byte>.Shared.Return(pixels);
}
