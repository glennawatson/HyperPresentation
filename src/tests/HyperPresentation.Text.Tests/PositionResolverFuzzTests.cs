// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives the position resolver runs of glyphs that attach to earlier glyphs, and checks the offsets against plain sums.</summary>
public sealed class PositionResolverFuzzTests
{
    /// <summary>The most glyphs in a run.</summary>
    private const int MostGlyphs = 10;

    /// <summary>The largest number of an advance, an offset or an anchor.</summary>
    private const int LargestNumber = 500;

    /// <summary>The glyph class of marks.</summary>
    private const int MarkClass = 3;

    /// <summary>The number of glyph classes.</summary>
    private const int ClassCount = 4;

    /// <summary>Verifies every mark ends where its anchor and the advances between it and its base put it, for either direction, and cursive glyphs gain the height of the glyph they join.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyAttachments_AreResolvedLikeAPlainSum()
    {
        var cases = new CaseCount();
        var number = Gen.Int[-LargestNumber, LargestNumber];
        var slot = Gen.Select(number, number, number, number, number, Gen.Enum<AttachKind>(), Gen.Int[0, MostGlyphs], static (advance, across, up, anchorX, anchorY, kind, target) =>
            new Slot(advance, across, up, anchorX, anchorY, kind, target));
        Gen.Select(slot.Array[1, MostGlyphs], Gen.Bool).Sample(
            (slots, rightToLeft) =>
            {
                _ = cases.Add();
                using var buffer = Filled(slots);
                var expected = Expected(slots, rightToLeft);
                PositionResolver.Resolve(buffer, rightToLeft);
                for (var i = 0; i < slots.Length; i++)
                {
                    if (buffer.Positions[i].XOffset != expected[i].XOffset || buffer.Positions[i].YOffset != expected[i].YOffset || buffer.Positions[i].XAdvance != slots[i].Advance)
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies only the marks lose their advance, and every other glyph keeps it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRun_ZeroesTheAdvanceOfMarksOnly()
    {
        var cases = new CaseCount();
        Gen.Select(Gen.Int[0, ClassCount].Array[0, MostGlyphs], Gen.Int[-LargestNumber, LargestNumber]).Sample(
            (classes, advance) =>
            {
                _ = cases.Add();
                using var buffer = new GlyphBuffer(classes.Length);
                foreach (var glyphClass in classes)
                {
                    buffer.Add(new(1, 0, 1) { GlyphClass = glyphClass });
                }

                buffer.BeginPositions();
                foreach (ref var position in buffer.Positions)
                {
                    position.XAdvance = advance;
                }

                PositionResolver.ZeroMarkAdvances(buffer);
                for (var i = 0; i < classes.Length; i++)
                {
                    if (buffer.Positions[i].XAdvance != (classes[i] == MarkClass ? 0 : advance))
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Makes a buffer whose glyphs have the advances, offsets and attachments of some slots; a glyph can only attach to one before it.</summary>
    /// <param name="slots">The slots.</param>
    /// <returns>The buffer, with positions started.</returns>
    private static GlyphBuffer Filled(Slot[] slots)
    {
        var buffer = new GlyphBuffer(slots.Length);
        foreach (var slot in slots)
        {
            buffer.Add(new(1, 0, 1));
        }

        buffer.BeginPositions();
        for (var i = 0; i < slots.Length; i++)
        {
            ref var position = ref buffer.Positions[i];
            position.XAdvance = slots[i].Advance;
            position.XOffset = slots[i].Across;
            position.YOffset = slots[i].Up;
            AttachToEarlier(ref position, slots[i], i);
        }

        return buffer;
    }

    /// <summary>Attaches a position to a glyph before it, when the slot asks for an attachment and there is a glyph before it.</summary>
    /// <param name="position">The position.</param>
    /// <param name="slot">The slot.</param>
    /// <param name="at">The place of the glyph.</param>
    private static void AttachToEarlier(ref GlyphPosition position, Slot slot, int at)
    {
        if (at == 0 || slot.Kind == AttachKind.None)
        {
            return;
        }

        position.Attach = slot.Kind;
        position.AttachTo = slot.Target % at;
        position.AttachX = slot.AnchorX;
        position.AttachY = slot.AnchorY;
    }

    /// <summary>Works out where a mark goes: the anchor from its base, less the advances after the base for left to right, or plus the advances up to the mark for right to left.</summary>
    /// <param name="slots">The slots.</param>
    /// <param name="offsets">The offsets of the glyphs before the mark.</param>
    /// <param name="mark">The place of the mark.</param>
    /// <param name="rightToLeft">Whether the run reads right to left.</param>
    /// <returns>The offsets of the mark.</returns>
    private static Offsets PlaceMark(Slot[] slots, Offsets[] offsets, int mark, bool rightToLeft)
    {
        var target = slots[mark].Target % mark;
        var first = rightToLeft ? target + 1 : target;
        var last = rightToLeft ? mark : mark - 1;
        var distance = 0;
        for (var j = first; j <= last; j++)
        {
            distance += slots[j].Advance;
        }

        var across = offsets[target].XOffset + slots[mark].AnchorX + (rightToLeft ? distance : -distance);
        return new(across, offsets[target].YOffset + slots[mark].AnchorY);
    }

    /// <summary>Works out the offsets the plain way, one glyph after another.</summary>
    /// <param name="slots">The slots.</param>
    /// <param name="rightToLeft">Whether the run reads right to left.</param>
    /// <returns>The resolved offsets of each glyph.</returns>
    private static Offsets[] Expected(Slot[] slots, bool rightToLeft)
    {
        Offsets[] offsets = [.. slots.Select(static slot => new Offsets(slot.Across, slot.Up))];
        for (var i = 1; i < slots.Length; i++)
        {
            var target = slots[i].Target % i;
            switch (slots[i].Kind)
            {
                case AttachKind.Mark:
                {
                    offsets[i] = PlaceMark(slots, offsets, i, rightToLeft);
                    break;
                }

                case AttachKind.Cursive:
                {
                    offsets[i] = offsets[i] with { YOffset = offsets[i].YOffset + slots[i].AnchorY + offsets[target].YOffset };
                    break;
                }

                default:
                {
                    break;
                }
            }
        }

        return offsets;
    }

    /// <summary>The resolved offsets of a glyph.</summary>
    /// <param name="XOffset">The offset across.</param>
    /// <param name="YOffset">The offset up.</param>
    private sealed record Offsets(int XOffset, int YOffset);

    /// <summary>The numbers of one glyph of a run.</summary>
    /// <param name="Advance">The advance.</param>
    /// <param name="Across">The starting offset across.</param>
    /// <param name="Up">The starting offset up.</param>
    /// <param name="AnchorX">The anchor across.</param>
    /// <param name="AnchorY">The anchor up.</param>
    /// <param name="Kind">The kind of attachment.</param>
    /// <param name="Target">A number reduced to the place of the glyph it attaches to.</param>
    private sealed record Slot(int Advance, int Across, int Up, int AnchorX, int AnchorY, AttachKind Kind, int Target);
}
