// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Core.Rendering;

/// <summary>
/// Fills closed outlines into coverage: for each pixel, how much of it the outlines cover. Text asks the surface factory of its
/// backend for one, so a backend whose system fills outlines faster than managed code does, as a browser page's does, fills
/// glyphs with it. A factory that is not one leaves text to fill outlines itself.
/// </summary>
public interface ICoverageFiller
{
    /// <summary>Fills outlines by the non-zero rule, which is how fonts wind theirs.</summary>
    /// <param name="edges">The outlines as straight edges, four numbers each: where it starts and where it ends, in pixels.</param>
    /// <param name="shiftX">What to add to every horizontal position, so the outlines sit inside the coverage.</param>
    /// <param name="shiftY">What to add to every vertical position.</param>
    /// <param name="width">The coverage's width in pixels.</param>
    /// <param name="height">The coverage's height in pixels.</param>
    /// <param name="coverage">Receives one byte for each pixel, row after row: 0 for a pixel the outlines miss, 255 for one they cover.</param>
    /// <returns><see langword="false"/> when the filler cannot fill now, and the caller fills the outlines itself.</returns>
    bool TryFill(ReadOnlySpan<float> edges, float shiftX, float shiftY, int width, int height, Span<byte> coverage);
}
