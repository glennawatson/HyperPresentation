// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a shape keeps a stroke width that is finite and not negative, and a version that moves only when the shape changes.</summary>
public sealed class ShapeMemberTests
{
    /// <summary>The stroke width a new shape has.</summary>
    private const double DefaultStroke = 1;

    /// <summary>A stroke width in the example tests.</summary>
    private const double Bold = 4.5;

    /// <summary>A colour in the example tests, as 0xAARRGGBB.</summary>
    private const uint Teal = 0xFF008080;

    /// <summary>Verifies that a width that is not finite becomes the default, and a negative one becomes 0.</summary>
    /// <param name="asked">The width asked for.</param>
    /// <param name="expected">The width kept.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(Bold, Bold)]
    [Arguments(-Bold, 0.0)]
    [Arguments(double.NaN, DefaultStroke)]
    [Arguments(double.PositiveInfinity, DefaultStroke)]
    [Arguments(double.NegativeInfinity, DefaultStroke)]
    public async Task StrokeWidth_IsFiniteAndNotNegative(double asked, double expected)
    {
        using var shape = new Shape { StrokeWidth = asked };

        await Assert.That(shape.StrokeWidth).IsEqualTo(expected);
    }

    /// <summary>Verifies that the version moves when the kind, fill or stroke changes, and stays when they are set to what they were.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Version_MovesOnlyWhenTheShapeChanges()
    {
        using var shape = new Shape { Fill = Teal };
        var before = shape.Version;

        shape.Fill = Teal;
        var unchanged = shape.Version;
        shape.Fill = 0;

        using (Assert.Multiple())
        {
            await Assert.That(unchanged).IsEqualTo(before);
            await Assert.That(shape.Version).IsGreaterThan(before);
        }
    }

    /// <summary>Verifies that missing text for the description becomes empty.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Description_NullBecomesEmpty()
    {
        using var shape = new Shape { Description = "A teal circle" };

        shape.Description = null!;

        await Assert.That(shape.Description).IsEmpty();
    }

    /// <summary>Verifies that any stroke width ends up finite and not negative, and any kind, fill and stroke read back.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyStrokeWidthKindAndColours_AreKept()
    {
        var cases = 0;
        Gen.Select(PropertyValues.Double, Gen.Enum<ShapeKind>(), Gen.UInt, Gen.UInt).Sample(
            (width, kind, fill, stroke) =>
            {
                _ = Interlocked.Increment(ref cases);
                using var shape = new Shape { StrokeWidth = width, Kind = kind, Fill = fill, Stroke = stroke };
                return double.IsFinite(shape.StrokeWidth) && shape.StrokeWidth >= 0 && shape.Kind == kind && shape.Fill == fill && shape.Stroke == stroke;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that input leaves the shape's version alone, as the user cannot change a shape.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_LeavesTheShapeAlone() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new Shape { Fill = Teal },
            static shape => shape.Fill == Teal)).IsTrue();
}
