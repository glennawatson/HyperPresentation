// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Text.Fonts;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Checks that hand-assembled GSUB lookups rewrite glyph runs the way the OpenType specification says.</summary>
public sealed class GsubLookupsTests
{
    /// <summary>The most glyphs a ligature or multiple substitution may keep or produce.</summary>
    private const int MaxKept = 64;

    /// <summary>The glyphs a short run may grow to.</summary>
    private const int MostGrownGlyphs = 16_384;

    /// <summary>Calls enough that nesting them would take years without a limit.</summary>
    private const int ManyCalls = 200;

    /// <summary>The glyph definitions for the flag tests: glyph 9 is a mark and 5 a base.</summary>
    private const string BaseAndMark = "1 0 cdr:5-5=1,9-9=3,11-11=2 ~ ~ ~";

    /// <summary>The glyph definitions for the mark attachment type tests: glyphs 9 and 13 are marks of types 1 and 2.</summary>
    private const string TwoMarkTypes = "1 0 cdr:9-9=3,13-13=3 ~ ~ cdr:9-9=1,13-13=2";

    /// <summary>The glyph definitions for the mark set tests: glyphs 9 and 13 are marks, and set 0 holds only glyph 9.</summary>
    private const string MarkSets = "1 2 cdr:9-9=3,13-13=3 ~ ~ ~ { 1 2 [ 1 1 9 ] [ 1 1 13 ] }";

    /// <summary>The same glyph definitions, with no mark sets.</summary>
    private const string MarksWithoutSets = "1 0 cdr:9-9=3,13-13=3 ~ ~ ~";

    /// <summary>Verifies the substitution lookup types.</summary>
    /// <param name="lookups">The lookups separated by semicolons.</param>
    /// <param name="glyphs">The glyphs to run.</param>
    /// <param name="lookup">The lookup to run.</param>
    /// <param name="value">The feature value.</param>
    /// <param name="expected">The glyphs afterwards.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("1 0 1 { 1 cov:5,6 3 }", "5 9 6", 0, 1, "8 9 9")]
    [Arguments("1 0 1 { 1 cov:5 -10 }", "5", 0, 1, "65531")]
    [Arguments("1 0 1 { 2 cov:5,6 2 50 60 }", "5 6 7", 0, 1, "50 60 7")]
    [Arguments("1 0 1 { 2 cov:5,6,7 2 50 60 }", "7", 0, 1, "7")]
    [Arguments("1 0 1 { 2 covr:5-7 3 50 60 70 }", "7", 0, 1, "70")]
    [Arguments("2 0 1 { 1 cov:5 1 { 2 20 21 } }", "4 5 6", 0, 1, "4 20 21 6")]
    [Arguments("2 0 1 { 1 cov:5 1 ~ }", "5", 0, 1, "5")]
    [Arguments("2 0 1 { 1 cov:5,6 1 { 1 20 } }", "6", 0, 1, "6")]
    [Arguments("2 0 1 { 1 cov:5 1 { 0 } }", "4 5 6", 0, 1, "4 6")]
    [Arguments("3 0 1 { 1 cov:5 1 { 3 30 31 32 } }", "5", 0, 1, "30")]
    [Arguments("3 0 1 { 1 cov:5 1 { 3 30 31 32 } }", "5", 0, 3, "32")]
    [Arguments("3 0 1 { 1 cov:5 1 { 3 30 31 32 } }", "5", 0, 4, "5")]
    [Arguments("3 0 1 { 1 cov:5 1 { 3 30 31 32 } }", "6", 0, 1, "6")]
    [Arguments("4 0 1 { 1 cov:5 1 { 1 { 100 2 6 } } }", "5 6 7", 0, 1, "100 7")]
    [Arguments("4 0 1 { 1 cov:5 1 { 2 { 200 3 6 8 } { 100 2 6 } } }", "5 6 7", 0, 1, "100 7")]
    [Arguments("4 0 1 { 1 cov:5 1 { 1 { 100 3 6 7 } } }", "5 6 7 8", 0, 1, "100 8")]
    [Arguments("4 0 1 { 1 cov:5 1 { 1 { 100 0 } } }", "5 6", 0, 1, "5 6")]
    [Arguments("4 0 1 { 1 cov:5 1 { 1 { 100 2 6 } } }", "5", 0, 1, "5")]
    [Arguments("4 0 1 { 1 cov:5 1 { 1 { 100 2 6 } } }", "5 7", 0, 1, "5 7")]
    [Arguments("4 0 1 { 1 cov:5 1 ~ }", "5 6", 0, 1, "5 6")]
    [Arguments("1 0 1 { 1 cov:6 3 } ; 5 0 1 { 1 cov:5 1 { 1 { 2 1 6 0 0 } } }", "5 6", 1, 1, "5 6")]
    [Arguments("1 0 1 { 1 cov:5 3 } ; 5 0 1 { 1 cov:5 1 { 1 { 2 1 6 0 0 } } }", "5 6", 1, 1, "8 6")]
    [Arguments("1 0 1 { 1 cov:5 3 } ; 5 0 1 { 1 cov:5 1 { 1 { 2 1 6 0 0 } } }", "5 7", 1, 1, "5 7")]
    [Arguments("1 0 1 { 1 cov:5 3 } ; 5 0 1 { 2 cov:5 cdr:5-6=1 2 ~ { 1 { 2 1 1 0 0 } } }", "5 6", 1, 1, "8 6")]
    [Arguments("1 0 1 { 1 cov:5 3 } ; 5 0 1 { 2 cov:5 cdr:5-6=1 2 ~ { 1 { 2 1 1 0 0 } } }", "5 7", 1, 1, "5 7")]
    [Arguments("1 0 1 { 1 cov:5 3 } ; 5 0 1 { 2 cov:5 cdr:5-6=1 1 ~ }", "5 6", 1, 1, "5 6")]
    [Arguments("1 0 1 { 1 cov:5 3 } ; 5 0 1 { 3 2 1 cov:5 cov:6 0 0 }", "5 6", 1, 1, "8 6")]
    [Arguments("1 0 1 { 1 cov:5 3 } ; 5 0 1 { 3 2 1 cov:5 cov:6 0 0 }", "5 7", 1, 1, "5 7")]
    [Arguments("2 0 1 { 1 cov:5 1 { 2 20 21 } } ; 5 0 1 { 3 2 1 cov:5 cov:6 0 0 }", "5 6 7", 1, 1, "20 21 6 7")]
    [Arguments("1 0 1 { 1 cov:5 3 } ; 5 0 1 { 3 1 2 cov:5 3 0 0 99 }", "5", 1, 1, "5")]
    [Arguments("5 0 1 { 3 1 1 cov:5 0 0 }", "5", 0, 1, "5")]
    [Arguments("5 0 1 { 9 }", "5", 0, 1, "5")]
    [Arguments("6 0 1 { 9 }", "5", 0, 1, "5")]
    [Arguments("1 0 1 { 1 cov:6 3 } ; 6 0 1 { 1 cov:6 1 { 1 { 1 5 1 1 7 1 0 0 } } }", "5 6 7", 1, 1, "5 9 7")]
    [Arguments("1 0 1 { 1 cov:6 3 } ; 6 0 1 { 1 cov:6 1 { 1 { 1 5 1 1 7 1 0 0 } } }", "4 6 7", 1, 1, "4 6 7")]
    [Arguments("1 0 1 { 1 cov:6 3 } ; 6 0 1 { 1 cov:6 1 { 1 { 1 5 1 1 7 1 0 0 } } }", "5 6 8", 1, 1, "5 6 8")]
    [Arguments("1 0 1 { 1 cov:6 3 } ; 6 0 1 { 1 cov:6 1 ~ }", "5 6 7", 1, 1, "5 6 7")]
    [Arguments("1 0 1 { 1 cov:6 3 } ; 6 0 1 { 2 cov:6 cdr:5-5=1 cdr:6-6=1 cdr:7-7=1 2 ~ { 1 { 1 1 1 1 1 1 0 0 } } }", "5 6 7", 1, 1, "5 9 7")]
    [Arguments("1 0 1 { 1 cov:6 3 } ; 6 0 1 { 2 cov:6 cdr:5-5=1 cdr:6-6=1 cdr:7-7=1 2 ~ { 1 { 1 1 1 1 1 1 0 0 } } }", "4 6 7", 1, 1, "4 6 7")]
    [Arguments("1 0 1 { 1 cov:6 3 } ; 6 0 1 { 2 cov:6 cdr:5-5=1 cdr:6-6=1 cdr:7-7=1 2 ~ ~ }", "5 6 7", 1, 1, "5 6 7")]
    [Arguments("1 0 1 { 1 cov:6 3 } ; 6 0 1 { 3 1 cov:5 1 cov:6 1 cov:7 1 0 0 }", "5 6 7", 1, 1, "5 9 7")]
    [Arguments("1 0 1 { 1 cov:6 3 } ; 6 0 1 { 3 1 cov:5 1 cov:6 1 cov:7 1 0 0 }", "5 6 4", 1, 1, "5 6 4")]
    [Arguments("1 0 1 { 1 cov:6 3 } ; 6 0 1 { 3 1 cov:5 1 cov:8 1 cov:7 1 0 0 }", "5 6 7", 1, 1, "5 6 7")]
    [Arguments("8 0 1 { 1 cov:6 1 cov:5 1 cov:7 1 90 }", "5 6 7", 0, 1, "5 90 7")]
    [Arguments("8 0 1 { 1 cov:6 1 cov:5 1 cov:7 1 90 }", "5 6 8", 0, 1, "5 6 8")]
    [Arguments("8 0 1 { 1 cov:6 1 cov:5 1 cov:7 1 90 }", "4 6 7", 0, 1, "4 6 7")]
    [Arguments("8 0 1 { 1 cov:6,8 1 cov:5 1 cov:7 1 90 }", "5 8 7", 0, 1, "5 8 7")]
    [Arguments("8 0 1 { 1 cov:6 1 cov:5 1 cov:7 1 90 }", "9", 0, 1, "9")]
    [Arguments("7 0 1 { 1 1 [ 1 cov:5 3 ] }", "5", 0, 1, "8")]
    [Arguments("12 0 1 { 1 }", "5", 0, 1, "5")]
    [Arguments("1 0 1 { 1 cov:5 3 }", "5", 7, 1, "5")]
    [Arguments("1 0 1 { 1 cov:5 3 } ; 5 0 1 { 1 cov:5 1 { 2 ~ { 2 1 6 0 0 } } }", "5 6", 1, 1, "8 6")]
    [Arguments("1 0 1 { 1 cov:5 3 } ; 5 0 1 { 1 cov:5 1 { 1 { 0 1 0 0 } } }", "5 6", 1, 1, "5 6")]
    [Arguments("1 0 1 { 1 cov:5 3 } ; 5 0 1 { 1 cov:5 1 { 1 { 65535 0 } } }", "5 6", 1, 1, "5 6")]
    [Arguments("1 0 1 { 1 cov:6 3 } ; 6 0 1 { 1 cov:6 1 { 2 ~ { 1 5 1 1 7 1 0 0 } } }", "5 6 7", 1, 1, "5 9 7")]
    [Arguments("1 0 1 { 1 cov:6 3 } ; 6 0 1 { 2 cov:6 cdr:5-5=1 cdr:6-6=5 cdr:7-7=1 2 ~ { 1 { 1 1 1 1 1 1 0 0 } } }", "5 6 7", 1, 1, "5 6 7")]
    public async Task Lookups_RewriteTheRun(string lookups, string glyphs, int lookup, int value, string expected) =>
        await Assert.That(LayoutHarness.SubstituteOne(LayoutHarness.Table(lookups.Split(';', StringSplitOptions.TrimEntries)), glyphs, lookup, value)).IsEqualTo(expected);

    /// <summary>Verifies that a lookup of a feature that no glyph is in changes nothing, whether it runs forward or in reverse.</summary>
    /// <param name="lookup">The lookup as table text.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("1 0 1 { 1 cov:9 3 }")]
    [Arguments("8 0 1 { 1 cov:9 0 0 1 20 }")]
    public async Task Lookups_OutsideTheFeature_LeaveTheGlyph(string lookup) =>
        await Assert.That(LayoutHarness.SubstituteOne(LayoutHarness.Table(lookup), "9", 0, 1, ShapeMasks.Isolated)).IsEqualTo("9");

    /// <summary>Verifies that every lookup of a table runs in order.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Substitute_RunsEveryLookupInOrder()
    {
        var table = LayoutHarness.Table("1 0 1 { 1 cov:5 3 }", "1 0 1 { 1 cov:8 4 }");

        await Assert.That(LayoutHarness.Substitute(table, "5 5")).IsEqualTo("12 12");
    }

    /// <summary>Verifies that a rule which keeps applying to the glyphs it makes stops once the run has grown far enough.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Substitute_ARuleThatFeedsItself_StopsGrowing()
    {
        var table = LayoutHarness.Table("5 0 1 { 1 cov:5 1 { 1 { 1 1 0 1 } } }", "2 0 1 { 1 cov:5 1 { 2 5 5 } }");

        var grown = LayoutHarness.SubstituteOne(table, "5", 0, 1);

        await Assert.That(grown.Split(' ').Length).IsEqualTo(MostGrownGlyphs);
    }

    /// <summary>Verifies that rules which call each other many times over are given up on.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Substitute_RulesThatCallThemselvesManyTimes_Finish()
    {
        var calls = string.Join(' ', Enumerable.Repeat("0 0", ManyCalls));
        var table = LayoutHarness.Table($"5 0 1 {{ 1 cov:5 1 {{ 1 {{ 1 {ManyCalls} {calls} }} }} }}");

        await Assert.That(LayoutHarness.SubstituteOne(table, "5 5", 0, 1)).IsEqualTo("5 5");
    }

    /// <summary>Verifies that a rule claiming far more records than the table holds, each calling it again, is given up on.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Substitute_ARuleClaimingTensOfThousandsOfRecords_Finishes()
    {
        var table = LayoutHarness.Table($"5 0 1 {{ 3 1 {ushort.MaxValue} cov:5 0 0 }}");

        await Assert.That(LayoutHarness.Substitute(table, "5 5 5")).IsEqualTo("5 5 5");
    }

    /// <summary>Verifies how the lookup flags and mark filtering skip glyphs.</summary>
    /// <param name="gdef">The glyph definitions as table text.</param>
    /// <param name="lookup">The lookup as table text.</param>
    /// <param name="glyphs">The glyphs to run.</param>
    /// <param name="expected">The glyphs afterwards.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(BaseAndMark, "1 8 1 { 1 cov:5,9 3 }", "5 9", "8 9")]
    [Arguments(BaseAndMark, "1 2 1 { 1 cov:5,9 3 }", "5 9", "5 12")]
    [Arguments(BaseAndMark, "1 4 1 { 1 cov:5,11 3 }", "5 11", "8 11")]
    [Arguments(BaseAndMark, "1 0 1 { 1 cov:5,11 3 }", "5 11", "8 14")]
    [Arguments(TwoMarkTypes, "1 256 1 { 1 cov:9,13 3 }", "9 13", "12 13")]
    [Arguments(TwoMarkTypes, "1 512 1 { 1 cov:9,13 3 }", "9 13", "9 16")]
    [Arguments(MarkSets, "1 16 1 { 1 cov:9,13 3 } 0", "9 13", "12 13")]
    [Arguments(MarkSets, "1 16 1 { 1 cov:9,13 3 } 1", "9 13", "9 16")]
    [Arguments(MarkSets, "1 16 1 { 1 cov:9,13 3 } 5", "9 13", "9 13")]
    [Arguments(MarksWithoutSets, "1 16 1 { 1 cov:9,13 3 } 0", "9 13", "9 13")]
    [Arguments(BaseAndMark, "4 8 1 { 1 cov:5 1 { 1 { 100 2 6 } } }", "5 9 6", "100 9")]
    [Arguments(BaseAndMark, "4 0 1 { 1 cov:5 1 { 1 { 100 2 6 } } }", "5 9 6", "5 9 6")]
    [Arguments(BaseAndMark, "1 8 1 { 1 cov:9 3 } ; 5 0 1 { 1 cov:9 1 { 1 { 1 1 0 0 } } }", "9", "9")]
    [Arguments(BaseAndMark, "8 8 1 { 1 cov:9 0 0 1 20 }", "9", "9")]
    public async Task Flags_SkipGlyphs(string gdef, string lookup, string glyphs, string expected) =>
        await Assert.That(LayoutHarness.Substitute(LayoutHarness.Table(lookup.Split(';', StringSplitOptions.TrimEntries)), LayoutHarness.Gdef(gdef), glyphs)).IsEqualTo(expected);

    /// <summary>Verifies that a backtrack sequence is matched against the glyphs before the input that the lookup does not ignore, and fails when every earlier glyph is ignored.</summary>
    /// <param name="glyphs">The glyphs to run.</param>
    /// <param name="expected">The glyphs afterwards.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("5 9 6 7", "5 9 9 7")]
    [Arguments("9 6 7", "9 6 7")]
    [Arguments("6 7", "6 7")]
    public async Task Backtrack_SkipsIgnoredGlyphs(string glyphs, string expected)
    {
        var table = LayoutHarness.Table("1 0 1 { 1 cov:6 3 }", "6 8 1 { 3 1 cov:5 1 cov:6 1 cov:7 1 0 0 }");

        await Assert.That(LayoutHarness.SubstituteOne(table, LayoutHarness.Gdef(BaseAndMark), glyphs, 1)).IsEqualTo(expected);
    }

    /// <summary>Verifies that a ligature that would have to keep more skipped glyphs than the lookup allows is not formed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Ligature_WithTooManySkippedGlyphs_IsNotFormed()
    {
        var marks = string.Join(' ', Enumerable.Repeat("9", MaxKept + 1));
        var table = LayoutHarness.Table("4 8 1 { 1 cov:5 1 { 1 { 100 2 6 } } }");

        await Assert.That(LayoutHarness.Substitute(table, LayoutHarness.Gdef(BaseAndMark), $"5 {marks} 6")).IsEqualTo($"5 {marks} 6");
    }

    /// <summary>Verifies that a multiple substitution of more glyphs than the lookup allows is not made.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Multiple_WithTooLongASequence_IsNotMade()
    {
        var sequence = string.Join(' ', Enumerable.Repeat("1", MaxKept + 1));
        var table = LayoutHarness.Table($"2 0 1 {{ 1 cov:5 1 {{ {MaxKept + 1} {sequence} }} }}");

        await Assert.That(LayoutHarness.Substitute(table, "5")).IsEqualTo("5");
    }

    /// <summary>Verifies that the ligature counter refuses to wrap.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NextLigatureId_AtTheLimit_Throws()
    {
        var identifiers = int.MaxValue;

        await Assert.That(() => GsubLookups.NextLigatureId(ref identifiers)).Throws<FontFormatException>();
    }
}
