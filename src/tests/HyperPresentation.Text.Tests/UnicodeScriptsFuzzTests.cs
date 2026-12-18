// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives the script lookup any code point and any name, and every code point of the well-known blocks.</summary>
public sealed class UnicodeScriptsFuzzTests
{
    /// <summary>Verifies any number has a script with a name and at least one tag, and one that no script holds is the common script.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyNumber_HasAScriptWithATag()
    {
        var cases = new CaseCount();
        Gen.Frequency((FuzzCounts.Common, EnumValues.CodePoints), (FuzzCounts.Rare, EnumValues.NotCodePoints)).Sample(
            number =>
            {
                _ = cases.Add();
                var script = UnicodeScripts.Of(number);
                return !string.IsNullOrEmpty(script.Name) && script.Tags.Length > 0
                    && ReferenceEquals(script, UnicodeScripts.Of(number)) && script.IsCommon == ReferenceEquals(script, ShapingScript.Common);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies every code point of a block with a known script has that script's name and kind.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyCodePointOfAKnownBlock_HasItsScript()
    {
        var cases = new CaseCount();
        Block[] blocks =
        [
            new(0x0041, 0x005A, "Latn", ShapingKind.Default),
            new(0x0370, 0x03FF, "Grek", ShapingKind.Default),
            new(0x0400, 0x04FF, "Cyrl", ShapingKind.Default),
            new(0x0591, 0x05F4, "Hebr", ShapingKind.Default),
            new(0x0600, 0x06FF, "Arab", ShapingKind.Arabic),
            new(0x0900, 0x097F, "Deva", ShapingKind.Indic),
            new(0x0E00, 0x0E7F, "Thai", ShapingKind.Default),
            new(0x1000, 0x109F, "Mymr", ShapingKind.Myanmar),
            new(0x1780, 0x17FF, "Khmr", ShapingKind.Khmer),
            new(0x1800, 0x18AF, "Mong", ShapingKind.UniversalJoining),
            new(0x4E00, 0x9FFF, "Hani", ShapingKind.Default),
            new(0xAC00, 0xD7AF, "Hang", ShapingKind.Default),
        ];
        Gen.Select(Gen.Int[0, blocks.Length - 1], Gen.Double.Unit).Sample(
            (pick, fraction) =>
            {
                _ = cases.Add();
                var block = blocks[pick];
                var script = UnicodeScripts.Of(block.First + (int)(fraction * (block.Last - block.First)));
                return string.Equals(script.Name, block.Name, StringComparison.Ordinal) && script.Kind == block.Kind && !script.IsCommon;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a script found by name, in any letter case, is the script of that name, and an unknown name makes a default script that keeps the name.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyName_FindsItsScriptOrMakesOne()
    {
        var cases = new CaseCount();
        string[] known = ["Latn", "Arab", "Deva", "Thai", "Hani", "Khmr", "Mymr", "Mong"];
        Gen.Select(Gen.Int[0, known.Length - 1], Gen.Bool, Gen.Bool, FuzzNumbers.Word).Sample(
            (pick, upper, lower, word) =>
            {
                _ = cases.Add();
                var name = known[pick];
                if (upper)
                {
                    name = name.ToUpperInvariant();
                }
                else if (lower)
                {
                    name = name.ToLowerInvariant();
                }

                var found = UnicodeScripts.Named(name);
                var made = UnicodeScripts.Named($"{word}~");
                return string.Equals(found.Name, known[pick], StringComparison.Ordinal) && ReferenceEquals(found, UnicodeScripts.Named(name))
                    && made.Name.Length == word.Length + 1 && made.Kind == ShapingKind.Default && made.Tags.Length == 1
                    && made.Tags[0] == OtTag.Of(made.Name.ToLower(CultureInfo.InvariantCulture));
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a missing name is refused with the documented exception.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Named_Null_IsRefused() =>
        await Assert.That(static () => UnicodeScripts.Named(null!)).Throws<ArgumentNullException>();

    /// <summary>A block of code points of one script.</summary>
    /// <param name="First">The first code point.</param>
    /// <param name="Last">The last code point.</param>
    /// <param name="Name">The script's name.</param>
    /// <param name="Kind">How the script is shaped.</param>
    private sealed record Block(int First, int Last, string Name, ShapingKind Kind);
}
