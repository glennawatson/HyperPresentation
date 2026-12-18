// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives the layout engine buffers of any size and indexes of any size, and checks skipping, the record budget and the room to grow against plain arithmetic.</summary>
public sealed class LayoutEngineFuzzTests
{
    /// <summary>The most glyphs in a run.</summary>
    private const int MostGlyphs = 12;

    /// <summary>The glyphs a run may always grow to; a run that has not started shaping has this much room.</summary>
    private const long LeastGlyphRoom = 16_384;

    /// <summary>The lookup records a run may always follow before shaping starts.</summary>
    private const int LeastRecords = 16_384;

    /// <summary>The most records a test takes before it gives up looking for the end of the budget.</summary>
    private const int RecordsGuard = 100_000;

    /// <summary>Verifies that with no lookup running nothing is skipped: the next glyph is the one after, the previous is the one before, and indexes outside the run find nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyIndex_FindsTheNeighbourWhenNothingIsSkipped()
    {
        var cases = new CaseCount();
        Gen.Select(Gen.Int[0, MostGlyphs], FuzzNumbers.Number).Sample(
            (count, index) =>
            {
                _ = cases.Add();
                using var buffer = Filled(count);
                var engine = Engine(buffer);
                var candidate = index >= count - 1 ? count : Math.Max(index + 1, 0);
                var next = candidate < count ? candidate : -1;
                var previous = index <= 0 ? -1 : Math.Min(index, count) - 1;
                return engine.NextUnskipped(index) == next && engine.PreviousUnskipped(index) == previous && buffer.Count == count;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a glyph inside the run is not skipped, and an index outside it is refused with the documented exception.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyIndex_IsSkippedNeverInsideAndRefusedOutside()
    {
        var cases = new CaseCount();
        Gen.Select(Gen.Int[0, MostGlyphs], FuzzNumbers.Number).Sample(
            (count, index) =>
            {
                _ = cases.Add();
                using var buffer = Filled(count);
                var engine = Engine(buffer);
                try
                {
                    return !engine.IsSkipped(index) && (uint)index < (uint)count;
                }
                catch (ArgumentOutOfRangeException)
                {
                    return (uint)index >= (uint)count;
                }
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies the room to grow is the glyphs a run may have less the glyphs it has, for any number to add, the most an int holds included.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyGrowth_IsAllowedOnlyUpToTheRoom()
    {
        var cases = new CaseCount();
        Gen.Select(Gen.Int[0, MostGlyphs], FuzzNumbers.Number).Sample(
            (count, added) =>
            {
                _ = cases.Add();
                using var buffer = Filled(count);
                var engine = Engine(buffer);
                return engine.CanGrow(added) == (count + (long)added <= LeastGlyphRoom) && !engine.CanGrow(int.MaxValue) && engine.CanGrow(0);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a run of one glyph is not allowed to grow by the most an int holds; the sum used to wrap round to a negative number and be allowed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CanGrow_TheMostAnIntHolds_IsRefused()
    {
        using var buffer = Filled(1);

        await Assert.That(Engine(buffer).CanGrow(int.MaxValue)).IsFalse();
    }

    /// <summary>Verifies the budget of records is spent one at a time, runs out for good at the same number each time, and a new run has a whole budget again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task TheRecordBudget_RunsOutAtTheSameNumberEveryRun()
    {
        var cases = new CaseCount();
        Gen.Int[0, MostGlyphs].Sample(
            count =>
            {
                _ = cases.Add();
                using var buffer = Filled(count);
                var engine = Engine(buffer);
                var first = Spend(engine);
                engine.Begin(engine.Layout, engine.Gdef, false, false);
                var second = Spend(engine);
                return first == LeastRecords && second == LeastRecords && !engine.TakeRecord();
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a nested lookup that is not in the table, or at a glyph outside the run, changes nothing and reports so.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task ANestedLookupThatIsNotThere_ChangesNothing()
    {
        var cases = new CaseCount();
        Gen.Select(Gen.Int[0, MostGlyphs], FuzzNumbers.Number, FuzzNumbers.Number).Sample(
            (count, lookup, index) =>
            {
                _ = cases.Add();
                using var buffer = Filled(count);
                var engine = Engine(buffer);
                GlyphRecord[] before =[.. buffer.Items];
                return !engine.ApplyNested(lookup, index) && buffer.Items.SequenceEqual(before) && engine.AlternateValue == 1 && !engine.IsPositioning && !engine.RightToLeft;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Makes a buffer of glyphs.</summary>
    /// <param name="count">The number of glyphs.</param>
    /// <returns>The buffer.</returns>
    private static GlyphBuffer Filled(int count)
    {
        var buffer = new GlyphBuffer(count);
        for (var i = 0; i < count; i++)
        {
            buffer.Add(new(i, i, i));
        }

        return buffer;
    }

    /// <summary>Makes an engine over a buffer with no table behind it.</summary>
    /// <param name="buffer">The buffer.</param>
    /// <returns>The engine.</returns>
    private static LayoutEngine Engine(GlyphBuffer buffer) => new(new(ReadOnlyMemory<byte>.Empty), LayoutHarness.NoDefinitions, buffer, false, false);

    /// <summary>Takes records until the budget says no, and counts them.</summary>
    /// <param name="engine">The engine.</param>
    /// <returns>The number of records taken.</returns>
    private static int Spend(LayoutEngine engine)
    {
        var taken = 0;
        while (taken < RecordsGuard && engine.TakeRecord())
        {
            taken++;
        }

        return taken;
    }
}
