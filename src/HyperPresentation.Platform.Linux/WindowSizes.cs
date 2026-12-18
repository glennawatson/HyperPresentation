// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Platform.Linux;

/// <summary>Tells a window size that can be drawn from a number another program made up.</summary>
internal static class WindowSizes
{
    /// <summary>The largest side drawn, which is the largest texture side most graphics cards take.</summary>
    internal const int LargestSide = 16_384;

    /// <summary>Tells whether a size can be drawn. A frame much larger than this cannot be held in memory, so drawing it would fail.</summary>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <returns><see langword="true"/> when neither side is negative or too large.</returns>
    internal static bool CanDraw(int width, int height) => width is >= 0 and <= LargestSide && height is >= 0 and <= LargestSide;
}
