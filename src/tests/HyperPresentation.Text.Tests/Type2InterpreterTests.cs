// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using HyperPresentation.Text.Fonts;

namespace HyperPresentation.Text.Tests;

/// <summary>Checks that Type 2 charstrings draw the outlines and report the widths the CFF specification gives.</summary>
public sealed class Type2InterpreterTests
{
    /// <summary>The default width the runs use.</summary>
    private const float DefaultWidth = 50;

    /// <summary>The nominal width the runs use.</summary>
    private const float NominalWidth = 100;

    /// <summary>The width a charstring gives with an explicit width operand of 7.</summary>
    private const float ExplicitWidth = 107;

    /// <summary>The commands a run leaves besides its move and close: none, one move and one close.</summary>
    private const int FrameCommands = 2;

    /// <summary>The move to the origin that opens a drawn run.</summary>
    private const string OriginMove = "0 0 rmoveto ";

    /// <summary>The end of every drawn run.</summary>
    private const string EndChar = " endchar";

    /// <summary>The x a run starts from in the start point test.</summary>
    private const float StartX = 10;

    /// <summary>The y a run starts from in the start point test.</summary>
    private const float StartY = 20;

    /// <summary>The values in one point.</summary>
    private const int PointSize = 2;

    /// <summary>Verifies that every operand form is read, and that moves start, close and reopen contours.</summary>
    /// <param name="program">The charstring program.</param>
    /// <param name="expected">The commands drawn.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("5 300 rmoveto endchar", "M 5 300|Z")]
    [Arguments("-300 1000 rmoveto endchar", "M -300 1000|Z")]
    [Arguments("-2000 2000 rmoveto endchar", "M -2000 2000|Z")]
    [Arguments("-100 100 rmoveto endchar", "M -100 100|Z")]
    [Arguments("1.5 -2.25 rmoveto endchar", "M 1.5 -2.25|Z")]
    [Arguments("1 2 rmoveto raw:1C01", "M 1 2|Z")]
    [Arguments("1 2 rmoveto 3 4 rlineto 5 6 rmoveto endchar", "M 1 2|L 4 6|Z|M 9 12|Z")]
    [Arguments("5 hmoveto endchar", "M 5 0|Z")]
    [Arguments("7 vmoveto endchar", "M 0 7|Z")]
    [Arguments("0 0 rmoveto return 5 5 rlineto", "M 0 0|Z")]
    [Arguments("1 2 reserved 3 4 rmoveto endchar", "M 3 4|Z")]
    [Arguments("10 20 rlineto", "M 0 0|L 10 20|Z")]
    [Arguments("10 20 hstemhm 30 40 hintmask raw:E0 0 0 rmoveto endchar", "M 0 0|Z")]
    [Arguments("1 2 3 4 5 6 7 8 9 10 11 12 13 14 15 16 17 18 vstemhm cntrmask raw:E0E0 0 0 rmoveto endchar", "M 0 0|Z")]
    [Arguments("10 20 hstem hintmask", "")]
    public async Task Programs_DrawTheOutline(string program, string expected) =>
        await Assert.That(Join(Run(CharstringEncoder.Parse(program)))).IsEqualTo(expected);

    /// <summary>Verifies the subroutine bias for each size class.</summary>
    /// <param name="count">The subroutine count.</param>
    /// <param name="expected">The bias.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0, 107)]
    [Arguments(1239, 107)]
    [Arguments(1240, 1131)]
    [Arguments(33_899, 1131)]
    [Arguments(33_900, 32_768)]
    public async Task Bias_FollowsTheSubroutineCount(int count, int expected) =>
        await Assert.That(Type2Interpreter.Bias(count)).IsEqualTo(expected);

    /// <summary>Verifies the line, curve and flex operators, including short operand lists that draw less.</summary>
    /// <param name="program">The program, run after a move to the origin.</param>
    /// <param name="expected">The commands drawn between the move and the close.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("10 20 30 hlineto", "L 10 0|L 10 20|L 40 20")]
    [Arguments("10 20 30 vlineto", "L 0 10|L 20 10|L 20 40")]
    [Arguments("1 2 3 rlineto", "L 1 2")]
    [Arguments("1 2 3 4 rlineto", "L 1 2|L 4 6")]
    [Arguments("1 2 3 4 5 6 7 8 9 10 11 12 13 rrcurveto", "C 1 2 4 6 9 12|C 16 20 25 30 36 42")]
    [Arguments("1 2 3 4 5 6 7 8 rcurveline", "C 1 2 4 6 9 12|L 16 20")]
    [Arguments("1 2 3 4 5 6 rcurveline", "L 1 2")]
    [Arguments("1 rcurveline", "")]
    [Arguments("1 2 3 4 5 6 7 8 rlinecurve", "L 1 2|C 4 6 9 12 16 20")]
    [Arguments("1 2 3 4 5 6 rlinecurve", "C 1 2 4 6 9 12")]
    [Arguments("1 2 rlinecurve", "")]
    [Arguments("1 2 3 4 hhcurveto", "C 1 0 3 3 7 3")]
    [Arguments("9 1 2 3 4 hhcurveto", "C 1 9 3 12 7 12")]
    [Arguments("1 2 3 4 vvcurveto", "C 0 1 2 4 2 8")]
    [Arguments("9 1 2 3 4 vvcurveto", "C 9 1 11 4 11 8")]
    [Arguments("9 1 2 3 4 1 2 3 4 vvcurveto", "C 9 1 11 4 11 8|C 11 9 13 12 13 16")]
    [Arguments("1 2 3 4 hvcurveto", "C 1 0 3 3 3 7")]
    [Arguments("1 2 3 4 5 hvcurveto", "C 1 0 3 3 8 7")]
    [Arguments("1 2 3 4 5 6 7 8 hvcurveto", "C 1 0 3 3 3 7|C 3 12 9 19 17 19")]
    [Arguments("1 2 3 4 5 6 7 8 9 hvcurveto", "C 1 0 3 3 3 7|C 3 12 9 19 17 28")]
    [Arguments("1 2 3 4 vhcurveto", "C 0 1 2 4 6 4")]
    [Arguments("1 2 3 4 5 6 7 8 9 10 11 12 13 flex", "C 1 2 4 6 9 12|C 16 20 25 30 36 42")]
    [Arguments("1 2 3 4 5 6 7 hflex", "C 1 0 3 3 7 3|C 12 3 18 0 25 0")]
    [Arguments("1 2 3 4 5 6 7 8 9 hflex1", "C 1 2 4 6 9 6|C 15 6 22 14 31 0")]
    [Arguments("1 2 3 4 5 6 7 8 9 10 11 flex1", "C 1 2 4 6 9 12|C 16 20 25 30 0 41")]
    [Arguments("1 2 3 4 5 6 7 8 30 10 11 flex1", "C 1 2 4 6 9 12|C 16 20 46 30 57 0")]
    [Arguments("1 2 3 4 5 6 7 8 9 10 11 12 flex", "")]
    [Arguments("1 2 3 4 5 6 hflex", "")]
    [Arguments("1 2 3 4 5 6 7 8 hflex1", "")]
    [Arguments("1 2 3 4 5 6 7 8 9 10 flex1", "")]
    public async Task Paths_DrawFromTheCurrentPoint(string program, string expected) =>
        await Assert.That(Draw(program)).IsEqualTo(expected);

    /// <summary>Verifies that every operator leaves the stack it should: arithmetic, logic, stack and storage.</summary>
    /// <param name="program">The program, which leaves an even number of values.</param>
    /// <param name="expected">The values left on the stack.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("3 4 add 0", "7 0")]
    [Arguments("10 4 sub 0", "6 0")]
    [Arguments("3 4 mul 0", "12 0")]
    [Arguments("9 3 div 0", "3 0")]
    [Arguments("9 0 div 0", "0 0")]
    [Arguments("1 1 and 0", "1 0")]
    [Arguments("1 0 and 0", "0 0")]
    [Arguments("0 1 and 0", "0 0")]
    [Arguments("2 0 or 0", "1 0")]
    [Arguments("0 2 or 0", "1 0")]
    [Arguments("0 0 or 0", "0 0")]
    [Arguments("5 5 eq 0", "1 0")]
    [Arguments("5 6 eq 0", "0 0")]
    [Arguments("0 not 0", "1 0")]
    [Arguments("5 not 0", "0 0")]
    [Arguments("-5 abs 0", "5 0")]
    [Arguments("5 neg 0", "-5 0")]
    [Arguments("16 sqrt 0", "4 0")]
    [Arguments("-4 sqrt 0", "0 0")]
    [Arguments("1 2 exch", "2 1")]
    [Arguments("5 add 1", "5 1")]
    [Arguments("abs 1 2", "1 2")]
    [Arguments("1 2 3 drop", "1 2")]
    [Arguments("drop 1 2", "1 2")]
    [Arguments("5 dup", "5 5")]
    [Arguments("dup 7", "0 7")]
    [Arguments("random 0", "0.5 0")]
    [Arguments("10 20 30 1 index", "10 20 30 20")]
    [Arguments("10 20 30 0 index", "10 20 30 30")]
    [Arguments("10 20 30 -2 index", "10 20 30 30")]
    [Arguments("10 20 30 5 index", "10 20 30 0")]
    [Arguments("index 1 2", "1 2")]
    [Arguments("0 1 2 3 3 1 roll", "0 3 1 2")]
    [Arguments("0 1 2 3 3 -1 roll", "0 2 3 1")]
    [Arguments("1 2 5 0 roll", "1 2")]
    [Arguments("1 2 0 1 roll", "1 2")]
    [Arguments("3 roll 1 2", "1 2")]
    [Arguments("7 3 put 3 get 0", "7 0")]
    [Arguments("5 get 0", "0 0")]
    [Arguments("99 get 0", "0 0")]
    [Arguments("7 99 put 1 2", "1 2")]
    [Arguments("7 -1 put 1 2", "1 2")]
    [Arguments("5 put 1 2", "1 2")]
    [Arguments("get 1 2", "1 2")]
    [Arguments("10 20 1 2 ifelse 0", "10 0")]
    [Arguments("10 20 2 1 ifelse 0", "20 0")]
    [Arguments("1 2 3 ifelse 4 5", "4 5")]
    [Arguments("1 2 dotsection 3 4", "3 4")]
    [Arguments("1 2 escape-unknown 3 4", "3 4")]
    [Arguments("1 2 reserved 3 4", "3 4")]
    public async Task Operators_LeaveTheResult(string program, string expected) =>
        await Assert.That(Stack(program)).IsEqualTo(expected);

    /// <summary>Verifies that a run starts from the point it is given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Run_StartsFromTheGivenPoint() =>
        await Assert.That(RunFrom(CharstringEncoder.Parse("1 2 rmoveto endchar"), StartX, StartY)).IsEqualTo("M 11 22|Z");

    /// <summary>Verifies that the argument stack drops operands beyond its depth instead of overflowing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Stack_Overflow_DropsTheExtraOperands()
    {
        var operands = string.Join(' ', Enumerable.Repeat("1", CharstringLimits.StackDepth + 1));
        var run = Run(CharstringEncoder.Parse($"{OriginMove}{operands} rlineto"));

        await Assert.That(run.Events.Count(static line => line[0] == 'L')).IsEqualTo(CharstringLimits.StackDepth / PointSize);
    }

    /// <summary>Verifies the width that stems, moves and endchar carry, and the accented-character form of endchar.</summary>
    /// <param name="program">The program.</param>
    /// <param name="width">The expected width.</param>
    /// <param name="seac">Whether an accented character is requested.</param>
    /// <param name="accentX">The accent x.</param>
    /// <param name="accentY">The accent y.</param>
    /// <param name="baseCode">The base character code.</param>
    /// <param name="accentCode">The accent character code.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("7 10 20 hstem endchar", 107F, false, 0F, 0F, 0, 0)]
    [Arguments("10 20 hstem endchar", 50F, false, 0F, 0F, 0, 0)]
    [Arguments("7 10 20 hstem 1 2 vstem endchar", 107F, false, 0F, 0F, 0, 0)]
    [Arguments("3 1 2 rmoveto endchar", 103F, false, 0F, 0F, 0, 0)]
    [Arguments("3 5 hmoveto endchar", 103F, false, 0F, 0F, 0, 0)]
    [Arguments("3 5 vmoveto endchar", 103F, false, 0F, 0F, 0, 0)]
    [Arguments("5 hmoveto endchar", 50F, false, 0F, 0F, 0, 0)]
    [Arguments("endchar", 50F, false, 0F, 0F, 0, 0)]
    [Arguments("7 endchar", 107F, false, 0F, 0F, 0, 0)]
    [Arguments("10 20 65 66 endchar", 50F, true, 10F, 20F, 65, 66)]
    [Arguments("7 10 20 65 66 endchar", 107F, true, 10F, 20F, 65, 66)]
    public async Task Outcome_ReportsWidthAndAccent(string program, float width, bool seac, float accentX, float accentY, int baseCode, int accentCode)
    {
        var run = Run(CharstringEncoder.Parse(program));

        await Assert.That(run.Outcome).IsEqualTo(new(width, seac, accentX, accentY, baseCode, accentCode));
    }

    /// <summary>Verifies that a width-only run stops at the first operator that carries the width.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WidthOnly_StopsOnceTheWidthIsKnown()
    {
        var run = Run(CharstringEncoder.Parse("7 10 20 hstem 0 0 rmoveto 1 1 rlineto endchar"), true);

        await Assert.That(run.Outcome.Width).IsEqualTo(ExplicitWidth);
        await Assert.That(run.Events.Count).IsEqualTo(0);
    }

    /// <summary>Verifies that local and global subroutines run, return, and share the stack with the caller.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Subroutines_LocalAndGlobal_RunAndReturn()
    {
        var spec = CffFontSpec.WithSubrs(
            "0 0 rmoveto -107 callsubr -107 callgsubr 5 5 rlineto endchar",
            ["30 40 rlineto"],
            ["10 20 rlineto return 99 99 rlineto"]);

        await Assert.That(Decode(spec)).IsEqualTo("M 0 0|L 10 20|L 40 60|L 45 65|Z");
    }

    /// <summary>Verifies that a subroutine call to an empty or missing subroutine, or with no operand, does nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Subroutines_EmptyOrMissing_DoNothing()
    {
        var spec = CffFontSpec.WithSubrs(
            "0 0 rmoveto callsubr -107 callsubr 50 callsubr 5 5 rlineto endchar",
            [],
            [string.Empty]);

        await Assert.That(Decode(spec)).IsEqualTo("M 0 0|L 5 5|Z");
    }

    /// <summary>Verifies that endchar inside a subroutine ends the whole charstring.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Subroutines_EndCharInside_EndsTheRun()
    {
        var spec = CffFontSpec.WithSubrs("0 0 rmoveto -107 callsubr 5 5 rlineto", [], ["endchar"]);

        await Assert.That(Decode(spec)).IsEqualTo("M 0 0|Z");
    }

    /// <summary>Verifies that a subroutine that calls itself stops at the depth limit.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Subroutines_Recursion_StopsAtTheDepthLimit()
    {
        var spec = CffFontSpec.WithSubrs(
            "0 0 rmoveto -107 callsubr endchar",
            [],
            ["1 1 rlineto -107 callsubr"]);

        var lines = Decode(spec).Split('|').Count(static line => line[0] == 'L');

        await Assert.That(lines).IsEqualTo(CharstringLimits.MaxSubrDepth);
    }

    /// <summary>Joins a run's events into one line.</summary>
    /// <param name="run">The run.</param>
    /// <returns>The events joined with a bar.</returns>
    private static string Join(RunResult run) => string.Join('|', run.Events);

    /// <summary>Runs a program after a move to the origin and returns the commands between the move and the close.</summary>
    /// <param name="program">The program, without its endchar.</param>
    /// <returns>The commands joined with a bar.</returns>
    private static string Draw(string program)
    {
        var events = Run(CharstringEncoder.Parse($"{OriginMove}{program}{EndChar}")).Events;
        return string.Join('|', events.Skip(1).Take(events.Count - FrameCommands));
    }

    /// <summary>Runs a program, then draws the stack it left with rlineto and reads the stack back from the lines.</summary>
    /// <param name="program">The program, which leaves an even number of values.</param>
    /// <returns>The stack values separated by spaces.</returns>
    private static string Stack(string program)
    {
        var events = Run(CharstringEncoder.Parse($"{OriginMove}{program} rlineto")).Events;
        var values = new List<string>();
        float x = 0;
        float y = 0;
        foreach (var line in events.Where(static line => line[0] == 'L'))
        {
            var parts = line.Split(' ');
            var nextX = float.Parse(parts[1], CultureInfo.InvariantCulture);
            var nextY = float.Parse(parts[^1], CultureInfo.InvariantCulture);
            values.Add((nextX - x).ToString(CultureInfo.InvariantCulture));
            values.Add((nextY - y).ToString(CultureInfo.InvariantCulture));
            x = nextX;
            y = nextY;
        }

        return string.Join(' ', values);
    }

    /// <summary>Runs a charstring that uses no subroutines, to completion.</summary>
    /// <param name="charstring">The charstring.</param>
    /// <returns>What it drew and measured.</returns>
    private static RunResult Run(byte[] charstring) => Run(charstring, false);

    /// <summary>Runs a charstring that uses no subroutines.</summary>
    /// <param name="charstring">The charstring.</param>
    /// <param name="widthOnly">Whether to stop once the width is known.</param>
    /// <returns>What it drew and measured.</returns>
    private static RunResult Run(byte[] charstring, bool widthOnly)
    {
        var sink = new RecordingOutlineSink();
        Span<float> scratch = stackalloc float[CharstringLimits.ScratchSize];
        var interpreter = new Type2Interpreter([], default, new CffPrivate(default, DefaultWidth, NominalWidth), widthOnly, scratch);
        interpreter.Run(charstring, 0, 0, ref sink);
        return new(sink.Events, interpreter.Outcome);
    }

    /// <summary>Runs a charstring from a start point.</summary>
    /// <param name="charstring">The charstring.</param>
    /// <param name="startX">The start x.</param>
    /// <param name="startY">The start y.</param>
    /// <returns>The commands joined with a bar.</returns>
    private static string RunFrom(byte[] charstring, float startX, float startY)
    {
        var sink = new RecordingOutlineSink();
        Span<float> scratch = stackalloc float[CharstringLimits.ScratchSize];
        var interpreter = new Type2Interpreter([], default, new CffPrivate(default, 0, 0), false, scratch);
        interpreter.Run(charstring, startX, startY, ref sink);
        return string.Join('|', sink.Events);
    }

    /// <summary>Builds a font from a spec and decodes its first glyph.</summary>
    /// <param name="spec">The font.</param>
    /// <returns>The glyph's commands joined with a bar.</returns>
    private static string Decode(CffFontSpec spec)
    {
        var parsed = CffProgram.TryParse(CffFontBuilder.Build(spec), out var program);
        var sink = new RecordingOutlineSink();
        if (parsed)
        {
            program!.DecodeGlyph(0, ref sink);
        }

        return string.Join('|', sink.Events);
    }

    /// <summary>What a run drew and measured.</summary>
    /// <param name="Events">The outline commands.</param>
    /// <param name="Outcome">The width and accent request.</param>
    private sealed record RunResult(List<string> Events, CharstringOutcome Outcome);
}
