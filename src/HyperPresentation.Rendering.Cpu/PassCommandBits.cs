// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Rendering.Cpu;

/// <summary>Compares drawing commands exactly.</summary>
internal static class PassCommandBits
{
    /// <summary>Tells whether two numbers hold the same bits, which is stricter than being equal: a frame is only left undrawn when nothing could differ.</summary>
    /// <param name="first">One number.</param>
    /// <param name="second">The other.</param>
    /// <returns><see langword="true"/> when the bits are the same.</returns>
    internal static bool Same(double first, double second) => BitConverter.DoubleToInt64Bits(first) == BitConverter.DoubleToInt64Bits(second);
}
