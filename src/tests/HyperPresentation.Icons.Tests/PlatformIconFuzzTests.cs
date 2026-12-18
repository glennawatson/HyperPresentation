// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks that what an end point changes for an icon keeps what it is given and is equal exactly when all of it is.</summary>
public sealed class PlatformIconFuzzTests
{
    /// <summary>Gets changes of any end point, file, kind, tint and sizes.</summary>
    private static Gen<PlatformIcon> Changes { get; } =
        Gen.Select(Gen.String, Gen.String, Gen.String, Gen.String, Gen.String, static (endPoint, file, kind, tint, sizes) => new PlatformIcon(endPoint, file, kind, tint, sizes));

    /// <summary>Fuzzes construction: the change holds what was given and deconstructs to it.</summary>
    [Test]
    [Category("Fuzz")]
    public void New_AnyParts_AreKeptAndDeconstructed() =>
        Gen.Select(Gen.String, Gen.String, Gen.String, Gen.String, Gen.String).Sample(
            static (endPoint, file, kind, tint, sizes) =>
            {
                var change = new PlatformIcon(endPoint, file, kind, tint, sizes);
                var (deconstructedEndPoint, deconstructedFile, deconstructedKind, deconstructedTint, deconstructedSizes) = change;
                if (change.EndPoint != endPoint || change.File != file || change.Kind != kind || change.Tint != tint || change.Sizes != sizes
                    || deconstructedEndPoint != endPoint || deconstructedFile != file || deconstructedKind != kind || deconstructedTint != tint || deconstructedSizes != sizes)
                {
                    throw new InvalidOperationException("The change did not keep what it was given.");
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Fuzzes equality: two changes are equal exactly when every part is, and equal changes have the same hash.</summary>
    [Test]
    [Category("Fuzz")]
    public void Equals_AnyTwoChanges_AreEqualExactlyWhenEveryPartIs() =>
        Gen.Select(Changes, Changes, Gen.Bool).Sample(
            static (first, second, copy) =>
            {
                var other = copy ? first with { } : second;
                var expected = first.EndPoint == other.EndPoint && first.File == other.File && first.Kind == other.Kind && first.Tint == other.Tint && first.Sizes == other.Sizes;
                if (first.Equals(other) != expected || (first == other) != expected || (first != other) == expected || (expected && first.GetHashCode() != other.GetHashCode()))
                {
                    throw new InvalidOperationException("Equality does not follow the parts.");
                }
            },
            iter: FuzzCounts.Iterations);
}
