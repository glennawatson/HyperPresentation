// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Rendering;

namespace HyperPresentation.Text.Tests;

/// <summary>A filler that counts what it is asked for and covers every pixel the same amount, or declines.</summary>
/// <param name="fills">Whether it fills, or declines so the caller fills.</param>
/// <param name="level">The coverage it gives every pixel.</param>
internal sealed class CountingFiller(bool fills, byte level) : ICoverageFiller
{
    /// <summary>Gets the fills it was asked for.</summary>
    public int Asked { get; private set; }

    /// <summary>Gets the horizontal shift of the last fill it was asked for.</summary>
    public float LastShiftX { get; private set; }

    /// <summary>Gets the count of numbers in the edges of the last fill it was asked for.</summary>
    public int LastNumbers { get; private set; }

    /// <inheritdoc/>
    public bool TryFill(ReadOnlySpan<float> edges, float shiftX, float shiftY, int width, int height, Span<byte> coverage)
    {
        Asked++;
        LastShiftX = shiftX;
        LastNumbers = edges.Length;
        if (!fills)
        {
            return false;
        }

        coverage.Fill(level);
        return true;
    }
}
