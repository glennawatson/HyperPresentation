// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Icons;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Rendering;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the painting helpers and the icon lease refuse a missing argument with an argument exception.</summary>
public sealed class PaintingOpenedApiGuardTests
{
    /// <summary>The side of the small frame the raster checks draw into.</summary>
    private const int Side = 4;

    /// <summary>Checks the chart colour helpers refuse a missing look.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ChartColors_WithoutALook_RefuseIt()
    {
        await Assert.That(static () => ChartColors.Series(null!, 0, faded: false)).Throws<ArgumentNullException>();
        await Assert.That(static () => ChartColors.Grid(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => ChartColors.Key(null!, faded: false)).Throws<ArgumentNullException>();
        await Assert.That(static () => ChartColors.StrokeOf(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Checks the contrast frames refuse a missing pass or look.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ContrastFrames_WithoutAPassOrLook_RefuseIt()
    {
        await Assert.That(static () => ContrastFrames.Frame(null!, null!, new(0, 0, 1, 1), 0)).Throws<ArgumentNullException>();
        await Assert.That(static () => ContrastFrames.Handle(null!, null!, new(0, 0, 1, 1), 0)).Throws<ArgumentNullException>();
    }

    /// <summary>Checks the chart geometry refuses missing series.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ChartGeometry_WithoutSeries_RefuseThem()
    {
        await Assert.That(static () => ChartGeometry.PointCount(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => ChartGeometry.ValueAt(null!, 0)).Throws<ArgumentNullException>();
        await Assert.That(static () => ChartGeometry.RangeOf(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Checks the chart geometry refuses a series without values and a list holding no series.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ChartGeometry_WithASeriesWithoutValues_RefuseIt()
    {
        await Assert.That(static () => ChartGeometry.ValueAt(new("name", null!), 0)).Throws<ArgumentNullException>();
        await Assert.That(static () => ChartGeometry.PointCount([new("name", null!)])).Throws<ArgumentNullException>();
        await Assert.That(static () => ChartGeometry.PointCount([null!])).Throws<ArgumentNullException>();
        await Assert.That(static () => ChartGeometry.RangeOf([new("name", null!)])).Throws<ArgumentNullException>();
    }

    /// <summary>Checks the chart values refuse a missing list.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ChartValues_WithoutAList_RefuseIt() =>
        await Assert.That(static () =>
            {
                using var values = new ChartValues(null!);
            })
            .Throws<ArgumentNullException>();

    /// <summary>Checks an icon lease refuses a missing set or names.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IconLease_WithoutASetOrNames_RefuseThem()
    {
        await Assert.That(static () => new IconLease(null!, []))
            .Throws<ArgumentNullException>();
        await Assert.That(static () =>
            {
                using var set = new IconSet(BakeTarget.Vulkan);
                _ = new IconLease(set, null!);
            })
            .Throws<ArgumentNullException>();
    }

    /// <summary>Checks the chart raster refuses an ink without series.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ChartRaster_WithoutSeries_RefusesIt() => await Assert.That(ChartRefused()).IsTrue();

    /// <summary>Checks the shape raster refuses an ink without paths.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ShapeRaster_WithoutPaths_RefusesIt() => await Assert.That(ShapeRefused()).IsTrue();

    /// <summary>Tells whether the chart raster refused an empty ink.</summary>
    /// <returns><see langword="true"/> when it refused.</returns>
    private static bool ChartRefused()
    {
        try
        {
            _ = ChartRaster.Write(Target(), default(ChartInk));
            return false;
        }
        catch (ArgumentNullException)
        {
            return true;
        }
    }

    /// <summary>Tells whether the shape raster refused an empty ink.</summary>
    /// <returns><see langword="true"/> when it refused.</returns>
    private static bool ShapeRefused()
    {
        try
        {
            _ = ShapeRaster.Write(Target(), default(ShapeInk));
            return false;
        }
        catch (ArgumentNullException)
        {
            return true;
        }
    }

    /// <summary>Makes a small frame.</summary>
    /// <returns>The frame.</returns>
    private static RenderTarget Target() => new(new byte[Side * Side * Side], Side, Side, Side * Side);
}
