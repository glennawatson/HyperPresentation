// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Builds plans for any script, language, direction and feature settings over a font with one substitution table, and checks the plans hold only lookups the table has.</summary>
public sealed class PlanBuilderFuzzTests
{
    /// <summary>A table whose vertical feature moves glyph 5 to glyph 6, and whose default script lists it.</summary>
    private const string TurnsFive = "i:65536 { 1 hex:44464C54 { { 0 65535 1 0 } 0 } } { 1 hex:76657274 { 0 1 0 } } { 1 { 1 0 1 { 1 cov:5 1 } } }";

    /// <summary>The number of lookups in that table.</summary>
    private const int LookupCount = 1;

    /// <summary>The most feature settings.</summary>
    private const int MostFeatures = 4;

    /// <summary>The generator of feature settings.</summary>
    private static readonly Gen<FontFeature[]> Settings = Gen.Select(FuzzNumbers.Word, Gen.Bool, static (tag, on) => on ? FontFeature.On(tag) : FontFeature.Off(tag)).Array[0, MostFeatures];

    /// <summary>Pins what the plan does today for a vertical run of Arabic, Indic, Khmer and Myanmar text: no vertical lookup is planned, though the font has one and a Latin run gets it.</summary>
    /// <param name="codePoint">A character of the script.</param>
    /// <param name="kind">The shaping model its script uses.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0x0627, ShapingKind.Arabic)]
    [Arguments(0x0915, ShapingKind.Indic)]
    [Arguments(0x1780, ShapingKind.Khmer)]
    [Arguments(0x1000, ShapingKind.Myanmar)]
    public async Task AVerticalRunOfAScriptWithItsOwnShaper_PlansNoVerticalLookup_PinsCurrentBehaviour(int codePoint, ShapingKind kind)
    {
        var layout = new OtFontLayout(TableAssembler.Assemble(TurnsFive), ReadOnlyMemory<byte>.Empty);
        var script = UnicodeScripts.Of(codePoint);
        var own = layout.PlanFor(script, 0, false, true, null);
        var latin = layout.PlanFor(UnicodeScripts.Of('a'), 0, false, true, null);
        using (Assert.Multiple())
        {
            await Assert.That(script.Kind).IsEqualTo(kind);
            await Assert.That(Array.TrueForAll(own.Substitution, static stage => stage.Length == 0)).IsTrue();
            await Assert.That(Array.Exists(latin.Substitution, static stage => stage.Length > 0)).IsTrue();
        }
    }

    /// <summary>Verifies the plan of any script and settings holds only lookups the table has, has no positioning stage for vertical runs, and does not kern from the old table.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyScriptAndSettings_BuildAPlanOfRealLookups()
    {
        var cases = new CaseCount();
        var layout = new OtFontLayout(TableAssembler.Assemble(TurnsFive), ReadOnlyMemory<byte>.Empty);
        Gen.Select(EnumValues.CodePoints, Gen.Bool, Gen.Bool, Settings, Gen.Bool).Sample(
            (codePoint, rightToLeft, vertical, features, useSettings) =>
            {
                _ = cases.Add();
                var plan = PlanBuilder.Build(layout, UnicodeScripts.Of(codePoint), 0, rightToLeft, vertical, useSettings ? features : null);
                var real = Array.TrueForAll(plan.Substitution, static stage => Array.TrueForAll(stage, static entry => entry.Lookup is >= 0 and < LookupCount));
                return plan.Substitution.Length > 0 && real && (!vertical || (plan.Positioning.Length == 0 && !plan.UsesLegacyKerning));
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies the vertical feature is in the plan of a vertical run of a script shaped by the default or universal shaper, and never in the plan of a horizontal run.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task TheVerticalFeature_IsInVerticalPlansOnly()
    {
        var cases = new CaseCount();
        var layout = new OtFontLayout(TableAssembler.Assemble(TurnsFive), ReadOnlyMemory<byte>.Empty);
        Gen.Select(EnumValues.CodePoints, Gen.Bool).Sample(
            (codePoint, rightToLeft) =>
            {
                _ = cases.Add();
                var script = UnicodeScripts.Of(codePoint);
                var horizontal = PlanBuilder.Build(layout, script, 0, rightToLeft, false, null);
                var vertical = PlanBuilder.Build(layout, script, 0, rightToLeft, true, null);
                var applies = script.Kind is ShapingKind.Default or ShapingKind.Universal or ShapingKind.UniversalJoining;
                return Array.TrueForAll(horizontal.Substitution, static stage => stage.Length == 0) && (!applies || Array.Exists(vertical.Substitution, static stage => stage.Length > 0));
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }
}
