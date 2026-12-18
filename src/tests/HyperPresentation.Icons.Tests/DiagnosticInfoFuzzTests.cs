// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

extern alias EndPointGenerator;

using CsCheck;
using Problem = EndPointGenerator::HyperPresentation.Icons.Generator.DiagnosticInfo;
using Spot = EndPointGenerator::HyperPresentation.Icons.Generator.Place;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks that a problem the generator found keeps the id, the message and the place it is given and is equal exactly when all of them are.</summary>
public sealed class DiagnosticInfoFuzzTests
{
    /// <summary>Gets places of any path and start.</summary>
    private static Gen<Spot> Places { get; } = Gen.Select(Gen.String, Gen.Int, static (path, start) => new Spot(path, start, 0, 0, 0, 0, 0));

    /// <summary>Gets problems of any id, message and place.</summary>
    private static Gen<Problem> Problems { get; } = Gen.Select(Gen.String, Gen.String, Places, static (id, message, place) => new Problem(id, message, place));

    /// <summary>Fuzzes construction: the problem holds what was given and deconstructs to it.</summary>
    [Test]
    [Category("Fuzz")]
    public void New_AnyParts_AreKeptAndDeconstructed() =>
        Gen.Select(Gen.String, Gen.String, Places).Sample(
            static (id, message, place) =>
            {
                var problem = new Problem(id, message, place);
                var (deconstructedId, deconstructedMessage, deconstructedPlace) = problem;
                if (problem.Id != id || problem.Message != message || problem.Where != place || deconstructedId != id || deconstructedMessage != message || deconstructedPlace != place)
                {
                    throw new InvalidOperationException("The problem changed what it was given.");
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Fuzzes equality: two problems are equal exactly when every part is, and equal problems have the same hash.</summary>
    [Test]
    [Category("Fuzz")]
    public void Equals_AnyTwoProblems_AreEqualExactlyWhenEveryPartIs() =>
        Gen.Select(Problems, Problems, Gen.Bool).Sample(
            static (first, second, copy) =>
            {
                var other = copy ? first with { } : second;
                var expected = first.Id == other.Id && first.Message == other.Message && first.Where == other.Where;
                if (first.Equals(other) != expected || (first == other) != expected || (first != other) == expected || (expected && first.GetHashCode() != other.GetHashCode()))
                {
                    throw new InvalidOperationException("Equality does not follow the parts.");
                }
            },
            iter: FuzzCounts.Iterations);
}
