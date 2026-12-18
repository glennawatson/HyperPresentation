// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Fonts;

namespace HyperPresentation.Text.Tests;

/// <summary>Builds CFF fonts of polygons, widths, boxes and matrices, and checks the program reads back what was written, and refuses anything that is no font.</summary>
public sealed class CffProgramFuzzTests
{
    /// <summary>The most glyphs in a font.</summary>
    private const int MostGlyphs = 4;

    /// <summary>The most lines in a glyph.</summary>
    private const int MostLines = 5;

    /// <summary>The largest coordinate or width.</summary>
    private const int Largest = 1000;

    /// <summary>The most bytes of data that is no font.</summary>
    private const int MostBytes = 64;

    /// <summary>The units per em the matrix tests use, each a size whose matrix is a short decimal.</summary>
    private static readonly int[] EmSizes = [100, 250, 500, 1000, 2000, 4000];

    /// <summary>The generator of a glyph.</summary>
    private static readonly Gen<Glyph> Glyphs = Gen.Select(
        Gen.Bool,
        Gen.Int[0, Largest],
        Gen.Int[-Largest, Largest],
        Gen.Int[-Largest, Largest],
        Gen.Select(Gen.Int[-Largest, Largest], Gen.Int[-Largest, Largest], static (across, up) => new Line(across, up)).Array[1, MostLines],
        static (hasWidth, width, x, y, lines) => new Glyph(hasWidth, width, x, y, lines));

    /// <summary>Verifies every glyph of a font draws as the polygon it was written as, and has the width it was given or the default, and a glyph that is not there has neither.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyGlyphs_DrawAndMeasureAsWritten()
    {
        var cases = new CaseCount();
        Gen.Select(Glyphs.Array[1, MostGlyphs], Gen.Int[0, Largest], Gen.Int[0, Largest], Gen.Int[1, MostGlyphs]).Sample(
            (glyphs, defaultWidth, nominalWidth, past) =>
            {
                _ = cases.Add();
                var spec = CffFontSpec.Simple(defaultWidth, nominalWidth, [.. glyphs.Select(static glyph => glyph.Program)]);
                var ok = CffProgram.TryParse(CffFontBuilder.Build(spec), out var program) && program.GlyphCount == glyphs.Length && !program.IsCidKeyed;
                for (var i = 0; ok && i < glyphs.Length; i++)
                {
                    var expectedWidth = glyphs[i].HasWidth ? nominalWidth + glyphs[i].Width : defaultWidth;
                    ok = Draw(program!, i).SequenceEqual(glyphs[i].Events) && FuzzFloats.Near(program!.GetAdvanceWidth(i), expectedWidth);
                }

                var missing = glyphs.Length + past;
                return ok && Draw(program!, missing).Count == 0 && Draw(program!, -past).Count == 0 && program!.GetAdvanceWidth(missing) == 0;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies the box a font gives is read back with its edges put in order, and the matrix gives the units per em it makes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyBoxAndMatrix_AreReadBack()
    {
        var cases = new CaseCount();
        var edge = Gen.Int[-Largest, Largest];
        Gen.Select(edge, edge, edge, edge, Gen.Int[0, EmSizes.Length - 1], Gen.Bool).Sample(
            (left, bottom, right, top, pick, cid) =>
            {
                _ = cases.Add();
                var scale = (1M / EmSizes[pick]).ToString(CultureInfo.InvariantCulture);
                var dictionary = CffFontBuilder.Dict($"{left} {bottom} {right} {top} bbox {scale} 0 0 {scale} 0 0 matrix");
                var spec = CffFontSpec.Simple("endchar") with { TopExtras = dictionary, IsCid = cid };
                var parsed = CffProgram.TryParse(CffFontBuilder.Build(spec), out var program);
                return parsed && program!.IsCidKeyed == cid && program.BoundingBox == Ordered(left, bottom, right, top) && FuzzFloats.Near(program.UnitsPerEm, EmSizes[pick]);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies data that does not start as version one is refused, and any bytes are refused, or read to a font with a glyph, or fail as a bad font.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyBytes_AreNoFontOrAFontOrABadFont()
    {
        var cases = new CaseCount();
        Gen.Select(Gen.Byte.Array[0, MostBytes], Gen.Byte).Sample(
            (bytes, first) =>
            {
                _ = cases.Add();
                var other = bytes.Length > 0 && bytes[0] != 1;
                return ParsesOrFailsAsBadFont(bytes, other) && ParsesOrFailsAsBadFont([first, .. bytes], first != 1);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Makes a box from two corners, the edges put in order.</summary>
    /// <param name="left">The first corner across.</param>
    /// <param name="bottom">The first corner up.</param>
    /// <param name="right">The second corner across.</param>
    /// <param name="top">The second corner up.</param>
    /// <returns>The box.</returns>
    private static FontBounds Ordered(int left, int bottom, int right, int top) =>
        new(Math.Min(left, right), Math.Min(bottom, top), Math.Max(left, right), Math.Max(bottom, top));

    /// <summary>Reads data as a font and checks the answer is allowed.</summary>
    /// <param name="bytes">The data.</param>
    /// <param name="mustRefuse">Whether the data must be refused because it starts with another version.</param>
    /// <returns><see langword="true"/> when it was refused, read as a font, or failed as a bad font as the data allows.</returns>
    private static bool ParsesOrFailsAsBadFont(byte[] bytes, bool mustRefuse)
    {
        try
        {
            return !CffProgram.TryParse(bytes, out var program) || (!mustRefuse && program.GlyphCount > 0 && float.IsFinite(program.UnitsPerEm));
        }
        catch (FontFormatException)
        {
            return !mustRefuse;
        }
    }

    /// <summary>Draws a glyph and lists the commands.</summary>
    /// <param name="program">The font.</param>
    /// <param name="glyph">The glyph.</param>
    /// <returns>The commands.</returns>
    private static List<string> Draw(CffProgram program, int glyph)
    {
        var sink = new RecordingOutlineSink();
        program.DecodeGlyph(glyph, ref sink);
        return sink.Events;
    }

    /// <summary>A line of a glyph, relative to the point before it.</summary>
    /// <param name="Across">The step across.</param>
    /// <param name="Up">The step up.</param>
    private sealed record Line(int Across, int Up);

    /// <summary>A glyph: where it starts, the lines it draws, and a width when it gives one.</summary>
    /// <param name="HasWidth">Whether the glyph gives a width.</param>
    /// <param name="Width">The width, relative to the nominal width.</param>
    /// <param name="X">Where the outline starts across.</param>
    /// <param name="Y">Where the outline starts up.</param>
    /// <param name="Lines">The lines.</param>
    private sealed record Glyph(bool HasWidth, int Width, int X, int Y, Line[] Lines)
    {
        /// <summary>Gets the charstring that draws the glyph.</summary>
        public string Program =>
            $"{(HasWidth ? $"{Width} " : string.Empty)}{X} {Y} rmoveto {string.Join(' ', Lines.Select(static line => $"{line.Across} {line.Up} rlineto"))} endchar";

        /// <summary>Gets the commands the glyph is drawn with.</summary>
        public List<string> Events
        {
            get
            {
                var x = X;
                var y = Y;
                var events = new List<string> { Format('M', x, y) };
                foreach (var line in Lines)
                {
                    x += line.Across;
                    y += line.Up;
                    events.Add(Format('L', x, y));
                }

                events.Add("Z");
                return events;
            }
        }

        /// <summary>Formats a command.</summary>
        /// <param name="code">The command letter.</param>
        /// <param name="x">The point across.</param>
        /// <param name="y">The point up.</param>
        /// <returns>The text.</returns>
        private static string Format(char code, int x, int y) => $"{code} {x.ToString(CultureInfo.InvariantCulture)} {y.ToString(CultureInfo.InvariantCulture)}";
    }
}
