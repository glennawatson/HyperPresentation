// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Rendering;

namespace HyperPresentation.Platform.Browser.Tests;

/// <summary>A filler that covers every pixel whole, or declines, and remembers what it was last asked for.</summary>
/// <param name="fills">Whether it fills.</param>
internal sealed class FixedCoverageFiller(bool fills) : ICoverageFiller
{
    /// <summary>Gets what the last fill was asked for: the count of edge numbers, the shifts and the size.</summary>
    public (int Numbers, float ShiftX, float ShiftY, int Width, int Height) Last { get; private set; }

    /// <inheritdoc/>
    public bool TryFill(ReadOnlySpan<float> edges, float shiftX, float shiftY, int width, int height, Span<byte> coverage)
    {
        Last = (edges.Length, shiftX, shiftY, width, height);
        if (fills)
        {
            coverage.Fill(byte.MaxValue);
        }

        return fills;
    }
}
