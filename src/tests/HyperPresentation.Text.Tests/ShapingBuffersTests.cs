// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Checks the glyph buffer, the session that keeps buffers for reuse, and the coverage and class tables the layout lookups read.</summary>
public sealed class ShapingBuffersTests
{
    /// <summary>The number of glyphs that makes a buffer too large for a session to keep.</summary>
    private const int TooLargeToKeep = 5000;

    /// <summary>The coverage table of a format this reader does not know.</summary>
    private const string UnknownTable = "3 0 0";

    /// <summary>Verifies that a glyph moves to another place in either direction, and that moving it to where it is changes nothing.</summary>
    /// <param name="before">The code points in hexadecimal, in the order they start in.</param>
    /// <param name="from">The index of the glyph that moves.</param>
    /// <param name="to">The index it moves to.</param>
    /// <param name="after">The code points in hexadecimal after the move.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("41 42 43", 1, 1, "0041 0042 0043")]
    [Arguments("41 42 43", 0, 2, "0042 0043 0041")]
    [Arguments("41 42 43", 2, 0, "0043 0041 0042")]
    public async Task Move_ShiftsTheGlyphsBetween(string before, int from, int to, string after) =>
        await Assert.That(HexGlyphs.Apply(before, buffer => buffer.Move(from, to))).IsEqualTo(after);

    /// <summary>Verifies that a buffer grows to the size asked for, and that it is emptied by being disposed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Clear_GrowsTheBuffer()
    {
        var buffer = new GlyphBuffer(1);

        buffer.Clear(TooLargeToKeep);
        buffer.Add(new(1, 0, 0x41));
        var grown = buffer.Capacity;
        buffer.Dispose();

        await Assert.That(grown).IsGreaterThanOrEqualTo(TooLargeToKeep);
        await Assert.That(buffer.Count).IsEqualTo(0);
    }

    /// <summary>Verifies that a session is kept for the next run only when it is small and the slot is free.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Session_IsKeptOnlyWhenSmallAndTheSlotIsFree()
    {
        ShapingSession? spare = null;
        var first = ShapingSession.Rent(ref spare);
        var second = ShapingSession.Rent(ref spare);
        var large = ShapingSession.Rent(ref spare);
        large.Buffer.Clear(TooLargeToKeep);

        first.Return(ref spare);
        var keptFirst = spare;
        second.Return(ref spare);
        var keptAfterSecond = spare;
        spare = null;
        large.Return(ref spare);

        await Assert.That(keptFirst).IsSameReferenceAs(first);
        await Assert.That(keptAfterSecond).IsSameReferenceAs(first);
        await Assert.That(spare).IsNull();
    }

    /// <summary>Verifies the coverage index of a glyph for each table layout, and for a table that is missing or of a format that is not known.</summary>
    /// <param name="table">The coverage table as text.</param>
    /// <param name="offset">The offset the coverage table is read from.</param>
    /// <param name="glyph">The glyph.</param>
    /// <param name="index">The expected index, or -1.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("1 3 5 6 9", 2, 6, 1)]
    [Arguments("1 3 5 6 9", 2, 7, -1)]
    [Arguments("2 1 5 8 0", 2, 7, 2)]
    [Arguments("2 1 5 8 0", 2, 9, -1)]
    [Arguments("2 1 5 8 0", 2, 4, -1)]
    [Arguments(UnknownTable, 2, 5, -1)]
    [Arguments("1 3 5 6 9", -1, 5, -1)]
    [Arguments("1 3 5 6 9", 4096, 5, -1)]
    public async Task IndexOf_FindsCoveredGlyphs(string table, int offset, int glyph, int index)
    {
        var data = TableAssembler.Assemble($"0 {table}");

        await Assert.That(OtCoverage.IndexOf(data, offset, glyph)).IsEqualTo(index);
    }

    /// <summary>Verifies the class of a glyph for each table layout, and for a table that is missing or of a format that is not known.</summary>
    /// <param name="table">The class definition table as text.</param>
    /// <param name="offset">The offset the table is read from, or 0 for the start of the table.</param>
    /// <param name="glyph">The glyph.</param>
    /// <param name="expected">The expected class.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("1 5 2 7 8", 2, 6, 8)]
    [Arguments("1 5 2 7 8", 2, 7, 0)]
    [Arguments("1 5 2 7 8", 2, 4, 0)]
    [Arguments("2 1 5 8 3", 2, 6, 3)]
    [Arguments("2 1 5 8 3", 2, 9, 0)]
    [Arguments(UnknownTable, 2, 5, 0)]
    [Arguments("1 5 2 7 8", -1, 5, 0)]
    [Arguments("1 5 2 7 8", 4096, 5, 0)]
    public async Task ClassOf_FindsClasses(string table, int offset, int glyph, int expected)
    {
        var data = TableAssembler.Assemble($"0 {table}");

        await Assert.That(OtClassDef.ClassOf(data, offset, glyph)).IsEqualTo(expected);
    }
}
