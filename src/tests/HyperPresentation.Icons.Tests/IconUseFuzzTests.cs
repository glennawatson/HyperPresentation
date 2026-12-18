// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks that the place a layout uses an icon at keeps what it is given and is equal exactly when all of it is.</summary>
public sealed class IconUseFuzzTests
{
    /// <summary>Gets uses of any name and place.</summary>
    private static Gen<IconUse> Uses { get; } = Gen.Select(Gen.String, Gen.Int, Gen.Int, static (name, start, length) => new IconUse(name, start, length));

    /// <summary>Fuzzes construction: the use holds the name and place given and deconstructs to them.</summary>
    [Test]
    [Category("Fuzz")]
    public void New_AnyNameAndPlace_AreKeptAndDeconstructed() =>
        Gen.Select(Gen.String, Gen.Int, Gen.Int).Sample(
            static (name, start, length) =>
            {
                var use = new IconUse(name, start, length);
                var (deconstructedName, deconstructedStart, deconstructedLength) = use;
                if (use.Name != name || use.Start != start || use.Length != length || deconstructedName != name || deconstructedStart != start || deconstructedLength != length)
                {
                    throw new InvalidOperationException("The use changed what it was given.");
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Fuzzes equality: two uses are equal exactly when the name and the place are, and equal uses have the same hash.</summary>
    [Test]
    [Category("Fuzz")]
    public void Equals_AnyTwoUses_AreEqualExactlyWhenEveryPartIs() =>
        Gen.Select(Uses, Uses, Gen.Bool).Sample(
            static (first, second, copy) =>
            {
                var other = copy ? first with { } : second;
                var expected = first.Name == other.Name && first.Start == other.Start && first.Length == other.Length;
                if (first.Equals(other) != expected || (first == other) != expected || (first != other) == expected || (expected && first.GetHashCode() != other.GetHashCode()))
                {
                    throw new InvalidOperationException("Equality does not follow the name and the place.");
                }
            },
            iter: FuzzCounts.Iterations);
}
