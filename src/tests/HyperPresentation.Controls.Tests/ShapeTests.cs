// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks a shape draws each kind in its own colours or the look's, fades when disabled, and is skipped by screen readers unless it has a description.</summary>
public sealed class ShapeTests
{
    /// <summary>The shape's side in pixels.</summary>
    private const int Side = 60;

    /// <summary>Half the shape's side.</summary>
    private const double Middle = Side * 0.5;

    /// <summary>A pixel in from an edge, to land on an outline.</summary>
    private const int Edge = 1;

    /// <summary>The outline thickness of the examples.</summary>
    private const double Thick = 4;

    /// <summary>Half the outline thickness.</summary>
    private const double HalfThick = Thick * 0.5;

    /// <summary>The inside colour of the examples.</summary>
    private const uint Inside = 0xFF336699;

    /// <summary>The outline colour of the examples.</summary>
    private const uint Outline = 0xFFCC3300;

    /// <summary>A colour with no alpha, which draws nothing.</summary>
    private const uint Clear = 0x00FFFFFF;

    /// <summary>The widest a sample's shape is.</summary>
    private const int WidestSample = 120;

    /// <summary>The size of the frame the shape is drawn in.</summary>
    private const int FrameSide = WidestSample * 2;

    /// <summary>Checks a new shape is a rectangle with the look's colours and a thin outline.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Defaults_AreARectangleInTheLooksColours()
    {
        using var shape = new Shape { Description = null! };
        using var nan = new Shape { StrokeWidth = double.NaN };
        using var negative = new Shape { StrokeWidth = AtRunTime.Value(-Thick) };

        await Assert.That(shape.Kind).IsEqualTo(ShapeKind.Rectangle);
        await Assert.That(shape.Fill).IsEqualTo(0U);
        await Assert.That(shape.Stroke).IsEqualTo(0U);
        await Assert.That(shape.StrokeWidth).IsEqualTo(1);
        await Assert.That(shape.Description).IsEmpty();
        await Assert.That(nan.StrokeWidth).IsEqualTo(1);
        await Assert.That(negative.StrokeWidth).IsEqualTo(0);
    }

    /// <summary>Checks a rectangle is filled and outlined in the colours given, with square corners, and a rounded one is not filled in the corner.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Rectangles_AreFilledAndOutlined()
    {
        using var shape = new Shape { Width = Side, Height = Side, Fill = Inside, Stroke = Outline, StrokeWidth = Thick };
        using var driver = Driver(shape);
        var bounds = shape.Bounds;
        var middle = (int)(bounds.Y + Middle);
        var centre = driver.Frame.Pixel((int)(bounds.X + Middle), middle);
        var edge = driver.Frame.Pixel((int)bounds.X + Edge, middle);
        var square = driver.Frame.Pixel((int)bounds.X, (int)bounds.Y);
        shape.Kind = ShapeKind.RoundedRectangle;
        shape.CornerRadius = Middle;
        driver.Repaint();
        var rounded = driver.Frame.Pixel((int)bounds.X, (int)bounds.Y);

        await Assert.That(centre).IsEqualTo(Inside);
        await Assert.That(edge).IsEqualTo(Outline);
        await Assert.That(square).IsEqualTo(Outline);
        await Assert.That(rounded).IsNotEqualTo(Outline);
    }

    /// <summary>Checks an unset colour takes the look's accent for the fill and the look's outline for the stroke.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnsetColours_TakeTheLooks()
    {
        using var shape = new Shape { Width = Side, Height = Side };
        using var driver = Driver(shape);
        var look = driver.Host.Look;
        var bounds = shape.Bounds;
        var middle = (int)(bounds.Y + Middle);

        await Assert.That(driver.Frame.Pixel((int)(bounds.X + Middle), middle)).IsEqualTo(look.Palette.Accent);
        await Assert.That(driver.Frame.Pixel((int)bounds.X, middle)).IsEqualTo(Shades.Button(look, ControlState.None).Outline);
    }

    /// <summary>Checks a colour with no alpha draws no fill and no outline, and an outline of no thickness is left out.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NoAlpha_DrawsNothing()
    {
        using var shape = new Shape { Width = Side, Height = Side, Fill = Clear, Stroke = Clear };
        using var driver = Driver(shape);
        var bounds = shape.Bounds;
        var middle = (int)(bounds.Y + Middle);
        var outside = driver.Frame.Pixel((int)bounds.Right + Edge, middle);
        var centre = driver.Frame.Pixel((int)(bounds.X + Middle), middle);
        shape.Fill = Inside;
        shape.Stroke = Outline;
        shape.StrokeWidth = 0;
        driver.Repaint();
        var bare = driver.Frame.Pixel((int)bounds.X, middle);

        await Assert.That(centre).IsEqualTo(outside);
        await Assert.That(bare).IsEqualTo(Inside);
    }

    /// <summary>Checks an ellipse is filled in the middle and ringed by its outline, and its corners are left clear.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Ellipses_AreFilledAndRinged()
    {
        using var shape = new Shape { Width = Side, Height = Side, Kind = ShapeKind.Ellipse, Fill = Inside, Stroke = Outline, StrokeWidth = Thick };
        using var driver = Driver(shape);
        var bounds = shape.Bounds;
        var middle = (int)(bounds.Y + Middle);
        var corner = driver.Frame.Pixel((int)bounds.X, (int)bounds.Y);

        await Assert.That(driver.Frame.Pixel((int)(bounds.X + Middle), middle)).IsEqualTo(Inside);
        await Assert.That(driver.Frame.Pixel((int)(bounds.X + HalfThick), middle)).IsEqualTo(Outline);
        await Assert.That(corner).IsNotEqualTo(Inside);
        await Assert.That(corner).IsNotEqualTo(Outline);
    }

    /// <summary>Checks an ellipse with no outline or no fill draws the part that is left.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Ellipses_CanLoseTheirFillOrTheirOutline()
    {
        using var shape = new Shape { Width = Side, Height = Side, Kind = ShapeKind.Ellipse, Fill = Inside, Stroke = Clear, StrokeWidth = Thick };
        using var driver = Driver(shape);
        var bounds = shape.Bounds;
        var middle = (int)(bounds.Y + Middle);
        var filled = driver.Frame.Pixel((int)(bounds.X + Middle), middle);
        shape.Fill = Clear;
        shape.Stroke = Outline;
        driver.Repaint();
        var hollow = driver.Frame.Pixel((int)(bounds.X + Middle), middle);
        var ring = driver.Frame.Pixel((int)(bounds.X + HalfThick), middle);

        await Assert.That(filled).IsEqualTo(Inside);
        await Assert.That(hollow).IsNotEqualTo(Inside);
        await Assert.That(ring).IsEqualTo(Outline);
    }

    /// <summary>Checks a line runs from the top left corner to the bottom right, a thin one is at least a pixel thick, and one with no alpha is not drawn.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Lines_RunCornerToCorner()
    {
        using var shape = new Shape { Width = Side, Height = Side, Kind = ShapeKind.Line, Stroke = Outline, StrokeWidth = Thick };
        using var driver = Driver(shape);
        var bounds = shape.Bounds;
        var middleX = (int)(bounds.X + Middle);
        var middleY = (int)(bounds.Y + Middle);
        var onLine = driver.Frame.Pixel(middleX, middleY);
        var offLine = driver.Frame.Pixel((int)bounds.Right - Edge - Edge, (int)bounds.Y + Edge);
        shape.StrokeWidth = 0;
        driver.Repaint();
        var thin = driver.Frame.Pixel(middleX, middleY);
        shape.Stroke = Clear;
        driver.Repaint();
        var hidden = driver.Frame.Pixel(middleX, middleY);

        await Assert.That(onLine).IsEqualTo(Outline);
        await Assert.That(offLine).IsNotEqualTo(Outline);
        await Assert.That(thin).IsNotEqualTo(hidden);
        await Assert.That(hidden).IsEqualTo(offLine);
    }

    /// <summary>Checks a disabled shape is drawn faded, and a shape with no room draws nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Disabled_FadesTheColours()
    {
        using var shape = new Shape { Width = Side, Height = Side, Kind = ShapeKind.Ellipse, Fill = Inside, Stroke = Outline };
        using var driver = Driver(shape);
        var bounds = shape.Bounds;
        var x = (int)(bounds.X + Middle);
        var y = (int)(bounds.Y + Middle);
        var normal = driver.Frame.Pixel(x, y);
        shape.IsEnabled = false;
        driver.Repaint();
        var faded = driver.Frame.Pixel(x, y);
        shape.Width = 0;
        driver.Repaint();

        await Assert.That(normal).IsEqualTo(Inside);
        await Assert.That(faded).IsNotEqualTo(Inside);
    }

    /// <summary>Checks a shape with a description is an image with that name, and one without is left out.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Accessibility_NeedsADescription()
    {
        using var described = new Shape { Description = "A warning mark" };
        using var plain = new Shape();

        await Assert.That(ElementKinds.Role(described)).IsEqualTo(AccessibleRole.Image);
        await Assert.That(ElementKinds.NameOf(described)).IsEqualTo("A warning mark");
        await Assert.That(ElementKinds.Role(plain)).IsNull();
        await Assert.That(ElementKinds.NameOf(plain)).IsNull();
    }

    /// <summary>Checks a shape is measured to a square one control high, and disposing lets its picture go.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Measure_IsASquareAndDisposeLetsThePictureGo()
    {
        var shape = new Shape { Width = Side, Height = Side, Kind = ShapeKind.Ellipse };
        using var driver = Driver(shape);
        using var other = new Shape();
        var size = ElementKinds.Measure(driver.Host.Look, other);

        shape.Dispose();

        await Assert.That(size!.Value.Width).IsEqualTo(driver.Host.Look.Metrics.ControlHeight);
        await Assert.That(size.Value.Height).IsEqualTo(driver.Host.Look.Metrics.ControlHeight);
        await Assert.That(shape.Raster.Surface).IsNull();
    }

    /// <summary>Checks any kind, colours, outline, size and state draw without trouble.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyShape_Draws()
    {
        var colour = Gen.Frequency((1, Gen.Const(0U)), (1, Gen.Const(Clear)), (1, Gen.UInt));
        var width = Gen.Frequency((1, Gen.Const(double.NaN)), (1, Gen.Const(double.PositiveInfinity)), (1, Gen.Double[-Thick, WidestSample]));
        Gen.Select(Gen.Enum<ShapeKind>(), colour, colour, width, Gen.Int[0, WidestSample], Gen.Int[0, WidestSample]).Sample(static (kind, fill, stroke, thickness, wide, tall) =>
        {
            using var shape = new Shape { Kind = kind, Fill = fill, Stroke = stroke, StrokeWidth = thickness, Width = wide, Height = tall };
            using var driver = Driver(shape);
            shape.IsEnabled = false;
            driver.Repaint();
            return ElementKinds.Role(shape) is null && ElementKinds.NameOf(shape) is null;
        });
    }

    /// <summary>Puts a shape in a column over a frame and draws it.</summary>
    /// <param name="shape">The shape.</param>
    /// <returns>The driver.</returns>
    private static ElementDriver Driver(Shape shape)
    {
        var column = new Column();
        column.Add(shape);
        var driver = new ElementDriver(column, FrameSide, FrameSide);
        driver.Repaint();
        return driver;
    }
}
