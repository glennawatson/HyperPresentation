// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Blocks;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Fuzzes <see cref="BlockHighlights"/> against the plain versions of its rules.</summary>
public sealed class BlockHighlightsFuzzTests
{
    /// <summary>The most highlights in a case.</summary>
    private const int MostHighlights = 16;

    /// <summary>The most blocks or characters named.</summary>
    private const int Farthest = 6;

    /// <summary>Verifies that sorting keeps only what marks something, in block then start order, and that a block's first is after all earlier blocks'.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task SortedAndFirstOf_AnyHighlights_MatchThePlainVersions()
    {
        var checkedCases = 0;
        var places = Gen.Int[-1, Farthest];
        var highlights = Gen.Select(places, places, places, static (block, start, length) => new TextHighlight(block, start, length)).Array[0, MostHighlights];
        Gen.Select(highlights, places).Sample(
            (given, block) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var sorted = BlockHighlights.Sorted(given);
                TextHighlight[] plain = [.. given.Where(static one => one is { Block: >= 0, Start: >= 0, Length: > 0 }).OrderBy(static one => one.Block).ThenBy(static one => one.Start)];
                return sorted.Length == plain.Length && Places(sorted).SequenceEqual(Places(plain))
                    && BlockHighlights.FirstOf(sorted, block) == plain.Count(one => one.Block < block) && BlockHighlights.Sorted(null).Length == 0;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Gives where highlights start, leaving out their lengths, which equal starts may order either way.</summary>
    /// <param name="highlights">The highlights.</param>
    /// <returns>Their places.</returns>
    private static IEnumerable<TextHighlight> Places(TextHighlight[] highlights) => highlights.Select(static one => new TextHighlight(one.Block, one.Start, 0));
}
