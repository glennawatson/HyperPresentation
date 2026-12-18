// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Reads anchors from any bytes, and positions any run of glyphs with a single adjustment lookup, and checks the answers against a plain model.</summary>
public sealed class GposLookupsFuzzTests
{
    /// <summary>The largest glyph in a run or a coverage.</summary>
    private const int LargestGlyph = 12;

    /// <summary>The most glyphs in a coverage.</summary>
    private const int MostCovered = 5;

    /// <summary>The most glyphs in a run.</summary>
    private const int MostGlyphs = 10;

    /// <summary>The largest adjustment.</summary>
    private const int LargestAdjustment = 500;

    /// <summary>The most bytes of a table.</summary>
    private const int MostBytes = 24;

    /// <summary>The value format of a horizontal and a vertical placement and a horizontal advance.</summary>
    private const int PlacementsAndAdvance = 7;

    /// <summary>The first number that is not a positioning lookup type: the types run from 1 to 9.</summary>
    private const int FirstUnusedType = 10;

    /// <summary>The offset of the horizontal coordinate in an anchor.</summary>
    private const int AcrossAt = 2;

    /// <summary>The offset of the vertical coordinate in an anchor.</summary>
    private const int UpAt = 4;

    /// <summary>The generator of lookup types no code is written for.</summary>
    private static readonly Gen<int> UnusedTypes = Gen.OneOf(Gen.Const(0), Gen.Int[FirstUnusedType, int.MaxValue], Gen.Int[int.MinValue, -1]);

    /// <summary>The generator of the sorted glyphs of a coverage.</summary>
    private static readonly Gen<int[]> Covered = Gen.Int[1, LargestGlyph].HashSet[1, MostCovered].Select(static set => set.Order().ToArray());

    /// <summary>Verifies an anchor is read from where it is, as the two signed numbers after its format, and is missing for an offset that is not positive.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyOffset_ReadsTheAnchorThereOrNone()
    {
        var cases = new CaseCount();
        Gen.Select(Gen.Byte.Array[0, MostBytes], FuzzNumbers.Number).Sample(
            (table, offset) =>
            {
                _ = cases.Add();
                var found = GposLookups.TryReadAnchor(table, offset, out var x, out var y);
                return offset <= 0 ? !found && x == 0 && y == 0 : found && x == Signed(table, offset + AcrossAt) && y == Signed(table, offset + UpAt);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a single adjustment moves each covered glyph by the values and leaves every other glyph where it is.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task SingleAdjustment_MovesOnlyCoveredGlyphs()
    {
        var cases = new CaseCount();
        var amount = Gen.Int[-LargestAdjustment, LargestAdjustment];
        Gen.Select(Covered, amount, amount, amount, Gen.Int[0, LargestGlyph].Array[0, MostGlyphs]).Sample(
            (covered, across, up, advance, run) =>
            {
                _ = cases.Add();
                var table = LayoutHarness.Table($"1 0 1 {{ 1 cov:{string.Join(',', covered)} {PlacementsAndAdvance} {across} {up} {advance} }}");
                var expected = run.Select(glyph => Array.IndexOf(covered, glyph) >= 0 ? $"{advance},{across},{up}" : "0,0,0");
                return LayoutHarness.Position(table, LayoutHarness.NoDefinitions, string.Join(' ', run), false, 0) == string.Join('|', expected);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a lookup type the table does not use changes nothing, goes on to the next glyph, and an index that is not a glyph is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnUnknownLookupType_ChangesNothing_AndAnIndexOutsideTheRunIsRefused()
    {
        var cases = new CaseCount();
        Gen.Select(Gen.Int[0, LargestGlyph].Array[1, MostGlyphs], UnusedTypes, FuzzNumbers.Number).Sample(
            (run, type, index) =>
            {
                _ = cases.Add();
                using var buffer = new GlyphBuffer(run.Length);
                foreach (var glyph in run)
                {
                    buffer.Add(new(glyph, 0, 'a'));
                }

                var engine = new LayoutEngine(LayoutHarness.Table("1 0 1 { 1 cov:1 7 0 0 0 }"), LayoutHarness.NoDefinitions, buffer, true, false);
                return (uint)index < (uint)run.Length ? Skips(engine, type, index) : Refuses(engine, index);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Reads a signed 16-bit number, or zero past the end.</summary>
    /// <param name="table">The bytes.</param>
    /// <param name="at">The place.</param>
    /// <returns>The number.</returns>
    private static int Signed(byte[] table, int at) => at >= 0 && at <= table.Length - AcrossAt ? BinaryPrimitives.ReadInt16BigEndian(table.AsSpan(at)) : 0;

    /// <summary>Applies a lookup of a type with no code to it, and reports whether it did nothing and moved on by one.</summary>
    /// <param name="engine">The engine.</param>
    /// <param name="type">The type.</param>
    /// <param name="index">The glyph.</param>
    /// <returns><see langword="true"/> when it did nothing and moved on by one.</returns>
    private static bool Skips(LayoutEngine engine, int type, int index)
    {
        var adjusted = GposLookups.Apply(engine, type, 0, index, out var next);
        return !adjusted && next == index + 1;
    }

    /// <summary>Applies a lookup at an index outside the run and reports whether it was refused with the documented exception.</summary>
    /// <param name="engine">The engine.</param>
    /// <param name="index">The index.</param>
    /// <returns><see langword="true"/> when it was refused.</returns>
    private static bool Refuses(LayoutEngine engine, int index)
    {
        try
        {
            _ = GposLookups.Apply(engine, 0, 0, index, out _);
            return false;
        }
        catch (ArgumentOutOfRangeException)
        {
            return true;
        }
    }
}
