// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives the script font names any code point, and the blocks of known scripts every code point they hold.</summary>
public sealed class ScriptFontNamesFuzzTests
{
    /// <summary>The first code point any script has names for.</summary>
    private const int FirstScript = 0x0530;

    /// <summary>The last code point any script has names for.</summary>
    private const int LastScript = 0x3FFFF;

    /// <summary>Gets code points from the whole range, with the edges of the blocks and the extremes now and then.</summary>
    private static Gen<int> CodePoints { get; } = Gen.Frequency(
        (FuzzCounts.Common, Gen.Int[0, 0x31000]),
        (FuzzCounts.Common, Gen.Int[0x1FFF0, 0x40010]),
        (FuzzCounts.Rare, Gen.OneOf(int.MinValue, -1, 0, int.MaxValue, FirstScript - 1, FirstScript, LastScript, LastScript + 1)));

    /// <summary>Verifies a code point has names exactly inside the range the scripts span, and never null names.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyCodePoint_HasNamesOnlyInsideTheScripts()
    {
        var cases = new CaseCount();
        CodePoints.Sample(
            codePoint =>
            {
                _ = cases.Add();
                var names = ScriptFontNames.For(codePoint);
                return codePoint is < FirstScript or > LastScript
                    ? names.Length == 0
                    : Array.TrueForAll(names, static name => !string.IsNullOrEmpty(name)) && names.SequenceEqual(ScriptFontNames.For(codePoint));
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies every code point of a block whose script is known to the Unicode standard starts its names with that script's name.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyCodePointOfAKnownBlock_StartsWithTheNameOfItsScript()
    {
        var cases = new CaseCount();
        Block[] blocks =
        [
            new(0x0530, 0x058F, "Armenian"),
            new(0x0590, 0x05FF, "Hebrew"),
            new(0x0600, 0x06FF, "Arabic"),
            new(0x0900, 0x097F, "Devanagari"),
            new(0x0E00, 0x0E7F, "Thai"),
            new(0x1000, 0x109F, "Myanmar"),
            new(0x10A0, 0x10FF, "Georgian"),
            new(0x1780, 0x17FF, "Khmer"),
        ];
        Gen.Select(Gen.Int[0, blocks.Length - 1], Gen.Double.Unit).Sample(
            (pick, fraction) =>
            {
                _ = cases.Add();
                var block = blocks[pick];
                var codePoint = block.First + (int)(fraction * (block.Last - block.First));
                return ScriptFontNames.For(codePoint) is [var first, ..] && first == block.Script;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>A block of code points that belong to one script.</summary>
    /// <param name="First">The first code point.</param>
    /// <param name="Last">The last code point.</param>
    /// <param name="Script">The script's name.</param>
    private sealed record Block(int First, int Last, string Script);
}
