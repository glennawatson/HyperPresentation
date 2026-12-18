// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks the helpers that measure, draw and describe shapes, whatever their colours, widths, kinds and sizes.</summary>
public sealed class ElementShapesFuzzTests
{
    /// <summary>The largest side of the window, in pixels.</summary>
    private const int MostSide = 90;

    /// <summary>Gets any state of a control.</summary>
    private static Gen<ControlState> States { get; } = Gen.Int.Select(static bits => (ControlState)bits);

    /// <summary>Verifies any shape draws in any state and size, is measured as a square a control high, and that a shape is named and given a role exactly when it has a description.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyShape_IsMeasuredDrawnAndNamedByItsDescription()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Enum<ShapeKind>(), Gen.UInt, Gen.UInt, FuzzValues.Double, FuzzValues.Text, States, Gen.Int[0, MostSide], Gen.Int[0, MostSide]).Sample(
            (kind, fill, stroke, width, description, state, across, down) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var shape = new Shape { Kind = kind, Fill = fill, Stroke = stroke, StrokeWidth = width, Description = description! };
                using var driver = new ElementDriver(shape, across, down);
                driver.Paint();
                var look = driver.Host.Look;
                var size = ElementShapes.Measure(look, shape);
                using var pass = driver.Frame.Backend.BeginFrame();
                var drawn = ElementShapes.Draw(pass, look, shape, state);
                var described = shape.Description.Length > 0;
                return drawn
                    && size == new ControlSize(look.Metrics.ControlHeight, look.Metrics.ControlHeight)
                    && (ElementShapes.RoleOf(shape) == AccessibleRole.Image) == described
                    && ElementShapes.NameOf(shape) == (described ? shape.Description : null);
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies elements that are not shapes are not measured, drawn or described.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyOtherElement_IsLeftToOthers()
    {
        var checkedCases = 0;
        Gen.Select(FuzzValues.Text, States).Sample(
            (text, state) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var label = new Label { Text = text! };
                using var driver = new ElementDriver(label, MostSide, MostSide);
                using var pass = driver.Frame.Backend.BeginFrame();
                return ElementShapes.Measure(driver.Host.Look, label) is null
                    && !ElementShapes.Draw(pass, driver.Host.Look, label, state)
                    && ElementShapes.RoleOf(label) is null
                    && ElementShapes.NameOf(label) is null;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }
}
