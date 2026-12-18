// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives lookup entries any lookup, mask and value.</summary>
public sealed class LookupEntryFuzzTests
{
    /// <summary>Verifies an entry keeps its lookup, mask and value and is compared by all three.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyNumbers_AreKeptAndComparedByValue()
    {
        var cases = new CaseCount();
        Gen.Select(FuzzNumbers.Number, FuzzNumbers.Mask, FuzzNumbers.Number).Sample(
            (lookup, mask, value) =>
            {
                _ = cases.Add();
                var entry = new LookupEntry(lookup, mask, value);
                var copy = new LookupEntry(lookup, mask, value);
                var (deconstructedLookup, deconstructedMask, deconstructedValue) = entry;
                return entry.Lookup == lookup && entry.Mask == mask && entry.Value == value
                    && deconstructedLookup == lookup && deconstructedMask == mask && deconstructedValue == value
                    && entry == copy && entry.GetHashCode() == copy.GetHashCode()
                    && entry != entry with { Lookup = lookup + 1 } && entry != entry with { Mask = mask + 1 } && entry != entry with { Value = value + 1 };
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies the equality of entries follows the rules of equality.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyEntries_FollowTheRulesOfEquality()
    {
        Gen.Select(FuzzNumbers.Number, FuzzNumbers.Mask, FuzzNumbers.Number, static (lookup, mask, value) => new LookupEntry(lookup, mask, value)).Equality();

        await Assert.That(new LookupEntry(0, 0, 0)).IsEqualTo(default(LookupEntry));
    }
}
