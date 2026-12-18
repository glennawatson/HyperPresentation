// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Fonts;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Matches runs of glyphs against sequences read from a table, and applies context subtables found anywhere in it, and checks the matches against a plain model.</summary>
public sealed class SequenceContextFuzzTests
{
    /// <summary>The most glyphs in a run.</summary>
    private const int MostGlyphs = 8;

    /// <summary>The most glyphs in a sequence.</summary>
    private const int MostSequence = 4;

    /// <summary>How many offsets into the table are tried past its end.</summary>
    private const int PastTheEnd = 8;

    /// <summary>The lookups of the table the subtables are read from.</summary>
    private static readonly string[] Lookups = ["1 0 1 { 1 cov:5 3 }", "2 0 1 { 1 cov:5 1 { 2 20 21 } }", "3 0 1 { 1 cov:5 1 { 3 30 31 32 } }"];

    /// <summary>Verifies matching the glyphs before an index, and after it, agrees with comparing them one by one to the numbers in the table.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Matching_AgreesWithComparingGlyphsOneByOne()
    {
        var cases = new CaseCount();
        var table = LayoutHarness.Table(Lookups);
        Gen.Select(Gen.Int[0, table.Span.Length - 1], Gen.Int[0, MostSequence], Gen.Int[0, MostGlyphs - 1], Gen.Int[1, MostGlyphs], Gen.Bool, Gen.Bool).Sample(
            (arrayAt, count, place, length, copy, backward) =>
            {
                _ = cases.Add();
                var index = place % length;
                int[] words = [.. Enumerable.Range(0, count).Select(k => FontBytes.U16(table.Span, arrayAt + (k * FontBytes.U16Size)))];
                int[] glyphs = [.. Enumerable.Range(0, length).Select(static _ => 1)];
                var step = backward ? -1 : 1;
                for (var k = 0; copy && k < count && index + (step * (k + 1)) >= 0 && index + (step * (k + 1)) < length; k++)
                {
                    glyphs[index + (step * (k + 1))] = words[k];
                }

                return Matches(table, glyphs, new(arrayAt), count, index, backward)
                    == Agrees(glyphs, words, index, step);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies applying a context or chained context subtable at any place in a table either answers, or is refused with the format exception, and moves on past the glyph.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySubtableOffset_IsAppliedOrRefusedAsDocumented()
    {
        var cases = new CaseCount();
        var table = LayoutHarness.Table(Lookups);
        Gen.Select(Gen.Int[-PastTheEnd, table.Span.Length + PastTheEnd], Gen.Int[0, MostGlyphs - 1], Gen.Int[1, MostGlyphs], Gen.Bool).Sample(
            (subtable, place, length, chained) =>
            {
                _ = cases.Add();
                using var buffer = new GlyphBuffer(length);
                for (var i = 0; i < length; i++)
                {
                    buffer.Add(new((i % MostSequence) + 1 + (i / MostSequence), i, 'a'));
                }

                var engine = new LayoutEngine(table, LayoutHarness.NoDefinitions, buffer, false, false);
                var index = place % length;
                var applied = chained ? SequenceContext.ApplyChain(engine, subtable, index, out var next) : SequenceContext.ApplyContext(engine, subtable, index, out next);
                return next >= index + 1 && (applied || next == index + 1);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies an index outside the run is refused by both context applications with the documented exception.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnIndexOutsideTheRun_IsRefused()
    {
        var cases = new CaseCount();
        var table = LayoutHarness.Table(Lookups);
        Gen.Select(Gen.Int[0, MostGlyphs], FuzzNumbers.Number).Sample(
            (length, number) =>
            {
                _ = cases.Add();
                using var buffer = new GlyphBuffer(1);
                for (var i = 0; i < length; i++)
                {
                    buffer.Add(new(i, i, 'a'));
                }

                var engine = new LayoutEngine(table, LayoutHarness.NoDefinitions, buffer, false, false);
                var index = (uint)number < (uint)length ? length + Math.Abs(number % MostGlyphs) : number;
                return Refused(engine, index, chained: false) && Refused(engine, index, chained: true);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Matches the glyphs on one side of an index against a sequence.</summary>
    /// <param name="table">The table the sequence is in.</param>
    /// <param name="glyphs">The glyphs of the run.</param>
    /// <param name="matcher">The matcher of the sequence.</param>
    /// <param name="count">The number of glyphs in the sequence.</param>
    /// <param name="index">The index to match from.</param>
    /// <param name="backward">Whether to match the glyphs before the index.</param>
    /// <returns><see langword="true"/> when they match.</returns>
    private static bool Matches(OtLayoutTable table, int[] glyphs, GlyphIdMatcher matcher, int count, int index, bool backward)
    {
        using var buffer = new GlyphBuffer(glyphs.Length);
        for (var i = 0; i < glyphs.Length; i++)
        {
            buffer.Add(new(glyphs[i], i, 'a'));
        }

        var engine = new LayoutEngine(table, LayoutHarness.NoDefinitions, buffer, false, false);
        return backward ? SequenceContext.MatchBacktrack(engine, matcher, count, index) : SequenceContext.MatchLookahead(engine, matcher, count, index);
    }

    /// <summary>Compares the glyphs on one side of an index with a sequence, one by one.</summary>
    /// <param name="glyphs">The glyphs of the run.</param>
    /// <param name="words">The sequence.</param>
    /// <param name="index">The index to match from.</param>
    /// <param name="step">-1 for the glyphs before the index, 1 for the glyphs after it.</param>
    /// <returns><see langword="true"/> when every glyph of the sequence is there and equal.</returns>
    private static bool Agrees(int[] glyphs, int[] words, int index, int step)
    {
        for (var k = 0; k < words.Length; k++)
        {
            var at = index + (step * (k + 1));
            if (at < 0 || at >= glyphs.Length || glyphs[at] != words[k])
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Applies a context subtable at an index and reports whether it was refused with the documented exception.</summary>
    /// <param name="engine">The engine.</param>
    /// <param name="index">The index.</param>
    /// <param name="chained">Whether to apply it as a chained context.</param>
    /// <returns><see langword="true"/> when it was refused.</returns>
    private static bool Refused(LayoutEngine engine, int index, bool chained)
    {
        try
        {
            _ = chained ? SequenceContext.ApplyChain(engine, 0, index, out _) : SequenceContext.ApplyContext(engine, 0, index, out _);
            return false;
        }
        catch (ArgumentOutOfRangeException)
        {
            return true;
        }
    }
}
