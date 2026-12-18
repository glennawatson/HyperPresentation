// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

extern alias EndPointGenerator;

using CsCheck;
using Needs = EndPointGenerator::HyperPresentation.Icons.Generator.Needed;
using Spot = EndPointGenerator::HyperPresentation.Icons.Generator.Place;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks that an icon a screen needs keeps the name, the identity and the place it is given and is equal exactly when all of them are.</summary>
public sealed class NeededFuzzTests
{
    /// <summary>Gets places of any path and start.</summary>
    private static Gen<Spot> Places { get; } = Gen.Select(Gen.String, Gen.Int, static (path, start) => new Spot(path, start, 0, 0, 0, 0, 0));

    /// <summary>Gets needs of any name, identity and place.</summary>
    private static Gen<Needs> Needed { get; } = Gen.Select(Gen.String, Gen.String, Places, static (name, id, place) => new Needs(name, id, place));

    /// <summary>Fuzzes construction: the need holds what was given and deconstructs to it.</summary>
    [Test]
    [Category("Fuzz")]
    public void New_AnyParts_AreKeptAndDeconstructed() =>
        Gen.Select(Gen.String, Gen.String, Places).Sample(
            static (name, id, place) =>
            {
                var need = new Needs(name, id, place);
                var (deconstructedName, deconstructedId, deconstructedPlace) = need;
                if (need.Name != name || need.Id != id || need.Where != place || deconstructedName != name || deconstructedId != id || deconstructedPlace != place)
                {
                    throw new InvalidOperationException("The need changed what it was given.");
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Fuzzes equality: two needs are equal exactly when every part is, and equal needs have the same hash.</summary>
    [Test]
    [Category("Fuzz")]
    public void Equals_AnyTwoNeeds_AreEqualExactlyWhenEveryPartIs() =>
        Gen.Select(Needed, Needed, Gen.Bool).Sample(
            static (first, second, copy) =>
            {
                var other = copy ? first with { } : second;
                var expected = first.Name == other.Name && first.Id == other.Id && first.Where == other.Where;
                if (first.Equals(other) != expected || (first == other) != expected || (first != other) == expected || (expected && first.GetHashCode() != other.GetHashCode()))
                {
                    throw new InvalidOperationException("Equality does not follow the parts.");
                }
            },
            iter: FuzzCounts.Iterations);
}
