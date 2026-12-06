// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Checks that scripts, language systems and features of a layout table are found, and that a plan collects the lookups of the features it asks for.</summary>
public sealed class ScriptListTests
{
    /// <summary>The Turkish language tag.</summary>
    private const string Turkish = "TRK ";

    /// <summary>The first lookup: glyph 5 becomes glyph 6.</summary>
    private const string FirstLookup = "1 0 1 { 1 cov:5 1 }";

    /// <summary>The second lookup: glyph 6 becomes glyph 7.</summary>
    private const string SecondLookup = "1 0 1 { 1 cov:6 1 }";

    /// <summary>A Latin script with a default language system and one for Turkish, a Cyrillic script with no language system, and a Greek script whose indexes are out of range.</summary>
    private const string Scripts =
        "3 hex:6C61746E { { 0 65535 1 1 } 1 hex:54524B20 { 0 0 2 1 3 } } hex:6379726C { ~ 0 } hex:6772656B { { 0 9 1 9 } 0 }";

    /// <summary>The features: a required one, ligatures, kerning with no lookups and composition.</summary>
    private const string Features = "4 hex:72717264 { 0 1 0 } hex:6C696761 { 0 2 0 1 } hex:6B65726E { 0 0 } hex:63636D70 { 0 1 1 }";

    /// <summary>A table with every part.</summary>
    private const string Full =$"1 0 {{ {Scripts} }} {{ {Features} }} {{ 2 {{ {FirstLookup} }} {{ {SecondLookup} }} }}";

    /// <summary>A table with only a Cyrillic script, so it has no fallback script for text in any other script.</summary>
    private const string CyrillicOnly =$"1 0 {{ 1 hex:6379726C {{ {{ 0 65535 0 }} 0 }} }} {{ 0 }} {{ 1 {{ {FirstLookup} }} }}";

    /// <summary>Gets the three tables the tests use.</summary>
    private static OtLayoutTable FullTable => new(TableAssembler.Assemble(Full));

    /// <summary>Verifies the lookups of a table: how many there are, and that a missing entry gives no offset.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Lookups_AreCountedAndLocated()
    {
        var empty = new OtLayoutTable(ReadOnlyMemory<byte>.Empty);
        var nullEntry = new OtLayoutTable(TableAssembler.Assemble("1 0 ~ ~ { 1 ~ }"));

        await Assert.That(empty.LookupCount).IsEqualTo(0);
        await Assert.That(empty.IsPresent).IsFalse();
        await Assert.That(nullEntry.LookupOffset(0)).IsEqualTo(-1);
        await Assert.That(FullTable.LookupOffset(0)).IsGreaterThan(0);
        await Assert.That(FullTable.LookupOffset(FullTable.LookupCount)).IsEqualTo(-1);
        await Assert.That(FullTable.LookupOffset(-1)).IsEqualTo(-1);
    }

    /// <summary>Verifies how scripts and language systems are found, and the default used when a script has no language system for a language.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LangSys_IsFoundByScriptAndLanguage()
    {
        var table = FullTable;
        var noScripts = LayoutHarness.Table(FirstLookup);

        await Assert.That(table.TryFindScript(OtTag.Of("latn"), out var latin)).IsTrue();
        await Assert.That(table.TryFindScript(OtTag.Of("arab"), out _)).IsFalse();
        await Assert.That(noScripts.TryFindScript(OtTag.Of("latn"), out _)).IsFalse();
        await Assert.That(table.FindLangSys(latin, 0)).IsGreaterThan(0);
        await Assert.That(table.FindLangSys(latin, OtTag.Of(Turkish))).IsNotEqualTo(table.FindLangSys(latin, 0));
        await Assert.That(table.FindLangSys(latin, OtTag.Of("ROM "))).IsEqualTo(table.FindLangSys(latin, 0));
        await Assert.That(table.TryFindScript(OtTag.Of("cyrl"), out var cyrillic)).IsTrue();
        await Assert.That(table.FindLangSys(cyrillic, 0)).IsEqualTo(-1);
    }

    /// <summary>Verifies the required feature and the features of a language system, including indexes that are out of range.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Features_AreFoundByTag()
    {
        var table = FullTable;
        _ = table.TryFindScript(OtTag.Of("latn"), out var latin);
        _ = table.TryFindScript(OtTag.Of("grek"), out var greek);
        var normal = table.FindLangSys(latin, 0);
        var turkish = table.FindLangSys(latin, OtTag.Of(Turkish));
        var outOfRange = table.FindLangSys(greek, 0);
        var found = new List<int>();

        table.FindFeatures(normal, OtTags.Liga, found);
        table.FindFeatures(outOfRange, OtTags.Liga, found);
        table.FindFeatures(turkish, OtTags.Kern, found);

        await Assert.That(found.Count).IsEqualTo(1);
        await Assert.That(table.RequiredFeature(normal)).IsEqualTo(-1);
        await Assert.That(table.RequiredFeature(turkish)).IsGreaterThan(0);
        await Assert.That(table.RequiredFeature(outOfRange)).IsEqualTo(-1);
        await Assert.That(LayoutHarness.Table(FirstLookup).RequiredFeature(0)).IsEqualTo(-1);
    }

    /// <summary>Verifies the lookups a plan collects: the required feature in the first stage only, features merged when they share a lookup, and fallbacks for missing scripts.</summary>
    /// <param name="script">The script tag.</param>
    /// <param name="language">The language tag, or empty for none.</param>
    /// <param name="lookups">The lookups of each stage, separated by semicolons.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("latn", "", "0 1;")]
    [Arguments("latn", Turkish, "0 1;1")]
    [Arguments("arab", "", "0 1;")]
    [Arguments("cyrl", "", "0 1;")]
    [Arguments("grek", "", ";")]
    public async Task Compile_CollectsTheLookups(string script, string language, string lookups)
    {
        var plan = PlanCompiler.Compile(FullTable, [OtTag.Of(script)], language.Length == 0 ? 0 : OtTag.Of(language), Stages());

        await Assert.That(string.Join(';', plan.Select(static stage => string.Join(' ', stage.Select(static entry => entry.Lookup))))).IsEqualTo(lookups);
    }

    /// <summary>Verifies that a table without the script or any fallback script, and a missing table, give empty stages.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Compile_WithoutAFallbackOrATable_IsEmpty()
    {
        var cyrillic = new OtLayoutTable(TableAssembler.Assemble(CyrillicOnly));
        var none = new OtLayoutTable(ReadOnlyMemory<byte>.Empty);

        await Assert.That(PlanCompiler.Compile(cyrillic, [OtTag.Of("arab")], 0, Stages()).All(static stage => stage.Length == 0)).IsTrue();
        await Assert.That(PlanCompiler.Compile(none, [OtTags.Latin], 0, Stages()).All(static stage => stage.Length == 0)).IsTrue();
    }

    /// <summary>Verifies that a default script is used when the font has one and the script asked for is missing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Compile_FallsBackToTheDefaultScript()
    {
        var table = new OtLayoutTable(TableAssembler.Assemble($"1 0 {{ 1 hex:44464C54 {{ {{ 0 65535 1 0 }} 0 }} }} {{ 1 hex:6C696761 {{ 0 1 0 }} }} {{ 1 {{ {FirstLookup} }} }}"));

        var plan = PlanCompiler.Compile(table, [OtTag.Of("arab")], 0, [[FeatureRequest.Everywhere(OtTags.Liga)]]);

        await Assert.That(plan[0].Length).IsEqualTo(1);
    }

    /// <summary>Makes the stages the plan tests ask for: ligatures, then composition.</summary>
    /// <returns>The stages.</returns>
    private static FeatureRequest[][] Stages() => [[FeatureRequest.Everywhere(OtTags.Liga)], [FeatureRequest.Everywhere(OtTags.Ccmp)]];
}
