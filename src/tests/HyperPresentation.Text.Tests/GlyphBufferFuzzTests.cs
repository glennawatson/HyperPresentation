// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Runs any sequence of edits on a glyph buffer next to a plain list, and checks the two always hold the same glyphs.</summary>
public sealed class GlyphBufferFuzzTests
{
    /// <summary>The most edits in a sequence.</summary>
    private const int MostSteps = 24;

    /// <summary>The most glyphs one edit adds.</summary>
    private const int MostAdded = 5;

    /// <summary>The largest glyph number.</summary>
    private const int MostGlyphs = 40;

    /// <summary>The kinds of edit.</summary>
    private enum StepKind
    {
        /// <summary>Adds a glyph at the end.</summary>
        Add = 0,

        /// <summary>Replaces some glyphs.</summary>
        Replace = 1,

        /// <summary>Removes some glyphs.</summary>
        Remove = 2,

        /// <summary>Moves a glyph.</summary>
        Move = 3,

        /// <summary>Starts positioning.</summary>
        BeginPositions = 4,

        /// <summary>Empties the buffer.</summary>
        Clear = 5,
    }

    /// <summary>Verifies after every edit that the buffer holds the glyphs of the model in order, has room for them, and has a neutral position for each after positioning starts.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySequenceOfEdits_KeepsTheGlyphsOfTheModel()
    {
        var cases = new CaseCount();
        var index = Gen.Int[0, FuzzValues.IndexLimit];
        var glyph = Gen.Int[0, MostGlyphs];
        var step = Gen.Select(
            Gen.Enum<StepKind>(),
            index,
            index,
            glyph.Array[0, MostAdded],
            glyph,
            static (kind, first, second, glyphs, one) => new Step(kind, first, second, glyphs, one));
        Gen.Select(step.Array[1, MostSteps], Gen.Int[-1, MostGlyphs]).Sample(
            (steps, capacity) =>
            {
                _ = cases.Add();
                using var buffer = new GlyphBuffer(capacity);
                var model = new List<GlyphRecord>();
                foreach (var next in steps)
                {
                    var positioned = Apply(buffer, model, next);
                    if (!Matches(buffer, model, positioned))
                    {
                        return false;
                    }
                }

                return buffer.Capacity >= 1;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies disposing a buffer empties it, and emptying it resets the ligature identifiers and keeps the room it has.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyBuffer_IsEmptiedByClearAndDispose()
    {
        var cases = new CaseCount();
        Gen.Select(Gen.Int[0, MostGlyphs].Array[0, MostSteps], Gen.Int[0, MostGlyphs], Gen.Int[0, MostGlyphs]).Sample(
            (glyphs, identifiers, room) =>
            {
                _ = cases.Add();
                var buffer = new GlyphBuffer(room);
                foreach (var glyph in glyphs)
                {
                    buffer.Add(new(glyph, glyph, glyph));
                }

                buffer.LigatureIds = identifiers;
                var held = buffer.Capacity;
                var identifiersKept = buffer.LigatureIds == identifiers;
                buffer.Clear(0);
                var cleared = buffer.Count == 0 && buffer.LigatureIds == 0 && buffer.Capacity == held;
                buffer.Add(new(1, 1, 1));
                buffer.Dispose();
                return identifiersKept && cleared && buffer.Count == 0 && buffer.Items.IsEmpty;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Makes a glyph from a number.</summary>
    /// <param name="glyph">The number.</param>
    /// <returns>The glyph, whose cluster and code point are its number.</returns>
    private static GlyphRecord Make(int glyph) => new(glyph, glyph, glyph);

    /// <summary>Does one edit to the buffer and to the model.</summary>
    /// <param name="buffer">The buffer.</param>
    /// <param name="model">The model.</param>
    /// <param name="step">The edit; its numbers are reduced to places the glyphs allow.</param>
    /// <returns>Whether positions were started by the edit; any other edit leaves the positions stale.</returns>
    private static bool Apply(GlyphBuffer buffer, List<GlyphRecord> model, Step step)
    {
        var count = model.Count;
        var index = count == 0 ? 0 : step.First % (count + 1);
        var removed = count == index ? 0 : step.Second % (count - index + 1);
        GlyphRecord[] added = [.. step.Glyphs.Select(Make)];
        switch (step.Kind)
        {
            case StepKind.Add:
            {
                buffer.Add(Make(step.Glyph));
                model.Add(Make(step.Glyph));
                return false;
            }

            case StepKind.Replace:
            {
                buffer.Replace(index, removed, added);
                model.RemoveRange(index, removed);
                model.InsertRange(index, added);
                return false;
            }

            case StepKind.Remove:
            {
                buffer.Remove(index, removed);
                model.RemoveRange(index, removed);
                return false;
            }

            case StepKind.Move:
            {
                MoveGlyph(buffer, model, step);
                return false;
            }

            case StepKind.BeginPositions:
            {
                buffer.BeginPositions();
                return true;
            }

            default:
            {
                buffer.Clear(step.Glyph);
                model.Clear();
                return false;
            }
        }
    }

    /// <summary>Moves a glyph in the buffer and in the model.</summary>
    /// <param name="buffer">The buffer.</param>
    /// <param name="model">The model.</param>
    /// <param name="step">The edit.</param>
    private static void MoveGlyph(GlyphBuffer buffer, List<GlyphRecord> model, Step step)
    {
        if (model.Count == 0)
        {
            return;
        }

        var from = step.First % model.Count;
        var to = step.Second % model.Count;
        buffer.Move(from, to);
        var glyph = model[from];
        model.RemoveAt(from);
        model.Insert(to, glyph);
    }

    /// <summary>Compares the buffer with the model.</summary>
    /// <param name="buffer">The buffer.</param>
    /// <param name="model">The model.</param>
    /// <param name="positioned">Whether every glyph should have a neutral position.</param>
    /// <returns><see langword="true"/> when they agree.</returns>
    private static bool Matches(GlyphBuffer buffer, List<GlyphRecord> model, bool positioned)
    {
        if (buffer.Count != model.Count || buffer.Capacity < buffer.Count)
        {
            return false;
        }

        for (var i = 0; i < model.Count; i++)
        {
            if (buffer.Items[i] != model[i])
            {
                return false;
            }
        }

        return !positioned || ArePlain(buffer.Positions);
    }

    /// <summary>Determines whether every position is neutral.</summary>
    /// <param name="positions">The positions.</param>
    /// <returns><see langword="true"/> when none moves or attaches a glyph.</returns>
    private static bool ArePlain(Span<GlyphPosition> positions)
    {
        foreach (var position in positions)
        {
            if (position.XAdvance != 0 || position.XOffset != 0 || position.YOffset != 0 || position.AttachTo != -1 || position.Attach != AttachKind.None)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>One edit.</summary>
    /// <param name="Kind">The kind of edit.</param>
    /// <param name="First">A number reduced to an index.</param>
    /// <param name="Second">A number reduced to a count or a second index.</param>
    /// <param name="Glyphs">The glyphs added.</param>
    /// <param name="Glyph">A glyph, or a room.</param>
    private sealed record Step(StepKind Kind, int First, int Second, int[] Glyphs, int Glyph);
}
