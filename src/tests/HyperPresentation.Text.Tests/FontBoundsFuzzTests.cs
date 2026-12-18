// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Fonts;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives font bounds any corners, in either order.</summary>
public sealed class FontBoundsFuzzTests
{
    /// <summary>The largest corner coordinate.</summary>
    private const int Largest = 4_000;

    /// <summary>Gets corner coordinates, with ties and negative values.</summary>
    private static Gen<float> Corners { get; } = Gen.Int[-Largest, Largest].Select(static value => (float)value);

    /// <summary>Verifies bounds made from two corners run from the lower to the higher on both axes, whichever corner is named first.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyCorners_GiveOrderedBoundsThatHoldBothCorners()
    {
        var cases = new CaseCount();
        Gen.Select(Corners, Corners, Corners, Corners).Sample(
            (px, py, qx, qy) =>
            {
                _ = cases.Add();
                var bounds = FontBounds.FromCorners(px, py, qx, qy);
                var reversed = FontBounds.FromCorners(qx, qy, px, py);
                var crossed = FontBounds.FromCorners(qx, py, px, qy);
                return bounds.Left <= bounds.Right
                    && bounds.Bottom <= bounds.Top
                    && bounds.Left <= px && px <= bounds.Right && bounds.Left <= qx && qx <= bounds.Right
                    && bounds.Bottom <= py && py <= bounds.Top && bounds.Bottom <= qy && qy <= bounds.Top
                    && bounds == reversed
                    && bounds == crossed;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies bounds keep the four numbers they are made of, and equal bounds of the same numbers have one hash.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyNumbers_AreKeptAndComparedByValue()
    {
        var cases = new CaseCount();
        Gen.Select(Corners, Corners, Corners, Corners).Sample(
            (left, bottom, right, top) =>
            {
                _ = cases.Add();
                var bounds = new FontBounds(left, bottom, right, top);
                var copy = new FontBounds(left, bottom, right, top);
                return FuzzFloats.Near(bounds.Left, left) && FuzzFloats.Near(bounds.Bottom, bottom)
                    && FuzzFloats.Near(bounds.Right, right) && FuzzFloats.Near(bounds.Top, top)
                    && bounds == copy && bounds.GetHashCode() == copy.GetHashCode()
                    && bounds != bounds with { Top = top + 1 };
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }
}
