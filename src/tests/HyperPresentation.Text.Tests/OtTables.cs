// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using CsCheck;

namespace HyperPresentation.Text.Tests;

/// <summary>Writes the OpenType coverage and class tables from plain numbers, byte by byte, so the readers can be checked against tables they did not help to write.</summary>
public static class OtTables
{
    /// <summary>The format number of a table of ranges.</summary>
    private const int RangeFormat = 2;

    /// <summary>The most ranges a generated table holds.</summary>
    private const int MostRanges = 8;

    /// <summary>The longest run of glyphs in one range.</summary>
    private const int MostRun = 20;

    /// <summary>The widest gap between ranges.</summary>
    private const int MostGap = 200;

    /// <summary>The most classes a generated table names.</summary>
    private const int MostClass = 12;

    /// <summary>Gets the most glyph number a table holds.</summary>
    public static int MostGlyph { get; } = 0xFFFF;

    /// <summary>Gets a generator of ranges that do not touch or overlap, in order.</summary>
    public static Gen<GlyphRange[]> Ranges { get; } =
        Gen.Select(Gen.Int[0, MostGap], Gen.Int[0, MostRun], Gen.Int[0, MostClass], static (gap, run, group) => new Step(gap, run, group)).Array[0, MostRanges].Select(Place);

    /// <summary>Writes a coverage table of one glyph list, behind some padding.</summary>
    /// <param name="glyphs">The sorted glyphs.</param>
    /// <param name="padding">The bytes before the table.</param>
    /// <returns>The bytes; the table starts at the padding.</returns>
    public static byte[] CoverageOfGlyphs(int[] glyphs, int padding) => Pad(padding, Words([1, glyphs.Length, .. glyphs]));

    /// <summary>Writes a coverage table of ranges, behind some padding.</summary>
    /// <param name="ranges">The ranges in order; each starts its coverage index after the one before.</param>
    /// <param name="padding">The bytes before the table.</param>
    /// <returns>The bytes; the table starts at the padding.</returns>
    public static byte[] CoverageOfRanges(GlyphRange[] ranges, int padding)
    {
        var words = new List<int> { RangeFormat, ranges.Length };
        var index = 0;
        foreach (var range in ranges)
        {
            words.AddRange([range.First, range.Last, index]);
            index += range.Last - range.First + 1;
        }

        return Pad(padding, Words([.. words]));
    }

    /// <summary>Writes a class table of one start and one array of classes, behind some padding.</summary>
    /// <param name="first">The first glyph.</param>
    /// <param name="classes">The class of each glyph from the first.</param>
    /// <param name="padding">The bytes before the table.</param>
    /// <returns>The bytes; the table starts at the padding.</returns>
    public static byte[] ClassesOfArray(int first, int[] classes, int padding) => Pad(padding, Words([1, first, classes.Length, .. classes]));

    /// <summary>Writes a class table of ranges, each with its class, behind some padding.</summary>
    /// <param name="ranges">The ranges in order; each range's group is its class.</param>
    /// <param name="padding">The bytes before the table.</param>
    /// <returns>The bytes; the table starts at the padding.</returns>
    public static byte[] ClassesOfRanges(GlyphRange[] ranges, int padding)
    {
        var words = new List<int> { RangeFormat, ranges.Length };
        foreach (var range in ranges)
        {
            words.AddRange([range.First, range.Last, range.Group]);
        }

        return Pad(padding, Words([.. words]));
    }

    /// <summary>Writes numbers as big-endian 16-bit words.</summary>
    /// <param name="values">The numbers.</param>
    /// <returns>The bytes.</returns>
    public static byte[] Words(int[] values)
    {
        var bytes = new byte[values.Length * sizeof(ushort)];
        for (var i = 0; i < values.Length; i++)
        {
            BinaryPrimitives.WriteUInt16BigEndian(bytes.AsSpan(i * sizeof(ushort)), (ushort)values[i]);
        }

        return bytes;
    }

    /// <summary>Puts bytes after some filler.</summary>
    /// <param name="padding">The number of filler bytes.</param>
    /// <param name="table">The bytes.</param>
    /// <returns>The filler then the bytes.</returns>
    public static byte[] Pad(int padding, byte[] table) => [.. new byte[padding], .. table];

    /// <summary>Places steps one after the other, so no two ranges touch.</summary>
    /// <param name="steps">The steps.</param>
    /// <returns>The ranges.</returns>
    private static GlyphRange[] Place(Step[] steps)
    {
        var ranges = new List<GlyphRange>();
        var next = 1;
        foreach (var step in steps)
        {
            var first = next + step.Gap + 1;
            var last = Math.Min(first + step.Run, MostGlyph);
            if (first > MostGlyph)
            {
                break;
            }

            ranges.Add(new(first, last, step.Group));
            next = last + 1;
        }

        return [.. ranges];
    }

    /// <summary>A range of glyphs, and the group of the range, which a class table makes its class.</summary>
    /// <param name="First">The first glyph.</param>
    /// <param name="Last">The last glyph.</param>
    /// <param name="Group">The group.</param>
    public sealed record GlyphRange(int First, int Last, int Group);

    /// <summary>One step of placing ranges: a gap, a run of glyphs, and a group.</summary>
    /// <param name="Gap">The glyphs left out before the range.</param>
    /// <param name="Run">The glyphs in the range after its first.</param>
    /// <param name="Group">The group of the range.</param>
    private sealed record Step(int Gap, int Run, int Group);
}
