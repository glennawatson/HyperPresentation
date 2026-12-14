// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Numerics;
using CsCheck;
using HyperCodecs.Imaging;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks an ink pad against a list of strokes while the pointer draws on it, and that it draws whatever it holds.</summary>
public sealed class InkPadFuzzTests
{
    /// <summary>The window's side.</summary>
    private const int Side = 400;

    /// <summary>The most gestures in a case.</summary>
    private const int MostGestures = 6;

    /// <summary>The most moves in a gesture.</summary>
    private const int MostMoves = 8;

    /// <summary>Gets a point anywhere in the window.</summary>
    private static Gen<InkGesturePoint> Points { get; } = Gen.Select(Gen.Int[0, Side - 1], Gen.Int[0, Side - 1], static (x, y) => new InkGesturePoint(x, y));

    /// <summary>Gets one case: presses anywhere, each followed by moves anywhere and a release.</summary>
    private static Gen<InkGesture[]> Cases { get; } = Gen.Select(Points, Points.Array[0, MostMoves], Points, static (down, moves, up) => new InkGesture(down, moves, up)).Array[0, MostGestures];

    /// <summary>Verifies that each press on the pad, its moves and its release make one stroke, kept and signalled, and that the pad draws it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Gestures_MakeTheStrokesAListWould()
    {
        var cases = 0;
        Cases.Sample(
            gestures =>
            {
                _ = Interlocked.Increment(ref cases);
                return Holds(gestures);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that the outline of any strokes holds ink only where a stroke went, and fills with the colour asked for.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Outline_CoversEveryStroke()
    {
        var cases = 0;
        Points.Array[1, MostMoves].Array[0, MostGestures].Sample(
            strokes =>
            {
                _ = Interlocked.Increment(ref cases);
                using var pad = new InkPad { Strokes = [.. strokes.Select(static points => new InkStroke([.. points.Select(static p => new Vector2(p.X, p.Y))]))] };
                var path = new ImagePath();
                ElementInk.Outline(pad, path);
                var fill = new InkFill(path, uint.MaxValue);
                return fill.Color == uint.MaxValue && (strokes.Length == 0) == path.GetSegments().IsEmpty;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Runs one case.</summary>
    /// <param name="gestures">The gestures.</param>
    /// <returns>Whether the pad matched the model after every gesture.</returns>
    private static bool Holds(InkGesture[] gestures)
    {
        var pad = new InkPad { Text = "Sign here", Grow = 1 };
        using var root = new Column();
        root.Add(pad);
        using var driver = new ElementDriver(root, Side, Side);
        var signalled = new List<InkStroke>();
        using var drawn = pad.StrokeDrawn.SubscribeSafe(signalled.Add);
        var model = new List<Vector2[]>();
        foreach (var gesture in gestures)
        {
            var expected = Expected(pad, gesture);
            Draw(driver, gesture);
            if (expected is not null)
            {
                model.Add(expected);
            }

            driver.Paint();
            if (!Matches(pad.Strokes, model) || !Matches(signalled, model) || !pad.Drawing.IsEmpty || (model.Count > 0 && pad.SurfaceVersion != pad.InkVersion))
            {
                return false;
            }
        }

        return ElementInk.RoleOf(pad) is not null && ElementInk.NameOf(pad) == pad.Text;
    }

    /// <summary>Works out the stroke a gesture should make: none when it starts off the pad.</summary>
    /// <param name="pad">The pad.</param>
    /// <param name="gesture">The gesture.</param>
    /// <returns>The stroke's points, or <see langword="null"/>.</returns>
    private static Vector2[]? Expected(InkPad pad, InkGesture gesture)
    {
        var bounds = pad.Bounds;
        if (!bounds.Contains(gesture.Down.X, gesture.Down.Y))
        {
            return null;
        }

        var points = new List<Vector2> { new((float)(gesture.Down.X - bounds.X), (float)(gesture.Down.Y - bounds.Y)) };
        foreach (var move in gesture.Moves)
        {
            var point = new Vector2((float)Math.Clamp(move.X - bounds.X, 0, bounds.Width), (float)Math.Clamp(move.Y - bounds.Y, 0, bounds.Height));
            if (points[^1] != point)
            {
                points.Add(point);
            }
        }

        return [.. points];
    }

    /// <summary>Draws a gesture with the pointer.</summary>
    /// <param name="driver">The driver.</param>
    /// <param name="gesture">The gesture.</param>
    private static void Draw(ElementDriver driver, InkGesture gesture)
    {
        _ = driver.Down(gesture.Down.X, gesture.Down.Y);
        foreach (var move in gesture.Moves)
        {
            _ = driver.Move(move.X, move.Y);
        }

        _ = driver.Up(gesture.Up.X, gesture.Up.Y);
    }

    /// <summary>Compares strokes with the model's points.</summary>
    /// <param name="strokes">The strokes.</param>
    /// <param name="model">The model.</param>
    /// <returns>Whether they hold the same points in the same order.</returns>
    private static bool Matches(IReadOnlyList<InkStroke> strokes, List<Vector2[]> model)
    {
        if (strokes.Count != model.Count)
        {
            return false;
        }

        for (var i = 0; i < model.Count; i++)
        {
            if (!strokes[i].Points.AsSpan().SequenceEqual(model[i]))
            {
                return false;
            }
        }

        return true;
    }
}
