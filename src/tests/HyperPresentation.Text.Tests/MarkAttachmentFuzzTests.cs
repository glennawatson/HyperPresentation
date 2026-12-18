// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Attaches marks with subtables read from any place in a table, and checks a mark that is not attached stays where it was and an index outside the run is refused.</summary>
public sealed class MarkAttachmentFuzzTests
{
    /// <summary>The most glyphs in a run.</summary>
    private const int MostGlyphs = 8;

    /// <summary>How many offsets into the table are tried past its end.</summary>
    private const int PastTheEnd = 8;

    /// <summary>The first lookup type of an attachment.</summary>
    private const int MarkToBase = 4;

    /// <summary>The last lookup type of an attachment.</summary>
    private const int MarkToMark = 6;

    /// <summary>The lookups of the table the subtables are read from.</summary>
    private static readonly string[] Lookups = ["1 0 1 { 1 cov:5 3 }", "4 0 1 { 1 cov:5,6 1 cov:7 1 { 1 { 0 1 1 1 } } }"];

    /// <summary>Verifies attaching with a subtable found anywhere in a table, with any of the attachment types, either attaches or leaves every position as it was.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySubtableOffset_AttachesOrLeavesPositionsAlone()
    {
        var cases = new CaseCount();
        var table = LayoutHarness.Table(Lookups);
        Gen.Select(Gen.Int[-PastTheEnd, table.Span.Length + PastTheEnd], Gen.Int[MarkToBase, MarkToMark], Gen.Int[0, MostGlyphs - 1], Gen.Int[1, MostGlyphs]).Sample(
            (subtable, type, place, length) =>
            {
                _ = cases.Add();
                using var buffer = new GlyphBuffer(length);
                for (var i = 0; i < length; i++)
                {
                    buffer.Add(new(i + 1, i, 'a'));
                }

                buffer.BeginPositions();
                var untouched = new GlyphPosition(0, 0, 0);
                var engine = new LayoutEngine(table, LayoutHarness.NoDefinitions, buffer, true, false);
                var attached = MarkAttachment.Apply(engine, type, subtable, place % length);
                return attached || Array.TrueForAll(buffer.Positions.ToArray(), position => position == untouched);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies an index outside the run is refused with the documented exception.</summary>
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

                var engine = new LayoutEngine(table, LayoutHarness.NoDefinitions, buffer, true, false);
                return Refused(engine, (uint)number < (uint)length ? length + Math.Abs(number % MostGlyphs) : number);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Attaches a mark at an index and reports whether it was refused with the documented exception.</summary>
    /// <param name="engine">The engine.</param>
    /// <param name="index">The index.</param>
    /// <returns><see langword="true"/> when it was refused.</returns>
    private static bool Refused(LayoutEngine engine, int index)
    {
        try
        {
            _ = MarkAttachment.Apply(engine, MarkToBase, 0, index);
            return false;
        }
        catch (ArgumentOutOfRangeException)
        {
            return true;
        }
    }
}
