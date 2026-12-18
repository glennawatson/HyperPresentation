// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Builds font layouts from fonts and from tables and asks them for plans, with any script, language, direction and settings.</summary>
public sealed class OtFontLayoutFuzzTests
{
    /// <summary>A table whose vertical feature moves glyph 5 to glyph 6, and whose default script lists it.</summary>
    private const string TurnsFive = "i:65536 { 1 hex:44464C54 { { 0 65535 1 0 } 0 } } { 1 hex:76657274 { 0 1 0 } } { 1 { 1 0 1 { 1 cov:5 1 } } }";

    /// <summary>Verifies a layout asked twice for the same plan gives the very same plan, and a layout of a font with no layout tables has none of them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyPlanRequest_IsAnsweredWithTheSamePlanEachTime()
    {
        var cases = new CaseCount();
        var layout = new OtFontLayout(TableAssembler.Assemble(TurnsFive), ReadOnlyMemory<byte>.Empty);
        Gen.Select(EnumValues.CodePoints, FuzzNumbers.Mask, Gen.Bool, Gen.Bool).Sample(
            (codePoint, language, rightToLeft, vertical) =>
            {
                _ = cases.Add();
                var script = UnicodeScripts.Of(codePoint);
                var plan = layout.PlanFor(script, language, rightToLeft, vertical, null);
                return ReferenceEquals(plan, layout.PlanFor(script, language, rightToLeft, vertical, null)) && ReferenceEquals(plan, layout.PlanFor(script, language, rightToLeft, vertical, []));
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies the layout of a font with no layout tables has no substitution, no positioning, no glyph classes and no old kerning, whatever characters the font maps.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AFontWithoutLayoutTables_HasNoLayout()
    {
        var cases = new CaseCount();
        EnumValues.CodePoints.Array[1, 4].Sample(
            mapped =>
            {
                _ = cases.Add();
                var layout = new OtFontLayout(new(TestFonts.Open(SfntBuilder.Build(TestFonts.CharacterTables(mapped)))));
                return !layout.Substitution.IsPresent && !layout.Positioning.IsPresent && !layout.Definitions.HasGlyphClasses && layout.LegacyKerning.IsEmpty;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a layout made from tables holds the tables it was given, and has no positioning.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task ALayoutFromTables_HoldsThem()
    {
        var cases = new CaseCount();
        Gen.Byte.Array[0, FuzzValues.ListLength].Sample(
            definitions =>
            {
                _ = cases.Add();
                var layout = new OtFontLayout(TableAssembler.Assemble(TurnsFive), definitions);
                return layout.Substitution.IsPresent && layout.Substitution.LookupCount == 1 && !layout.Positioning.IsPresent && layout.Definitions.Data.Span.SequenceEqual(definitions);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }
}
