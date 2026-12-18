// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using CsCheck;
using HyperPresentation.Testing;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives the bundled script fonts any code point, any index and any text, and checks the answers against a plain table of the blocks.</summary>
public sealed class BundledScriptFontsFuzzTests
{
    /// <summary>The number of families.</summary>
    private const int FamilyCount = 19;

    /// <summary>The number of blocks.</summary>
    private const int BlockCount = 24;

    /// <summary>The most characters in a text.</summary>
    private const int MostCharacters = 6;

    /// <summary>The blocks: the first and last code point, and the family that owns it.</summary>
    private static readonly Block[] Blocks =
    [
        new(0x0530, 0x058F, 0), new(0x0900, 0x097F, 1), new(0x0980, 0x09FF, 2), new(0x0A00, 0x0A7F, 3), new(0x0A80, 0x0AFF, 4), new(0x0B00, 0x0B7F, 5),
        new(0x0B80, 0x0BFF, 6), new(0x0C00, 0x0C7F, 7), new(0x0C80, 0x0CFF, 8), new(0x0D00, 0x0D7F, 9), new(0x0D80, 0x0DFF, 10), new(0x0E00, 0x0E7F, 11),
        new(0x0E80, 0x0EFF, 12), new(0x0F00, 0x0FFF, 13), new(0x1000, 0x109F, 14), new(0x10A0, 0x10FF, 15), new(0x1200, 0x139F, 16), new(0x1780, 0x17FF, 17),
        new(0x1800, 0x18AF, 18), new(0x19E0, 0x19FF, 17), new(0x1C90, 0x1CBF, 15), new(0x2D00, 0x2D2F, 15), new(0x2D80, 0x2DDF, 16), new(0xA8E0, 0xA8FF, 1),
    ];

    /// <summary>The fonts, shared by the tests: opening one costs a decompression.</summary>
    private static readonly BundledScriptFonts Fonts = new();

    /// <summary>The generator of code points near the blocks, and anywhere.</summary>
    private static readonly Gen<int> NearBlocks = Gen.Frequency(
        (FuzzCounts.Common, Gen.Int[0, BlockCount - 1].Select(static pick => Blocks[pick].First)),
        (FuzzCounts.Common, Gen.Int[0, BlockCount - 1].Select(static pick => Blocks[pick].Last)),
        (FuzzCounts.Common, Gen.Int[0, BlockCount - 1].Select(static pick => Blocks[pick].First - 1)),
        (FuzzCounts.Common, Gen.Int[0, BlockCount - 1].Select(static pick => Blocks[pick].Last + 1)),
        (FuzzCounts.Common, FuzzNumbers.Number));

    /// <summary>Verifies the family that owns any code point is the one a plain scan of the blocks finds, and none for a code point outside every block.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyCodePoint_IsOwnedByTheBlockThatHoldsIt()
    {
        var cases = new CaseCount();
        NearBlocks.Sample(
            codePoint =>
            {
                _ = cases.Add();
                var block = Array.Find(Blocks, candidate => codePoint >= candidate.First && codePoint <= candidate.Last);
                return BundledScriptFonts.IndexOf(codePoint) == (block?.Owner ?? -1);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies every index has a family name, and an index outside them is refused with the documented exception by both the name lookup and the reader.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyIndex_HasAFamilyOrIsRefused()
    {
        var cases = new CaseCount();
        Gen.Select(Gen.Int[0, FamilyCount - 1], FuzzNumbers.Number).Sample(
            (inside, any) =>
            {
                _ = cases.Add();
                var outside = any is >= 0 and < FamilyCount ? FamilyCount + Math.Abs(any % FuzzValues.IndexLimit) : any;
                return BundledScriptFonts.FamilyOf(inside).StartsWith("Noto ", StringComparison.Ordinal)
                    && Refused(() => BundledScriptFonts.FamilyOf(outside)) && Refused(() => Fonts.Read(outside));
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a face opened for a code point is the face of its block with a glyph for it, and a code point with no block opens nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyCodePoint_OpensTheFaceOfItsBlockOrNothing()
    {
        var cases = new CaseCount();
        NearBlocks.Sample(
            codePoint =>
            {
                _ = cases.Add();
                var index = BundledScriptFonts.IndexOf(codePoint);
                var face = Fonts.Open(codePoint);
                return index < 0 ? face is null : face is null || (ReferenceEquals(face, Fonts.Read(index)) && face.GlyphOfCodePoint(codePoint) > 0);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a face opened for a text has a glyph for every character that is not a space or a control, and a text of only Latin-1 characters opens nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyText_OpensAFaceThatCoversItOrNothing()
    {
        var cases = new CaseCount();
        Gen.Select(NearBlocks.Array[0, MostCharacters], Gen.Int[0, byte.MaxValue].Array[0, MostCharacters]).Sample(
            (numbers, latin) =>
            {
                _ = cases.Add();
                var text = string.Concat(numbers.Where(EnumValues.IsScalar).Select(char.ConvertFromUtf32));
                var face = Fonts.OpenFor(text);
                var covers = face is null || text.EnumerateRunes().All(rune => Rune.IsWhiteSpace(rune) || Rune.IsControl(rune) || face.GlyphOfCodePoint(rune.Value) > 0);
                return covers && Fonts.OpenFor(string.Concat(latin.Select(static code => (char)code))) is null;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a missing text, and a missing file, are refused or give nothing as documented.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MissingInputs_AreRefusedOrGiveNothing()
    {
        using (Assert.Multiple())
        {
            await Assert.That(static () => Fonts.OpenFor(null!)).Throws<ArgumentNullException>();
            await Assert.That(BundledScriptFonts.OpenPacked(null)).IsNull();
        }
    }

    /// <summary>Calls something and reports whether it was refused with the exception for an argument outside its range.</summary>
    /// <param name="call">The call.</param>
    /// <returns><see langword="true"/> when it threw that exception.</returns>
    private static bool Refused(Action call)
    {
        try
        {
            call();
            return false;
        }
        catch (ArgumentOutOfRangeException)
        {
            return true;
        }
    }

    /// <summary>A block of code points and the family that owns it.</summary>
    /// <param name="First">The first code point.</param>
    /// <param name="Last">The last code point.</param>
    /// <param name="Owner">The family.</param>
    private sealed record Block(int First, int Last, int Owner);
}
