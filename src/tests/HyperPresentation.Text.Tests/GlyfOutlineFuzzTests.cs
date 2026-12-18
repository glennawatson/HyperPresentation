// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Fonts;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives the glyph decoder polygons it must draw exactly, and bytes and contour counts it must read or leave without a crash.</summary>
public sealed class GlyfOutlineFuzzTests
{
    /// <summary>The most points in a polygon: more than the decoder keeps on the stack for some of them.</summary>
    private const int MostPoints = 300;

    /// <summary>The fewest points in a polygon.</summary>
    private const int FewestPoints = 3;

    /// <summary>The largest step between two points of a polygon.</summary>
    private const int LargestStep = 2000;

    /// <summary>The flag of an on-curve point read with long coordinates.</summary>
    private const byte OnCurveLong = 0x01;

    /// <summary>The most bytes of a record.</summary>
    private const int MostBytes = 120;

    /// <summary>The largest contour count tried.</summary>
    private const int MostContours = 6;

    /// <summary>The size of the header of a glyph: the count and the box.</summary>
    private const int HeaderBytes = 10;

    /// <summary>The number of bits of a byte.</summary>
    private const int BitsInByte = 8;

    /// <summary>The generator of the steps from one point to the next.</summary>
    private static readonly Gen<Step[]> Polygons =
        Gen.Select(Gen.Int[-LargestStep, LargestStep], Gen.Int[-LargestStep, LargestStep], static (across, up) => new Step(across, up)).Array[FewestPoints, MostPoints];

    /// <summary>Verifies a polygon of on-curve points is drawn as a move to its first point, a line to each of the others, a line back, and a close.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyPolygonOfOnCurvePoints_IsDrawnPointByPoint()
    {
        var cases = new CaseCount();
        Polygons.Sample(
            steps =>
            {
                _ = cases.Add();
                var sink = new RecordingOutlineSink();
                GlyfOutline.DecodeSimple(Record(steps), 1, FontMatrix.Identity, ref sink);
                return sink.Events.SequenceEqual(Expected(steps));
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies any bytes with any contour count are read without a crash, draw nothing for a count that is not positive, and draw whole contours, each one a move to a close.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyBytes_AreDrawnAsWholeContoursOrNothing()
    {
        var cases = new CaseCount();
        Gen.Select(Gen.Byte.Array[0, MostBytes], Gen.Int[-MostContours, MostContours]).Sample(
            (bytes, contours) =>
            {
                _ = cases.Add();
                var sink = new RecordingOutlineSink();
                GlyfOutline.DecodeSimple(bytes, contours, FontMatrix.Identity, ref sink);
                return (contours > 0 || sink.Events.Count == 0) && WholeContours(sink.Events);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a damaged polygon record is read without a crash, and what it draws is whole contours.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task ADamagedPolygon_IsDrawnAsWholeContoursOrNothing()
    {
        var cases = new CaseCount();
        DamagedBytes.Of(Polygons.Select(Record)).Sample(
            bytes =>
            {
                _ = cases.Add();
                var sink = new RecordingOutlineSink();
                GlyfOutline.DecodeSimple(bytes, 1, FontMatrix.Identity, ref sink);
                return WholeContours(sink.Events);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies the header size is the bytes of the count and the box.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HeaderSize_IsTheCountAndTheBox() => await Assert.That(GlyfOutline.HeaderSize).IsEqualTo(HeaderBytes);

    /// <summary>Builds the record of a single contour of on-curve points.</summary>
    /// <param name="steps">The steps from point to point.</param>
    /// <returns>The record.</returns>
    private static byte[] Record(Step[] steps)
    {
        var bytes = new List<byte>(new byte[GlyfOutline.HeaderSize]);
        bytes.AddRange(Word(steps.Length - 1));
        bytes.AddRange(Word(0));
        bytes.AddRange(Enumerable.Repeat(OnCurveLong, steps.Length));
        bytes.AddRange(steps.SelectMany(static step => Word(step.Across)));
        bytes.AddRange(steps.SelectMany(static step => Word(step.Up)));
        return [.. bytes];
    }

    /// <summary>Writes a signed 16-bit number, big endian.</summary>
    /// <param name="value">The number.</param>
    /// <returns>The two bytes.</returns>
    private static byte[] Word(int value) => [(byte)(value >> BitsInByte), (byte)value];

    /// <summary>Lists the commands a polygon is drawn with.</summary>
    /// <param name="steps">The steps from point to point.</param>
    /// <returns>The commands.</returns>
    private static List<string> Expected(Step[] steps)
    {
        var commands = new List<string>();
        var x = 0;
        var y = 0;
        foreach (var step in steps)
        {
            x += step.Across;
            y += step.Up;
            commands.Add($"{(commands.Count == 0 ? 'M' : 'L')} {x.ToString(CultureInfo.InvariantCulture)} {y.ToString(CultureInfo.InvariantCulture)}");
        }

        commands.Add(commands[0].Replace('M', 'L'));
        commands.Add("Z");
        return commands;
    }

    /// <summary>Determines whether the commands are whole contours: each starts with a move, and ends with a close, with no move or close between.</summary>
    /// <param name="events">The commands.</param>
    /// <returns><see langword="true"/> when they are.</returns>
    private static bool WholeContours(List<string> events)
    {
        var open = false;
        foreach (var command in events)
        {
            var isMove = command[0] == 'M';
            if (isMove == open || (command == "Z" && !open))
            {
                return false;
            }

            open = command != "Z";
        }

        return !open;
    }

    /// <summary>A step from one point of a polygon to the next.</summary>
    /// <param name="Across">The step across.</param>
    /// <param name="Up">The step up.</param>
    private sealed record Step(int Across, int Up);
}
