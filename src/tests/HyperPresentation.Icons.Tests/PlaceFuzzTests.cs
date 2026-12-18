// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

extern alias EndPointGenerator;

using CsCheck;
using Spot = EndPointGenerator::HyperPresentation.Icons.Generator.Place;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks that a place in a layout keeps the path and the numbers it is given and is equal exactly when all of them are.</summary>
public sealed class PlaceFuzzTests
{
    /// <summary>Gets places of any path and numbers.</summary>
    private static Gen<Spot> Places { get; } = Gen.Select(
        Gen.String,
        Gen.Int,
        Gen.Int,
        Gen.Int,
        Gen.Int,
        Gen.Int,
        Gen.Int,
        static (path, start, length, line, column, endLine, endColumn) => new Spot(path, start, length, line, column, endLine, endColumn));

    /// <summary>Fuzzes construction: the place holds what was given and deconstructs to it.</summary>
    [Test]
    [Category("Fuzz")]
    public void New_AnyParts_AreKeptAndDeconstructed() =>
        Places.Sample(
            static place =>
            {
                var (path, start, length, line, column, endLine, endColumn) = place;
                var again = new Spot(path, start, length, line, column, endLine, endColumn);
                if (again != place || place.Path != path || place.Start != start || place.Length != length || place.Line != line || place.Column != column
                    || place.EndLine != endLine || place.EndColumn != endColumn)
                {
                    throw new InvalidOperationException("The place changed what it was given.");
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Fuzzes equality: two places are equal exactly when every part is, and equal places have the same hash.</summary>
    [Test]
    [Category("Fuzz")]
    public void Equals_AnyTwoPlaces_AreEqualExactlyWhenEveryPartIs() =>
        Gen.Select(Places, Places, Gen.Bool).Sample(
            static (first, second, copy) =>
            {
                var other = copy ? first with { } : second;
                var expected = first.Path == other.Path && first.Start == other.Start && first.Length == other.Length && first.Line == other.Line
                    && first.Column == other.Column && first.EndLine == other.EndLine && first.EndColumn == other.EndColumn;
                if (first.Equals(other) != expected || (first == other) != expected || (first != other) == expected || (expected && first.GetHashCode() != other.GetHashCode()))
                {
                    throw new InvalidOperationException("Equality does not follow the parts.");
                }
            },
            iter: FuzzCounts.Iterations);
}
