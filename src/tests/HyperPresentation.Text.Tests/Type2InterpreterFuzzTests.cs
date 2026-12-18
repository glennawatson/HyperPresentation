// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Fonts;

namespace HyperPresentation.Text.Tests;

/// <summary>Runs charstrings that draw polygons, with widths, subroutines and start points, and checks the outline and width against plain arithmetic.</summary>
public sealed class Type2InterpreterFuzzTests
{
    /// <summary>The most lines in a polygon.</summary>
    private const int MostLines = 6;

    /// <summary>The largest coordinate, step or width.</summary>
    private const int Largest = 500;

    /// <summary>The first subroutine count that takes the medium bias.</summary>
    private const int FirstMedium = 1240;

    /// <summary>The first subroutine count that takes the large bias.</summary>
    private const int FirstLarge = 33_900;

    /// <summary>The bias of a small count of subroutines.</summary>
    private const int SmallBias = 107;

    /// <summary>The bias of a medium count of subroutines.</summary>
    private const int MediumBias = 1131;

    /// <summary>The bias of a large count of subroutines.</summary>
    private const int LargeBias = 32_768;

    /// <summary>The generator of the lines of a polygon, each relative to the point before it.</summary>
    private static readonly Gen<Step[]> Lines = Gen.Select(Gen.Int[-Largest, Largest], Gen.Int[-Largest, Largest], static (across, up) => new Step(across, up)).Array[1, MostLines];

    /// <summary>Verifies the subroutine bias is the one the format gives for a count, at and either side of each limit.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyCount_HasTheBiasOfItsSize()
    {
        var cases = new CaseCount();
        Gen.Frequency(
            (FuzzCounts.Common, Gen.Int[0, ushort.MaxValue]),
            (FuzzCounts.Common, Gen.Int[FirstMedium - 1, FirstMedium + 1]),
            (FuzzCounts.Common, Gen.Int[FirstLarge - 1, FirstLarge + 1]),
            (FuzzCounts.Rare, Gen.Int[int.MinValue, int.MaxValue])).Sample(
            count =>
            {
                _ = cases.Add();
                return Type2Interpreter.Bias(count) == ExpectedBias(count);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a polygon is drawn from the start point with the steps written, a width written before the move is read from the nominal width, and no width gives the default.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task APolygon_IsDrawnFromTheStartWithItsWidth()
    {
        var cases = new CaseCount();
        var number = Gen.Int[-Largest, Largest];
        Gen.Select(Lines, number, number, number, number, Gen.Bool, Gen.Int[0, Largest], Gen.Int[0, Largest]).Sample(
            (lines, startX, startY, x, y, hasWidth, defaultWidth, nominalWidth) =>
            {
                _ = cases.Add();
                var width = hasWidth ? Largest - nominalWidth : 0;
                var program = $"{(hasWidth ? $"{width} " : string.Empty)}{x} {y} rmoveto {Operators(lines)} endchar";
                var run = Run(CharstringEncoder.Parse(program), [], startX, startY, new(default, defaultWidth, nominalWidth), widthOnly: false);
                var expected = Polygon(startX + x, startY + y, lines);
                return run.Events.SequenceEqual(expected) && FuzzFloats.Near(run.Width, hasWidth ? nominalWidth + width : defaultWidth);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a run that stops at the width draws no line and gives the width the full run gives.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AWidthOnlyRun_GivesTheSameWidthAndNoLines()
    {
        var cases = new CaseCount();
        Gen.Select(Lines, Gen.Int[-Largest, Largest], Gen.Bool, Gen.Int[0, Largest], Gen.Int[0, Largest]).Sample(
            (lines, width, hasWidth, defaultWidth, nominalWidth) =>
            {
                _ = cases.Add();
                var program = $"{(hasWidth ? $"{width} " : string.Empty)}0 0 rmoveto {Operators(lines)} endchar";
                var charstring = CharstringEncoder.Parse(program);
                var priv = new CffPrivate(default, defaultWidth, nominalWidth);
                var full = Run(charstring, [], 0, 0, priv, widthOnly: false);
                var only = Run(charstring, [], 0, 0, priv, widthOnly: true);
                return only.Events.TrueForAll(static command => command[0] is 'M' or 'Z') && FuzzFloats.Near(only.Width, full.Width) && full.Events.Count > only.Events.Count;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a polygon drawn by a local subroutine is the polygon drawn inline, whichever subroutine of several holds it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task ASubroutine_DrawsWhatItsLinesDraw()
    {
        var cases = new CaseCount();
        Gen.Select(Lines, Gen.Int[1, MostLines], Gen.Int[0, MostLines], Gen.Int[-Largest, Largest]).Sample(
            (lines, count, pick, x) =>
            {
                _ = cases.Add();
                var place = pick % count;
                var body = $"{Operators(lines)} return";
                byte[][] subrs = [.. Enumerable.Range(0, count).Select(index => CharstringEncoder.Parse(index == place ? body : "return"))];
                var data = CffFontBuilder.Index(subrs);
                var index = CffIndex.Read(data, 0, out _);
                var charstring = CharstringEncoder.Parse($"{x} 0 rmoveto {place - SmallBias} callsubr endchar");
                var run = Run(charstring, data, 0, 0, new(index, 0, 0), widthOnly: false);
                return run.Events.SequenceEqual(Polygon(x, 0, lines));
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Gets the bias the format gives a count of subroutines.</summary>
    /// <param name="count">The count.</param>
    /// <returns>The bias.</returns>
    private static int ExpectedBias(int count)
    {
        if (count < FirstMedium)
        {
            return SmallBias;
        }

        return count < FirstLarge ? MediumBias : LargeBias;
    }

    /// <summary>Writes the lines of a polygon as charstring operators.</summary>
    /// <param name="lines">The lines.</param>
    /// <returns>The operators.</returns>
    private static string Operators(Step[] lines) => string.Join(' ', lines.Select(static line => $"{line.Across} {line.Up} rlineto"));

    /// <summary>Runs a charstring and records what it drew and the width it gave.</summary>
    /// <param name="charstring">The charstring.</param>
    /// <param name="data">The data the subroutine index is read from.</param>
    /// <param name="startX">The start across.</param>
    /// <param name="startY">The start up.</param>
    /// <param name="priv">The subroutines and widths.</param>
    /// <param name="widthOnly">Whether to stop at the width.</param>
    /// <returns>The outline commands and the width.</returns>
    private static Ran Run(byte[] charstring, byte[] data, float startX, float startY, CffPrivate priv, bool widthOnly)
    {
        Span<float> scratch = stackalloc float[CharstringLimits.ScratchSize];
        var sink = new RecordingOutlineSink();
        var interpreter = new Type2Interpreter(data, default, priv, widthOnly, scratch);
        interpreter.Run(charstring, startX, startY, ref sink);
        return new(sink.Events, interpreter.Outcome.Width);
    }

    /// <summary>Lists the commands a polygon is drawn with.</summary>
    /// <param name="x">The first point across.</param>
    /// <param name="y">The first point up.</param>
    /// <param name="lines">The lines, relative to the point before.</param>
    /// <returns>The commands.</returns>
    private static List<string> Polygon(int x, int y, Step[] lines)
    {
        var commands = new List<string> { Format('M', x, y) };
        foreach (var line in lines)
        {
            x += line.Across;
            y += line.Up;
            commands.Add(Format('L', x, y));
        }

        commands.Add("Z");
        return commands;
    }

    /// <summary>Formats a command.</summary>
    /// <param name="code">The command letter.</param>
    /// <param name="x">The point across.</param>
    /// <param name="y">The point up.</param>
    /// <returns>The text.</returns>
    private static string Format(char code, int x, int y) => $"{code} {x.ToString(CultureInfo.InvariantCulture)} {y.ToString(CultureInfo.InvariantCulture)}";

    /// <summary>A line of a polygon, relative to the point before it.</summary>
    /// <param name="Across">The step across.</param>
    /// <param name="Up">The step up.</param>
    private sealed record Step(int Across, int Up);

    /// <summary>What a run drew and the width it gave.</summary>
    /// <param name="Events">The commands.</param>
    /// <param name="Width">The width.</param>
    private sealed record Ran(List<string> Events, float Width);
}
