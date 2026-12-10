// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Text.Tests;

/// <summary>Checks that hand-assembled GPOS lookups place glyph runs the way the OpenType specification says.</summary>
public sealed class GposLookupsTests
{
    /// <summary>Glyph definitions: glyph 5 is a base, 9 and 13 are marks and 11 is a ligature.</summary>
    private const string Marks = "1 0 cdr:5-5=1,9-9=3,11-11=2,13-13=3 ~ ~ ~";

    /// <summary>Verifies the single, pair and cursive positioning lookups.</summary>
    /// <param name="lookups">The lookups separated by semicolons.</param>
    /// <param name="glyphs">The glyphs to run.</param>
    /// <param name="rightToLeft">Whether the run reads right to left.</param>
    /// <param name="lookup">The lookup to run, or -1 for all.</param>
    /// <param name="expected">The advance, x offset and y offset of each glyph.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("1 0 1 { 1 cov:5 7 10 20 30 }", "5 6", false, -1, "30,10,20|0,0,0")]
    [Arguments("1 0 1 { 2 cov:5,6 7 2 10 20 30 11 21 31 }", "6", false, -1, "31,11,21")]
    [Arguments("1 0 1 { 1 cov:5 28 30 7 0 }", "5", false, -1, "30,0,0")]
    [Arguments("1 0 1 { 2 cov:5,6 28 2 30 7 0 31 8 0 }", "6", false, -1, "31,0,0")]
    [Arguments("1 0 1 { 1 cov:5 7 10 20 30 }", "6", false, -1, "0,0,0")]
    [Arguments("2 0 1 { 1 cov:5 4 0 1 { 1 6 -20 } }", "5 6", false, -1, "-20,0,0|0,0,0")]
    [Arguments("2 0 1 { 1 cov:5 4 0 1 { 3 3 -1 6 -20 9 -3 } }", "5 3", false, -1, "-1,0,0|0,0,0")]
    [Arguments("2 0 1 { 1 cov:5 4 0 1 { 3 3 -1 6 -20 9 -3 } }", "5 6", false, -1, "-20,0,0|0,0,0")]
    [Arguments("2 0 1 { 1 cov:5 4 0 1 { 3 3 -1 6 -20 9 -3 } }", "5 9", false, -1, "-3,0,0|0,0,0")]
    [Arguments("2 0 1 { 1 cov:5 4 0 1 { 3 3 -1 6 -20 9 -3 } }", "5 7", false, -1, "0,0,0|0,0,0")]
    [Arguments("2 0 1 { 1 cov:5 4 4 1 { 1 6 -20 -10 } }", "5 6 7", false, -1, "-20,0,0|-10,0,0|0,0,0")]
    [Arguments("2 0 1 { 1 cov:5,6 4 0 1 { 1 6 -20 } }", "6 5", false, -1, "0,0,0|0,0,0")]
    [Arguments("2 0 1 { 1 cov:5 4 0 1 { 1 6 -20 } }", "5", false, -1, "0,0,0")]
    [Arguments("2 0 1 { 2 cov:5 4 0 cdr:5-5=1 cdr:6-6=1 2 2 0 0 0 -15 }", "5 6", false, -1, "-15,0,0|0,0,0")]
    [Arguments("2 0 1 { 2 cov:5 4 0 cdr:5-5=1 cdr:6-6=3 2 2 0 0 0 -15 }", "5 6", false, -1, "0,0,0|0,0,0")]
    [Arguments("2 0 1 { 2 cov:5 4 0 cdr:5-5=2 cdr:6-6=1 2 2 0 0 0 -15 }", "5 6", false, -1, "0,0,0|0,0,0")]
    [Arguments("2 0 1 { 2 cov:5 4 0 ~ ~ 1 1 -7 }", "5 6", false, -1, "-7,0,0|0,0,0")]
    [Arguments("3 0 1 { 1 cov:5,6 2 ~ { 1 100 50 } { 1 20 10 } ~ }", "5 6", false, -1, "100,0,0|-20,-20,40")]
    [Arguments("3 0 1 { 1 cov:5,6 2 ~ { 1 100 50 } { 1 20 10 } ~ }", "5 6", true, -1, "-100,-100,0|20,0,40")]
    [Arguments("3 0 1 { 1 cov:5,6 2 ~ { 1 100 50 } ~ ~ }", "5 6", false, -1, "0,0,0|0,0,0")]
    [Arguments("3 0 1 { 1 cov:5,6 2 ~ ~ { 1 20 10 } ~ }", "5 6", false, -1, "0,0,0|0,0,0")]
    [Arguments("3 0 1 { 1 cov:5,6 2 ~ { 1 100 50 } { 1 20 10 } ~ }", "5 7", false, -1, "0,0,0|0,0,0")]
    [Arguments("3 0 1 { 1 cov:5,6 2 ~ { 1 100 50 } { 1 20 10 } ~ }", "6", false, -1, "0,0,0")]
    [Arguments("3 0 1 { 1 cov:5,6,7 2 ~ { 1 1 1 } { 1 2 2 } ~ }", "6 7", false, -1, "0,0,0|0,0,0")]
    [Arguments("1 0 1 { 1 cov:5 7 10 20 30 } ; 7 0 1 { 3 2 1 cov:5 cov:6 0 0 }", "5 6", false, 1, "30,10,20|0,0,0")]
    [Arguments("1 0 1 { 1 cov:6 4 9 } ; 8 0 1 { 3 1 cov:5 1 cov:6 1 cov:7 1 0 0 }", "5 6 7", false, 1, "0,0,0|9,0,0|0,0,0")]
    [Arguments("9 0 1 { 1 1 [ 1 cov:5 4 11 ] }", "5", false, -1, "11,0,0")]
    [Arguments("10 0 1 { 1 }", "5", false, -1, "0,0,0")]
    public async Task Lookups_PlaceTheRun(string lookups, string glyphs, bool rightToLeft, int lookup, string expected)
    {
        var table = LayoutHarness.Table(lookups.Split(';', StringSplitOptions.TrimEntries));

        await Assert.That(LayoutHarness.Position(table, LayoutHarness.NoDefinitions, glyphs, rightToLeft, lookup)).IsEqualTo(expected);
    }

    /// <summary>Verifies the mark attachment lookups, which need glyph classes.</summary>
    /// <param name="lookups">The lookups separated by semicolons.</param>
    /// <param name="glyphs">The glyphs to run.</param>
    /// <param name="rightToLeft">Whether the run reads right to left.</param>
    /// <param name="expected">The advance, x offset and y offset of each glyph.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("4 0 1 { 1 cov:9 cov:5 1 { 1 0 { 1 20 30 } } { 1 { 1 100 200 } } }", "5 9", false, "0,0,0|0,80,170")]
    [Arguments("1 0 1 { 1 cov:5 4 50 } ; 4 0 1 { 1 cov:9 cov:5 1 { 1 0 { 1 20 30 } } { 1 { 1 100 200 } } }", "5 9", false, "50,0,0|0,30,170")]
    [Arguments("1 0 1 { 1 cov:5 4 50 } ; 4 0 1 { 1 cov:9 cov:5 1 { 1 0 { 1 20 30 } } { 1 { 1 100 200 } } }", "5 9", true, "50,0,0|0,80,170")]
    [Arguments("4 0 1 { 1 cov:9 cov:5 1 { 1 0 { 1 20 30 } } { 1 { 1 100 200 } } }", "9", false, "0,0,0")]
    [Arguments("4 0 1 { 1 cov:9 cov:5 1 { 1 0 { 1 20 30 } } { 1 { 1 100 200 } } }", "6 9", false, "0,0,0|0,0,0")]
    [Arguments("4 0 1 { 1 cov:9 cov:5 1 { 1 2 { 1 20 30 } } { 1 { 1 100 200 } } }", "5 9", false, "0,0,0|0,0,0")]
    [Arguments("4 0 1 { 1 cov:9,10 cov:5 1 { 1 0 { 1 20 30 } } { 1 { 1 100 200 } } }", "5 10", false, "0,0,0|0,0,0")]
    [Arguments("4 0 1 { 1 cov:9 cov:5 1 { 1 0 { 1 20 30 } } { 1 ~ } }", "5 9", false, "0,0,0|0,0,0")]
    [Arguments("4 0 1 { 1 cov:9 cov:5,6 1 { 1 0 { 1 20 30 } } { 1 { 1 100 200 } } }", "6 9", false, "0,0,0|0,0,0")]
    [Arguments("4 0 1 { 1 cov:9 cov:5 1 { 1 0 ~ } { 1 { 1 100 200 } } }", "5 9", false, "0,0,0|0,0,0")]
    [Arguments("4 0 1 { 1 cov:9 cov:5 1 { 1 0 { 1 20 30 } } { 1 { 1 100 200 } } }", "5 13 9", false, "0,0,0|0,0,0|0,80,170")]
    [Arguments("5 0 1 { 1 cov:9 cov:11 1 { 1 0 { 1 0 0 } } { 1 { 2 { 1 10 20 } { 1 30 40 } } } }", "11 9", false, "0,0,0|0,30,40")]
    [Arguments("5 0 1 { 1 cov:9 cov:11 1 { 1 0 { 1 0 0 } } { 1 { 2 { 1 10 20 } { 1 30 40 } } } }", "11:1:0 9:1:1", false, "0,0,0|0,10,20")]
    [Arguments("5 0 1 { 1 cov:9 cov:11 1 { 1 0 { 1 0 0 } } { 1 { 2 { 1 10 20 } { 1 30 40 } } } }", "11:1:0 9:1:5", false, "0,0,0|0,30,40")]
    [Arguments("5 0 1 { 1 cov:9 cov:11 1 { 1 0 { 1 0 0 } } { 1 { 2 { 1 10 20 } { 1 30 40 } } } }", "11:1:0 9:2:1", false, "0,0,0|0,30,40")]
    [Arguments("5 0 1 { 1 cov:9 cov:11,12 1 { 1 0 { 1 0 0 } } { 1 { 2 { 1 10 20 } { 1 30 40 } } } }", "12 9", false, "0,0,0|0,0,0")]
    [Arguments("5 0 1 { 1 cov:9 cov:11 1 { 1 0 { 1 0 0 } } { 1 { 0 } } }", "11 9", false, "0,0,0|0,0,0")]
    [Arguments("5 0 1 { 1 cov:9 cov:11 1 { 1 0 { 1 0 0 } } { 1 { 2 ~ { 1 30 40 } } } }", "11:1:0 9:1:1", false, "0,0,0|0,0,0")]
    [Arguments("6 0 1 { 1 cov:13 cov:9 1 { 1 0 { 1 5 5 } } { 1 { 1 50 60 } } }", "5 9 13", false, "0,0,0|0,0,0|0,45,55")]
    [Arguments("6 0 1 { 1 cov:13 cov:9 1 { 1 0 { 1 5 5 } } { 1 { 1 50 60 } } }", "5 13", false, "0,0,0|0,0,0")]
    [Arguments("6 0 1 { 1 cov:13 cov:9 1 { 1 0 { 1 5 5 } } { 1 { 1 50 60 } } }", "9:1:0 13:2:0", false, "0,0,0|0,0,0")]
    [Arguments("6 0 1 { 1 cov:13 cov:9 1 { 1 0 { 1 5 5 } } { 1 { 1 50 60 } } }", "13", false, "0,0,0")]
    public async Task MarkLookups_AttachTheMark(string lookups, string glyphs, bool rightToLeft, string expected)
    {
        var table = LayoutHarness.Table(lookups.Split(';', StringSplitOptions.TrimEntries));

        await Assert.That(LayoutHarness.Position(table, LayoutHarness.Gdef(Marks), glyphs, rightToLeft)).IsEqualTo(expected);
    }

    /// <summary>Verifies that marks lose their advance.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ZeroMarkAdvances_ZeroesOnlyMarks() =>
        await Assert.That(LayoutHarness.ZeroMarkAdvances(LayoutHarness.Gdef(Marks), "5 9 11 13")).IsEqualTo("7 0 7 0");
}
