// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;

namespace HyperPresentation.Text.Tests;

/// <summary>Generators of ordinary numbers and words that stay distinct from their neighbour, so a value can always be changed by adding one.</summary>
public static class FuzzNumbers
{
    /// <summary>The largest coordinate or count.</summary>
    private const int Largest = 5_000;

    /// <summary>Gets whole-number single precision coordinates, with ties and negatives.</summary>
    public static Gen<float> Coordinate { get; } = Gen.Int[-Largest, Largest].Select(static value => (float)value);

    /// <summary>Gets integers of an ordinary size, with the extremes now and then; none is the largest, so one can be added.</summary>
    public static Gen<int> Number { get; } = Gen.Frequency(
        (FuzzCounts.Common, Gen.Int[-Largest, Largest]),
        (FuzzCounts.Rare, Gen.OneOf(int.MinValue, 0, int.MaxValue - 1)));

    /// <summary>Gets unsigned integers, with the extremes now and then; none is the largest, so one can be added.</summary>
    public static Gen<uint> Mask { get; } = Gen.Frequency(
        (FuzzCounts.Common, Gen.UInt[0, Largest]),
        (FuzzCounts.Rare, Gen.OneOf(0U, uint.MaxValue - 1)));

    /// <summary>Gets words that are never null.</summary>
    public static Gen<string> Word { get; } = Gen.Frequency(
        (FuzzCounts.Common, Gen.String),
        (FuzzCounts.Common, Gen.String[Gen.Char[char.MinValue, char.MaxValue], 0, 6]),
        (FuzzCounts.Rare, Gen.OneOf(string.Empty, "\0", "\ud800", "\U0000202E", "..")));
}
