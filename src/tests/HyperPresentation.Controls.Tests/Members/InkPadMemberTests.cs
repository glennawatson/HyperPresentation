// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Numerics;
using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks an ink pad keeps the strokes the user finishes, ignores repeated points, and keeps the ink width from 1 to 32.</summary>
public sealed class InkPadMemberTests
{
    /// <summary>The thinnest ink.</summary>
    private const double Thinnest = 1;

    /// <summary>The thickest ink.</summary>
    private const double Thickest = 32;

    /// <summary>The widest ink a new pad draws.</summary>
    private const double DefaultInk = 3;

    /// <summary>The strokes the pad holds after the example: the one set from code and the one drawn.</summary>
    private const int KeptStrokes = 2;

    /// <summary>The most gestures in one fuzz case.</summary>
    private const int MostGestures = 24;

    /// <summary>The largest coordinate in a fuzz gesture.</summary>
    private const int LargestCoordinate = 20;

    /// <summary>The x of the start of the example stroke.</summary>
    private const double StartX = 4;

    /// <summary>The y of the start of the example stroke.</summary>
    private const double StartY = 6;

    /// <summary>The x of the end of the example stroke.</summary>
    private const double EndX = 40;

    /// <summary>What a gesture does.</summary>
    private enum Target
    {
        /// <summary>Puts the pen down at a point.</summary>
        Begin = 0,

        /// <summary>Moves the pen to a point.</summary>
        Extend = 1,

        /// <summary>Lifts the pen.</summary>
        Finish = 2,
    }

    /// <summary>Verifies that a new pad has no strokes and draws at its default width.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_HasNoStrokes()
    {
        using var pad = new InkPad();

        using (Assert.Multiple())
        {
            await Assert.That(pad.Strokes.Count).IsEqualTo(0);
            await Assert.That(pad.InkWidth).IsEqualTo(DefaultInk);
            await Assert.That(pad.Drawing.Length).IsEqualTo(0);
        }
    }

    /// <summary>Verifies that the ink width is held from 1 to 32, and a width that is not a number becomes the default.</summary>
    /// <param name="asked">The width asked for.</param>
    /// <param name="expected">The width kept.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(-Thickest, Thinnest)]
    [Arguments(0.0, Thinnest)]
    [Arguments(StartX, StartX)]
    [Arguments(Thickest + Thickest, Thickest)]
    [Arguments(double.NaN, DefaultInk)]
    public async Task InkWidth_IsHeldFromOneToThirtyTwo(double asked, double expected)
    {
        using var pad = new InkPad { InkWidth = asked };

        await Assert.That(pad.InkWidth).IsEqualTo(expected);
    }

    /// <summary>Verifies that a stroke is kept and signalled when the pen is lifted, and strokes set from code signal nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Finish_KeepsTheStrokeAndSignalsIt()
    {
        using var pad = new InkPad();
        var drawn = new List<InkStroke>();
        using var watch = pad.StrokeDrawn.SubscribeSafe(drawn.Add);

        pad.Strokes = [new([new((float)StartX, (float)StartY)])];
        pad.Begin(StartX, StartY);
        pad.Extend(StartX, StartY);
        pad.Extend(EndX, StartY);
        pad.Finish();

        using (Assert.Multiple())
        {
            await Assert.That(drawn.Count).IsEqualTo(1);
            await Assert.That(drawn[0].Points).IsEquivalentTo([new Vector2((float)StartX, (float)StartY), new Vector2((float)EndX, (float)StartY)]);
            await Assert.That(pad.Strokes.Count).IsEqualTo(KeptStrokes);
            await Assert.That(pad.Drawing.Length).IsEqualTo(0);
        }
    }

    /// <summary>Verifies that lifting the pen when it is not down, or drawing on a disabled pad, keeps nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FinishWithNoStroke_AndDisabledPad_KeepNothing()
    {
        using var pad = new InkPad { IsEnabled = false };

        pad.Finish();
        pad.Begin(StartX, StartY);
        pad.Extend(EndX, StartY);
        pad.Finish();

        await Assert.That(pad.Strokes.Count).IsEqualTo(0);
    }

    /// <summary>Verifies that after any run of pen gestures the pad keeps exactly the strokes a plain model keeps, and signals each one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyGestures_KeepExactlyTheStrokesAPlainModelKeeps()
    {
        var gesture = Gen.Select(Gen.Enum<Target>(), Gen.Int[0, LargestCoordinate], Gen.Int[0, LargestCoordinate], static (which, x, y) => new Gesture(which, x, y));
        var cases = 0;
        gesture.Array[0, MostGestures].Sample(
            gestures =>
            {
                _ = Interlocked.Increment(ref cases);
                using var pad = new InkPad();
                var signals = 0;
                using var watch = pad.StrokeDrawn.SubscribeSafe(_ => signals++);
                var expected = new List<List<Vector2>>();
                List<Vector2>? current = null;
                foreach (var gesture in gestures)
                {
                    var point = new Vector2(gesture.X, gesture.Y);
                    switch (gesture.Which)
                    {
                        case Target.Begin:
                        {
                            pad.Begin(gesture.X, gesture.Y);
                            current = [point];
                            break;
                        }

                        case Target.Extend:
                        {
                            pad.Extend(gesture.X, gesture.Y);
                            if (current is not null && current[^1] != point)
                            {
                                current.Add(point);
                            }

                            break;
                        }

                        default:
                        {
                            pad.Finish();
                            if (current is not null)
                            {
                                expected.Add(current);
                                current = null;
                            }

                            break;
                        }
                    }
                }

                return signals == expected.Count && pad.Strokes.Count == expected.Count && pad.Strokes.Zip(expected).All(static pair => pair.First.Points.SequenceEqual(pair.Second));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that drags, clicks and keys on an ink pad keep the ink width from 1 to 32.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_KeepsTheInkWidthInRange() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new InkPad(),
            static pad => pad.InkWidth >= Thinnest && pad.InkWidth <= Thickest)).IsTrue();

    /// <summary>One gesture: what the pen does and where.</summary>
    /// <param name="Which">What the pen does.</param>
    /// <param name="X">The x of the point.</param>
    /// <param name="Y">The y of the point.</param>
    private sealed record Gesture(Target Which, int X, int Y);
}
