// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Text.Tests;

/// <summary>Compares the single precision numbers the fuzz tests check, within a tolerance.</summary>
public static class FuzzFloats
{
    /// <summary>How far apart two numbers of one size may be and still be the same number, relative to their size or to one.</summary>
    private const float Tolerance = 1e-4F;

    /// <summary>Determines whether two numbers are the same within the tolerance, two NaN counting as the same and two infinities of one sign too.</summary>
    /// <param name="first">The first number.</param>
    /// <param name="second">The second number.</param>
    /// <returns><see langword="true"/> when they are the same number.</returns>
    public static bool Near(float first, float second)
    {
        if (float.IsNaN(first) || float.IsNaN(second))
        {
            return float.IsNaN(first) && float.IsNaN(second);
        }

        return float.IsInfinity(first) || float.IsInfinity(second)
            ? float.IsInfinity(first) && float.IsInfinity(second) && float.IsNegative(first) == float.IsNegative(second)
            : Math.Abs(first - second) <= Tolerance * Math.Max(1F, Math.Max(Math.Abs(first), Math.Abs(second)));
    }

    /// <summary>Determines whether two double precision numbers are the same within the tolerance, as for single precision ones.</summary>
    /// <param name="first">The first number.</param>
    /// <param name="second">The second number.</param>
    /// <returns><see langword="true"/> when they are the same number.</returns>
    public static bool Near(double first, double second) => Near((float)first, (float)second);
}
