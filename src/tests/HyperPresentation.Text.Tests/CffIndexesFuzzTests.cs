// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Fonts;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives the set of CFF indexes of a font any three indexes.</summary>
public sealed class CffIndexesFuzzTests
{
    /// <summary>Gets indexes of any numbers.</summary>
    private static Gen<CffIndex> Indexes { get; } = Gen.Select(
        FuzzNumbers.Number,
        FuzzNumbers.Number,
        FuzzNumbers.Number,
        FuzzNumbers.Number,
        static (count, size, start, origin) => new CffIndex(count, size, start, origin));

    /// <summary>Verifies the set keeps its three indexes and is compared by them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyIndexes_AreKeptAndComparedByValue()
    {
        var cases = new CaseCount();
        Gen.Select(Indexes, Indexes, Indexes).Sample(
            (charStrings, strings, subrs) =>
            {
                _ = cases.Add();
                var set = new CffIndexes(charStrings, strings, subrs);
                var copy = new CffIndexes(charStrings, strings, subrs);
                var (first, second, third) = set;
                return set.CharStrings == charStrings && set.Strings == strings && set.GlobalSubrs == subrs
                    && first == charStrings && second == strings && third == subrs
                    && set == copy && set.GetHashCode() == copy.GetHashCode()
                    && set != set with { GlobalSubrs = subrs with { Count = subrs.Count + 1 } };
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies the equality of sets follows the rules of equality.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySets_FollowTheRulesOfEquality()
    {
        Gen.Select(Indexes, Indexes, Indexes, static (charStrings, strings, subrs) => new CffIndexes(charStrings, strings, subrs)).Equality();

        await Assert.That(new CffIndexes(default, default, default)).IsEqualTo(default(CffIndexes));
    }
}
