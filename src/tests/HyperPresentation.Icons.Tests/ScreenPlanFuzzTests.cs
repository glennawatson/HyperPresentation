// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

extern alias EndPointGenerator;

using CsCheck;
using Needs = EndPointGenerator::HyperPresentation.Icons.Generator.Needed;
using Problem = EndPointGenerator::HyperPresentation.Icons.Generator.DiagnosticInfo;
using Spot = EndPointGenerator::HyperPresentation.Icons.Generator.Place;
using ThePlan = EndPointGenerator::HyperPresentation.Icons.Generator.ScreenPlan;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks that the plan of a screen keeps the names, the source, the needs and the problems it is given and is equal exactly when all of them are.</summary>
public sealed class ScreenPlanFuzzTests
{
    /// <summary>The most needs or problems generated.</summary>
    private const int MostItems = 3;

    /// <summary>Gets needs of any name and identity at no place in particular.</summary>
    private static Gen<Needs> Needed { get; } = Gen.Select(Gen.String, Gen.String, static (name, id) => new Needs(name, id, new Spot(string.Empty, 0, 0, 0, 0, 0, 0)));

    /// <summary>Gets problems of any id and message at no place in particular.</summary>
    private static Gen<Problem> Problems { get; } = Gen.Select(Gen.String, Gen.String, static (id, message) => new Problem(id, message, new Spot(string.Empty, 0, 0, 0, 0, 0, 0)));

    /// <summary>Gets plans of any parts.</summary>
    private static Gen<ThePlan> Plans { get; } = Gen.Select(
        Gen.String,
        Gen.String,
        Needed.Array[0, MostItems],
        Problems.Array[0, MostItems],
        static (hint, source, needs, problems) => new ThePlan(hint, source, new(needs), new(problems)));

    /// <summary>Fuzzes construction: the plan holds what was given, in order, and deconstructs to it.</summary>
    [Test]
    [Category("Fuzz")]
    public void New_AnyParts_AreKeptInOrderAndDeconstructed() =>
        Gen.Select(Gen.String, Gen.String, Needed.Array[0, MostItems], Problems.Array[0, MostItems]).Sample(
            static (hint, source, needs, problems) =>
            {
                var plan = new ThePlan(hint, source, new(needs), new(problems));
                var (deconstructedHint, deconstructedSource, _, _) = plan;
                if (plan.HintName != hint || plan.Source != source || !plan.Needs.SequenceEqual(needs) || !plan.Problems.SequenceEqual(problems)
                    || deconstructedHint != hint || deconstructedSource != source)
                {
                    throw new InvalidOperationException("The plan changed what it was given.");
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Fuzzes equality: two plans are equal exactly when every part is, and equal plans have the same hash.</summary>
    [Test]
    [Category("Fuzz")]
    public void Equals_AnyTwoPlans_AreEqualExactlyWhenEveryPartIs() =>
        Gen.Select(Plans, Plans, Gen.Bool).Sample(
            static (first, second, copy) =>
            {
                var other = copy ? first with { } : second;
                var expected = first.HintName == other.HintName && first.Source == other.Source && first.Needs.SequenceEqual(other.Needs) && first.Problems.SequenceEqual(other.Problems);
                if (first.Equals(other) != expected || (first == other) != expected || (first != other) == expected || (expected && first.GetHashCode() != other.GetHashCode()))
                {
                    throw new InvalidOperationException("Equality does not follow the parts.");
                }
            },
            iter: FuzzCounts.Iterations);
}
