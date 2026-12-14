// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Turns the wheel with Shift held over scrolled views of generated widths.</summary>
public sealed class ScrollViewFuzzTests
{
    /// <summary>The side of the window.</summary>
    private const int Side = 200;

    /// <summary>The widest field that fits the window.</summary>
    private const int Narrowest = 100;

    /// <summary>The narrowest field wider than the window.</summary>
    private const int Broad = 400;

    /// <summary>The widest field in the view.</summary>
    private const int Widest = 600;

    /// <summary>Where the pointer rests inside the view.</summary>
    private const int Near = 10;

    /// <summary>The most turns of the wheel.</summary>
    private const int MostTurns = 12;

    /// <summary>The most notches in one turn.</summary>
    private const int MostNotches = 6;

    /// <summary>Verifies Shift and the wheel move a view across only while it is wider than its box, and never past either edge.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyTurnAcross_StaysWithinTheView()
    {
        var checkedCases = 0;
        var turns = Gen.Int[-MostNotches, MostNotches].Array[1, MostTurns];
        Gen.Select(Gen.OneOf(Gen.Int[1, Narrowest], Gen.Int[Broad, Widest]), turns).Sample(
            (width, turned) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return TurnsStayInside(width, turned);
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Turns the wheel over a view holding one field of a width.</summary>
    /// <param name="width">The field's width.</param>
    /// <param name="turns">The notches of each turn.</param>
    /// <returns><see langword="true"/> when each turn moved as it should.</returns>
    private static bool TurnsStayInside(int width, int[] turns)
    {
        var scroll = new ScrollView { Grow = 1 };
        scroll.Add(new TextField { Placeholder = "Wide", Width = width });
        var column = new Column();
        column.Add(scroll);
        using var driver = new ElementDriver(column, Side, Side);
        _ = driver.Move(scroll.Bounds.X + Near, scroll.Bounds.Y + Near);
        var wide = width > Side;
        foreach (var notches in turns)
        {
            var before = scroll.ScrollAcross;
            var moved = driver.Wheel(notches, KeyModifiers.Shift);
            var after = scroll.ScrollAcross;
            if (moved != (Math.Abs(after - before) > 0) || after < 0 || (!wide && moved) || (wide && notches < 0 && before <= 0 && !moved))
            {
                return false;
            }
        }

        return true;
    }
}
