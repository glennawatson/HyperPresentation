// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Testing;

namespace HyperPresentation.Core.Tests.Accessibility;

/// <summary>Checks that bounds keep the numbers they are given and are equal exactly when every number is.</summary>
public sealed class AccessibleBoundsFuzzTests
{
    /// <summary>Gets bounds of any numbers, with edge numbers now and then.</summary>
    private static Gen<AccessibleBounds> Bounds { get; } =
        Gen.Select(FuzzValues.Int, FuzzValues.Int, FuzzValues.Int, FuzzValues.Int, static (x, y, width, height) => new AccessibleBounds(x, y, width, height));

    /// <summary>Fuzzes construction: the bounds hold the numbers given, deconstruct to them, and print them.</summary>
    [Test]
    [Category("Fuzz")]
    public void New_AnyNumbers_AreKeptAndDeconstructed() =>
        Gen.Select(FuzzValues.Int, FuzzValues.Int, FuzzValues.Int, FuzzValues.Int).Sample(
            static (x, y, width, height) =>
            {
                var bounds = new AccessibleBounds(x, y, width, height);
                var (deconstructedX, deconstructedY, deconstructedWidth, deconstructedHeight) = bounds;
                var printed = bounds.ToString();
                if (bounds.X != x || bounds.Y != y || bounds.Width != width || bounds.Height != height
                    || deconstructedX != x || deconstructedY != y || deconstructedWidth != width || deconstructedHeight != height
                    || !printed.Contains($"X = {x}", StringComparison.Ordinal) || !printed.Contains($"Height = {height}", StringComparison.Ordinal))
                {
                    throw new InvalidOperationException("The bounds changed a number they were given.");
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Fuzzes equality: two bounds are equal exactly when all four numbers are, and equal bounds have the same hash.</summary>
    [Test]
    [Category("Fuzz")]
    public void Equals_AnyTwoBounds_AreEqualExactlyWhenEveryNumberIs() =>
        Gen.Select(Bounds, Bounds, Gen.Int[0, 1]).Sample(
            static (first, second, same) =>
            {
                var other = same == 1 ? new AccessibleBounds(first.X, first.Y, first.Width, first.Height) : second;
                var expected = first.X == other.X && first.Y == other.Y && first.Width == other.Width && first.Height == other.Height;
                if (first.Equals(other) != expected || (first == other) != expected || (first != other) == expected || first.Equals((object)other) != expected
                    || (expected && first.GetHashCode() != other.GetHashCode()) || first.Equals(null))
                {
                    throw new InvalidOperationException("Equality does not follow the numbers.");
                }
            },
            iter: FuzzCounts.Iterations);
}
