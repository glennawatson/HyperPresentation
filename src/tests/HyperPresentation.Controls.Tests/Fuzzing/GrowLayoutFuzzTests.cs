// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Layout;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Lays out columns and rows of children with any grow weights, and checks no child is given a size that is not a number or is negative.</summary>
public sealed class GrowLayoutFuzzTests
{
    /// <summary>The side of the frame.</summary>
    private const int Side = 120;

    /// <summary>The most children in a panel.</summary>
    private const int MostChildren = 5;

    /// <summary>Gets any weight, including ones that are not finite or are huge.</summary>
    private static Gen<double> Weights => Gen.Frequency(
        (1, Gen.OneOf(double.NaN, double.PositiveInfinity, double.NegativeInfinity, double.MaxValue, double.MinValue, double.Epsilon, 0.0)),
        (1, Gen.Double.Special),
        (1, Gen.Double),
        (1, Gen.Double.Unit));

    /// <summary>Verifies that every child's box has finite sizes that are not negative, whatever the weights and the direction.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyWeights_GiveFiniteSizesThatAreNotNegative()
    {
        var checkedCases = 0;
        Gen.Select(Weights.Array[1, MostChildren], Gen.Bool).Sample(
            (weights, vertical) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return Lay(weights, vertical);
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Lays out a panel of labels with the weights.</summary>
    /// <param name="weights">The weights.</param>
    /// <param name="vertical">Whether the panel runs down.</param>
    /// <returns><see langword="true"/> when every size is finite and not negative.</returns>
    private static bool Lay(double[] weights, bool vertical)
    {
        using var frame = new CpuFrame(Side, Side);
        using IPanel panel = vertical ? new Column() : new Row();
        var children = new Label[weights.Length];
        for (var at = 0; at < weights.Length; at++)
        {
            children[at] = new() { Text = "x", Grow = weights[at] };
            panel.Add(children[at]);
        }

        using var host = ElementHost.Attach(panel, TestLook.For(frame.Shapes));
        host.Resize(new(0, 0, Side, Side));
        return Array.TrueForAll(children, static child => Sound(child.Bounds));
    }

    /// <summary>Tells whether a box's sizes and place are finite, and its sizes are not negative.</summary>
    /// <param name="box">The box.</param>
    /// <returns><see langword="true"/> when they are.</returns>
    private static bool Sound(in LayoutRect box) =>
        double.IsFinite(box.X) && double.IsFinite(box.Y) && double.IsFinite(box.Width) && double.IsFinite(box.Height) && box.Width >= 0 && box.Height >= 0;
}
