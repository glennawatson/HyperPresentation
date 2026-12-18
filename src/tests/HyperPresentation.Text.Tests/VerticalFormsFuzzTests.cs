// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives the vertical forms any glyph and code point, with a font that turns one glyph, a font with no table, and tables of any bytes.</summary>
public sealed class VerticalFormsFuzzTests
{
    /// <summary>A table whose vertical feature moves glyph 5 to glyph 6.</summary>
    private const string TurnsFive = "i:65536 { 1 hex:44464C54 { { 0 65535 1 0 } 0 } } { 1 hex:76657274 { 0 1 0 } } { 1 { 1 0 1 { 1 cov:5 1 } } }";

    /// <summary>The glyph the table turns.</summary>
    private const int Upright = 5;

    /// <summary>The glyph the table turns it into.</summary>
    private const int Turned = 6;

    /// <summary>Verifies the one glyph the table turns is turned for any code point, and every other glyph is left alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyGlyphAndCodePoint_IsTurnedOnlyIfTheTableTurnsIt()
    {
        var cases = new CaseCount();
        var forms = new VerticalForms(TableAssembler.Assemble(TurnsFive), ReadOnlyMemory<byte>.Empty);
        Gen.Select(Gen.Frequency((FuzzCounts.Common, Gen.Int[0, Turned + 1]), (FuzzCounts.Rare, Gen.Int[0, OtTables.MostGlyph])), EnumValues.CodePoints).Sample(
            (glyph, codePoint) =>
            {
                _ = cases.Add();
                var result = forms.Substitute(glyph, codePoint);
                var turns = glyph == Upright && AppliesVerticalForms(UnicodeScripts.Of(codePoint).Kind);
                return forms.IsPresent && (turns ? result == Turned : result == glyph || (glyph == Upright && result == Turned));
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies the glyph is turned for every code point whose script is shaped by the default or the universal shaper, and is never turned into anything but the table's glyph.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task TheTurnedGlyph_IsOnlyEverTheTablesGlyph()
    {
        var cases = new CaseCount();
        var forms = new VerticalForms(TableAssembler.Assemble(TurnsFive), ReadOnlyMemory<byte>.Empty);
        EnumValues.CodePoints.Sample(
            codePoint =>
            {
                _ = cases.Add();
                var result = forms.Substitute(Upright, codePoint);
                return AppliesVerticalForms(UnicodeScripts.Of(codePoint).Kind) ? result == Turned : result is Upright or Turned;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a font with no substitution table is not present and leaves every glyph alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AFontWithNoTable_LeavesEveryGlyphAlone()
    {
        var cases = new CaseCount();
        var forms = new VerticalForms(ReadOnlyMemory<byte>.Empty, ReadOnlyMemory<byte>.Empty);
        Gen.Select(Gen.Int[0, OtTables.MostGlyph], EnumValues.CodePoints).Sample(
            (glyph, codePoint) =>
            {
                _ = cases.Add();
                return !forms.IsPresent && forms.Substitute(glyph, codePoint) == glyph;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Determines whether the plan of a script kind asks for the vertical feature; the Arabic, Indic, Khmer and Myanmar plans do not.</summary>
    /// <param name="kind">The kind of the script.</param>
    /// <returns><see langword="true"/> when the plan has the vertical feature.</returns>
    private static bool AppliesVerticalForms(ShapingKind kind) => kind is ShapingKind.Default or ShapingKind.Universal or ShapingKind.UniversalJoining;
}
