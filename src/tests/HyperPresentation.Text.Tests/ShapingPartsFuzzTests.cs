// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Fonts;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives the separate steps of layout and shaping any input: directions, layout tables, languages and long or empty texts.</summary>
public sealed class ShapingPartsFuzzTests
{
    /// <summary>The most characters in one text.</summary>
    private const int MostCharacters = 12;

    /// <summary>The most bytes of a layout table.</summary>
    private const int MostBytes = 64;

    /// <summary>The language tags picked from, and the most a script lists.</summary>
    private const int FewTags = 4;

    /// <summary>The bytes of a layout table's header.</summary>
    private const int HeaderLength = 10;

    /// <summary>The bytes of a script table before its language records.</summary>
    private const int ScriptHead = 4;

    /// <summary>The bytes of one language record.</summary>
    private const int RecordLength = 6;

    /// <summary>The glyphs a shaping session keeps room for between runs.</summary>
    private const int RetainedGlyphs = 4096;

    /// <summary>The base glyphs a mark table covers.</summary>
    private const int CoveredBases = 2;

    /// <summary>The first of the covered base glyphs.</summary>
    private const int FirstBase = 5;

    /// <summary>The farthest a base's anchor is placed.</summary>
    private const int MostShift = 500;

    /// <summary>The mark's own anchor, across.</summary>
    private const int MarkX = 20;

    /// <summary>The mark's own anchor, down.</summary>
    private const int MarkY = 30;

    /// <summary>The lookup type that attaches a mark to a base.</summary>
    private const int MarkToBase = 4;

    /// <summary>The lookup type that attaches a mark to a ligature.</summary>
    private const int MarkToLigature = 5;

    /// <summary>The lookup flag that passes over base glyphs.</summary>
    private const int IgnoreBases = 2;

    /// <summary>The glyph a chain rule wants before the glyph it changes.</summary>
    private const int Before = 5;

    /// <summary>The glyph a chain rule changes.</summary>
    private const int Chosen = 6;

    /// <summary>The glyph a chain rule wants after its input.</summary>
    private const int After = 7;

    /// <summary>The second glyph of a two-glyph input.</summary>
    private const int Second = 8;

    /// <summary>What the changed glyph's number goes up by.</summary>
    private const int Delta = 3;

    /// <summary>Characters of every direction class: letters of both directions, both kinds of digit, signs, separators and marks.</summary>
    private static readonly int[] Directional = [0x41, 0x61, 0x5D0, 0x627, 0x30, 0x31, 0x661, 0x662, 0x2B, 0x2D, 0x23, 0x24, 0x25, 0x2C, 0x2E, 0x3A, 0x20, 0x28, 0x29, 0x0A, 0x300, 0x200B];

    /// <summary>The joiners, the tatweel and the Mongolian marks that change how letters join.</summary>
    private static readonly int[] Joining = [0x200C, 0x200D, 0x0640, 0x180A, 0x180E, 0x1807, 0x1843];

    /// <summary>The parts language tags are made of.</summary>
    private static readonly string[] LanguageParts = ["zh", "en", "ar", "-hk", "-tw", "-Hant", "-Hans", "-HK", "-x", string.Empty];

    /// <summary>Gets a text of characters of every direction.</summary>
    private static Gen<int[]> Texts { get; } = Gen.OneOf(Directional).Array[0, MostCharacters];

    /// <summary>Verifies a mark attaches to any covered base that has a record, and stays put on one past the records.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyMarkBaseRecords_AttachOnlyWithinThem()
    {
        var checkedCases = 0;
        var place = Gen.Int[-MostShift, MostShift];
        Gen.Select(Gen.Bool, Gen.Bool, Gen.Int[0, CoveredBases], Gen.Int[0, CoveredBases - 1], place, place).Sample(
            (ligatures, anchored, records, chosen, x, y) =>
            {
                _ = Interlocked.Increment(ref checkedCases);

                // A base record holds the anchor, or none; a ligature record holds the anchors of its components, here one.
                var anchor = anchored ? $"{{ 1 {x} {y} }}" : "~";
                var record = ligatures ? $"{{ 1 {anchor} }} " : $"{anchor} ";
                var type = ligatures ? MarkToLigature : MarkToBase;
                var bases = string.Concat(Enumerable.Repeat(record, records));
                var table = LayoutHarness.Table($"{type} 0 1 {{ 1 cov:9 cov:5,6 1 {{ 1 0 {{ 1 {MarkX} {MarkY} }} }} {{ {records} {bases}}} }}");
                var placed = LayoutHarness.Position(table, LayoutHarness.Gdef("1 0 cdr:9-9=3 ~ ~ ~"), $"{FirstBase + chosen} 9", false);
                return placed == (anchored && chosen < records ? $"0,0,0|0,{x - MarkX},{y - MarkY}" : "0,0,0|0,0,0");
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies a mark stacks on the mark before it, passing over a base between them only when the lookup ignores bases.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyMarkPair_StacksPastOnlyIgnoredBases()
    {
        var checkedCases = 0;
        var place = Gen.Int[-MostShift, MostShift];
        Gen.Select(Gen.Bool, Gen.Bool, place, place).Sample(
            (ignoring, between, x, y) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var table = LayoutHarness.Table($"6 {(ignoring ? IgnoreBases : 0)} 1 {{ 1 cov:13 cov:9 1 {{ 1 0 {{ 1 {MarkX} {MarkY} }} }} {{ 1 {{ 1 {x} {y} }} }} }}");
                var placed = LayoutHarness.Position(table, LayoutHarness.Gdef("1 0 cdr:5-5=1,9-9=3,13-13=3 ~ ~ ~"), between ? "9 5 13" : "9 13", false);
                var stacked = !between || ignoring ? $"0,{x - MarkX},{y - MarkY}" : "0,0,0";
                return placed == (between ? $"0,0,0|0,0,0|{stacked}" : $"0,0,0|{stacked}");
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies a chain rule replaces its glyph exactly where the glyphs before, within and after it are the ones it names.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRun_IsChangedOnlyWhereAChainRuleMatches()
    {
        var checkedCases = 0;
        var glyphs = Gen.OneOf(Before, Chosen, After, Second, Chosen).Array[1, MostCharacters];
        Gen.Select(Gen.Bool, glyphs).Sample(
            (pair, run) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var input = pair ? $"2 {Second}" : "1";
                var table = LayoutHarness.Table($"1 0 1 {{ 1 cov:{Chosen} {Delta} }}", $"6 0 1 {{ 1 cov:{Chosen} 1 {{ 1 {{ 1 {Before} {input} 1 {After} 1 0 0 }} }} }}");
                var expected = Matched(run, pair ? 1 + 1 : 1);
                return LayoutHarness.SubstituteOne(table, string.Join(' ', run), 1, 1) == string.Join(' ', expected);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies every character of any text gets a level of a direction, and too few places for levels are refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyText_ResolvesDirectionLevels()
    {
        var checkedCases = 0;
        Gen.Select(Texts, Gen.Byte[0, 1], Gen.Frequency((FuzzCounts.Common, Gen.Const(0)), (FuzzCounts.Rare, Gen.Int[1, MostCharacters]))).Sample(
            (codes, baseLevel, shortfall) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var levels = new byte[Math.Max(codes.Length - shortfall, 0)];
                try
                {
                    Bidi.ResolveLevels(codes, baseLevel, levels);
                    return levels.Length >= codes.Length && Bidi.FirstStrongLevel(codes) <= 1;
                }
                catch (ArgumentException)
                {
                    return levels.Length < codes.Length;
                }
            },
            iter: FuzzCounts.Iterations * (1 + 1 + 1 + 1 + 1));

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies a script's language system is found by its tag, falling back to the script's default, if it has one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyScript_FindsItsLanguageOrItsDefault()
    {
        var checkedCases = 0;
        var tag = Gen.Int[0, FewTags];
        Gen.Select(Gen.Int[0, 1 + 1], tag.Array[0, FewTags], tag).Sample(
            (fallback, languages, language) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var bytes = new byte[HeaderLength + ScriptHead + (languages.Length * RecordLength)];
                var script = bytes.AsSpan(HeaderLength);
                BinaryPrimitives.WriteUInt16BigEndian(script, (ushort)fallback);
                BinaryPrimitives.WriteUInt16BigEndian(script[sizeof(ushort)..], (ushort)languages.Length);
                for (var i = 0; i < languages.Length; i++)
                {
                    var record = script[(ScriptHead + (i * RecordLength))..];
                    BinaryPrimitives.WriteUInt32BigEndian(record, (uint)languages[i]);
                    BinaryPrimitives.WriteUInt16BigEndian(record[sizeof(uint)..], (ushort)(i + 1));
                }

                var at = language == 0 ? -1 : Array.IndexOf(languages, language);
                var otherwise = fallback == 0 ? -1 : HeaderLength + fallback;
                var expected = at >= 0 ? HeaderLength + at + 1 : otherwise;
                return new OtLayoutTable(bytes).FindLangSys(HeaderLength, (uint)language) == expected;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies forms are assigned only when there is room for each, and a table too short for a header has no substitution.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRoomAndTable_AreCheckedBeforeUse()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[0, FewTags].Array[0, FewTags], Gen.Int[0, FewTags], Gen.Byte.Array[0, HeaderLength + HeaderLength]).Sample(
            (codes, room, table) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var vertical = new VerticalForms(table, ReadOnlyMemory<byte>.Empty);
                var masks = new uint[room];
                try
                {
                    ArabicJoining.AssignForms(codes, masks);
                    return room >= codes.Length && vertical.IsPresent == new OtLayoutTable(table).IsPresent;
                }
                catch (ArgumentException)
                {
                    return room < codes.Length;
                }
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies any bytes read as a layout table or a coverage give an answer or fail as a bad font.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyBytes_ReadAsALayoutTableOrFailAsBadFont()
    {
        var checkedCases = 0;
        var small = Gen.Frequency((FuzzCounts.Common, Gen.Const((byte)0)), (FuzzCounts.Common, Gen.Byte[0, 1 + 1 + 1 + 1]), (FuzzCounts.Rare, Gen.Byte));
        Gen.Select(small.Array[0, MostBytes], Gen.Int[-1, MostBytes], Gen.Int[-1, MostCharacters], Gen.Int[0, 1 + 1]).Sample(
            (bytes, offset, glyph, tag) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                try
                {
                    var covered = OtCoverage.IndexOf(bytes, offset, glyph);
                    var table = new OtLayoutTable(bytes);
                    _ = table.LookupOffset(glyph);
                    var found = table.TryFindScript((uint)tag, out var script) ? table.FindLangSys(script, (uint)tag) : -1;
                    if (found >= 0)
                    {
                        var features = new List<int>();
                        table.FindFeatures(found, (uint)tag, features);
                        table.FeatureLookups(table.RequiredFeature(found), features);
                    }

                    return covered >= -1 && found >= -1;
                }
                catch (FontFormatException)
                {
                    return true;
                }
            },
            iter: FuzzCounts.Iterations * (1 + 1 + 1 + 1 + 1));

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies any table range a font claims is kept inside its data.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyClaimedRange_StaysInsideTheData()
    {
        var checkedCases = 0;
        var claim = Gen.Long[-MostBytes, MostBytes + MostBytes];
        Gen.Select(claim, claim, Gen.Int[0, MostBytes]).Sample((offset, length, size) =>
        {
            _ = Interlocked.Increment(ref checkedCases);
            var range = TableRange.Clamp(offset, length, size);
            return range.Offset >= 0 && range.Length >= 0 && range.Offset + range.Length <= size;
        });

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies each ligature identifier follows the one before, until there are no more.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyIdentifier_IsFollowedByTheNext()
    {
        var checkedCases = 0;
        Gen.Frequency((FuzzCounts.Common, Gen.Int[0, int.MaxValue]), (FuzzCounts.Rare, Gen.Const(int.MaxValue))).Sample(start =>
        {
            _ = Interlocked.Increment(ref checkedCases);
            var identifiers = start;
            try
            {
                return GsubLookups.NextLigatureId(ref identifiers) == start + 1;
            }
            catch (FontFormatException)
            {
                return start == int.MaxValue;
            }
        });

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies any language tag, known or not, gives a language system tag or none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyLanguage_GivesATagOrNone()
    {
        var checkedCases = 0;
        Gen.OneOf(LanguageParts).Array[0, 1 + 1 + 1].Sample(
            parts =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var language = string.Concat(parts);
                return OtLanguages.TagFor(language) == OtLanguages.TagFor(language.ToUpperInvariant());
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies any run of letters and marks joins into ligatures and attaches its marks without failing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRun_FormsLigaturesAndAttachesMarks()
    {
        var checkedCases = 0;
        var glyph = Gen.Select(Gen.OneOf("5", "6", "9", "11", "13", "100"), Gen.Int[0, 1 + 1], Gen.Int[0, 1 + 1 + 1], static (name, id, component) => $"{name}:{id}:{component}");
        var anchor = Gen.OneOf("~", "{ 1 10 20 }", "{ 1 30 40 }");
        var attach = Gen.OneOf("{ 0 }", "{ 1 ~ }", "{ 1 { 1 1 2 } }", "{ 2 { 1 10 20 } { 1 30 40 } }");
        Gen.Select(glyph.Array[1, MostCharacters], Gen.OneOf(0, 1 + 1 + 1 + 1, 1 + 1 + 1 + 1 + 1 + 1 + 1 + 1), anchor.Array[1 + 1], attach, Gen.Bool).Sample(
            (run, flags, anchors, ligature, rightToLeft) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var gdef = LayoutHarness.Gdef("1 0 cdr:5-5=1,9-9=3,11-11=2,13-13=3,100-100=2 ~ ~ ~");
                var glyphs = string.Join(' ', run);
                var joined = LayoutHarness.Substitute(LayoutHarness.Table($"4 {flags} 1 {{ 1 cov:5 1 {{ 1 {{ 100 2 6 }} }} }}"), gdef, glyphs);
                var marks = LayoutHarness.Table($"5 {flags} 1 {{ 1 cov:9,13 cov:11,100 1 {{ 1 0 {anchors[0]} }} {{ 2 {ligature} {{ 1 {anchors[1]} }} }} }}");
                return joined.Length > 0 && LayoutHarness.Position(marks, gdef, glyphs, rightToLeft).Length > 0;
            },
            iter: FuzzCounts.Iterations * (1 + 1 + 1 + 1 + 1));

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies any characters of the joining scripts, and the joiners, are given a joining type and forms.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyJoiningCharacters_AreGivenForms()
    {
        var checkedCases = 0;
        var character = Gen.Frequency((FuzzCounts.Common, Gen.Int[0x0600, 0x18AF]), (FuzzCounts.Rare, Gen.OneOf(Joining)));
        character.Array[1, MostCharacters].Sample(
            codes =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var masks = new uint[codes.Length];
                ArabicJoining.AssignForms(codes, masks);
                return Array.TrueForAll(codes, static code => Enum.IsDefined(ArabicJoining.TypeOf(code)));
            },
            iter: FuzzCounts.Iterations * (1 + 1 + 1 + 1 + 1));

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies rules that grow or shrink the glyphs they match keep the later rules inside the run.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyContext_AppliesItsLookupsInsideTheRun()
    {
        var checkedCases = 0;
        var record = Gen.Select(Gen.Int[0, 1 + 1], Gen.Int[1, 1 + 1], static (sequence, lookup) => $"{sequence} {lookup}");
        var replacement = Gen.OneOf("{ 0 }", "{ 1 5 }", "{ 2 5 6 }", "{ 3 6 5 6 }");
        Gen.Select(Gen.OneOf("5", "6").Array[1, MostCharacters], record.Array[0, 1 + 1 + 1], replacement, replacement).Sample(
            (run, records, first, second) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var table = LayoutHarness.Table(
                    $"5 0 1 {{ 1 cov:5 1 {{ 1 {{ 2 {records.Length} 6 {string.Join(' ', records)} }} }} }}",
                    $"2 0 1 {{ 1 cov:5,6 2 {first} {second} }}",
                    $"2 0 1 {{ 1 cov:5,6 2 {second} {first} }}");

                // A rule may feed itself, in which case the run stops at the most a short run may grow to.
                return LayoutHarness.SubstituteOne(table, string.Join(' ', run), 0, 1).Split(' ').Length <= RetainedGlyphs * (1 + 1 + 1 + 1);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies a class context changes nothing by itself, whether the glyph's class has rules, none or no place for them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyClassContext_LooksOnlyAtRulesTheClassHas()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[0, 1 + 1 + 1], Gen.Bool, Gen.Bool).Sample(
            (glyphClass, first, second) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var table = LayoutHarness.Table($"5 0 1 {{ 2 cov:5 cdr:5-5={glyphClass} 2 {RuleSetOf(first)} {RuleSetOf(second)} }}");
                return LayoutHarness.Substitute(table, "5 6") == "5 6";
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);

        static string RuleSetOf(bool present) => present ? "{ 1 { 1 0 } }" : "~";
    }

    /// <summary>Verifies a vertical form is one glyph, whether the font turns a glyph into one, several or none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyGlyph_HasOneVerticalForm()
    {
        var checkedCases = 0;
        const string Turns = "i:65536 { 1 hex:44464C54 { { 0 65535 1 0 } 0 } } { 1 hex:76657274 { 0 1 0 } } { 1 { ";
        var lookup = Gen.OneOf("1 0 1 { 1 cov:5 1 }", "2 0 1 { 1 cov:5 1 { 2 7 8 } }", "2 0 1 { 1 cov:5 1 { 0 } }");
        var definitions = Gen.OneOf(string.Empty, "1 0 cdr:5-5=1 ~ ~ ~");
        Gen.Select(lookup, Gen.Int[0, MostCharacters], Gen.OneOf(Directional), definitions).Sample(
            (text, glyph, codePoint, classes) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var table = TableAssembler.Assemble($"{Turns}{text} }} }}");
                var gdef = classes.Length == 0 ? [] : TableAssembler.Assemble(classes);
                return new VerticalForms(table, gdef).Substitute(glyph, codePoint) >= 0;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies any text gives a four byte tag, and the same one for the same first four characters.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyText_GivesATag()
    {
        var checkedCases = 0;
        Gen.String[Gen.Char[char.MinValue, char.MaxValue], 0, MostCharacters].Sample(text =>
        {
            _ = Interlocked.Increment(ref checkedCases);
            return OtTag.Of(text) == OtTag.Of(text.AsSpan(0, Math.Min(text.Length, 1 + 1 + 1 + 1)));
        });

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies empty, short and very long texts shape and lay out, one after another with one shaper.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyLengthOfText_ShapesAndLaysOut()
    {
        var checkedCases = 0;
        var face = new BundledFaces().Get(TextFamily.Sans, false, false);
        await Assert.That(face).IsNotNull();
        var repeated = Gen.Select(Texts, Gen.Int[0, 1 + 1], static (codes, count) => string.Concat(Enumerable.Repeat(string.Concat(codes.Select(char.ConvertFromUtf32)), count)));

        // One long word of letters makes a single run longer than a shaping session keeps room for.
        var lengthy = Gen.Int[RetainedGlyphs, RetainedGlyphs + MostCharacters].Select(static length => new string((char)Directional[0], length));
        var words = Gen.Frequency((FuzzCounts.Common, repeated), (FuzzCounts.Rare, lengthy));
        var off = Gen.OneOf("kern", "liga", "ccmp", "vert", "none").Array[0, 1 + 1];
        Gen.Select(words, off).Sample(
            (text, features) =>
            {
                var options = ShapingOptions.Default with { Features = [.. features.Select(FontFeature.Off)] };
                _ = Interlocked.Increment(ref checkedCases);
                var shaped = new List<ShapedGlyph>();
                _ = new OpenTypeShaper(new ShapingFont(face!.Program)).Shape(text, options, shaped);
                var layout = new TextLayout();
                var width = layout.Run(text, face, 1);

                // Some characters, such as a zero width space, place nothing, but no characters never place anything.
                return (text.Length > 0 || layout.Placed.Count == 0) && width >= 0;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Applies the chain rule by hand: a chosen glyph between the glyphs named goes up, and its input is passed over.</summary>
    /// <param name="run">The glyphs.</param>
    /// <param name="input">How many glyphs the rule's input holds.</param>
    /// <returns>The glyphs expected.</returns>
    private static int[] Matched(int[] run, int input)
    {
        var changed = (int[])run.Clone();
        var at = 0;
        while (at < changed.Length)
        {
            var matched = changed[at] == Chosen && at > 0 && changed[at - 1] == Before && at + input < changed.Length
                && (input == 1 || changed[at + 1] == Second) && changed[at + input] == After;
            if (matched)
            {
                changed[at] += Delta;
            }

            at += matched ? input : 1;
        }

        return changed;
    }
}
