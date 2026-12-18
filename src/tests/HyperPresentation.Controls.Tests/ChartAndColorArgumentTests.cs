// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the chart and colour helpers refuse a missing element or a surface that cannot be made, with the exception that says so.</summary>
public sealed class ChartAndColorArgumentTests
{
    /// <summary>The side of a frame.</summary>
    private const int Side = 16;

    /// <summary>Verifies the chart text helpers refuse a missing chart or sparkline.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ChartText_MissingElement_Throws()
    {
        using (Assert.Multiple())
        {
            await Assert.That(static () => ChartText.Summary(null!)).Throws<ArgumentNullException>();
            await Assert.That(static () => ChartText.TryWrite(null!, ChartPoint.None, [], out _)).Throws<ArgumentNullException>();
            await Assert.That(static () => ChartText.Trend(null!)).Throws<ArgumentNullException>();
        }
    }

    /// <summary>Verifies the chart layout refuses a missing chart or look.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ChartLayout_MissingChartOrLook_Throws()
    {
        var layout = new ChartLayout();
        var chart = new Chart();
        using (Assert.Multiple())
        {
            await Assert.That(() => layout.Update(null!, null!)).Throws<ArgumentNullException>();
            await Assert.That(() => layout.Update(chart, null!)).Throws<ArgumentNullException>();
        }
    }

    /// <summary>Verifies the colour model helpers refuse a missing editor.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ColorModels_MissingEditor_Throws()
    {
        using (Assert.Multiple())
        {
            await Assert.That(static () => ColorModels.IsWheel(null!)).Throws<ArgumentNullException>();
            await Assert.That(static () => ColorModels.PlaneOf(null!)).Throws<ArgumentNullException>();
            await Assert.That(static () => ColorModels.Apply(null!, default)).Throws<ArgumentNullException>();
            await Assert.That(static () => ColorModels.FullColor(null!)).Throws<ArgumentNullException>();
            await Assert.That(static () => ColorModels.ApplyAlpha(null!, 0)).Throws<ArgumentNullException>();
            await Assert.That(static () => ColorEditorContent.Of(null!, ColorEditorPart.Square)).Throws<ArgumentNullException>();
        }
    }

    /// <summary>Verifies the colour surface refuses a missing factory or writer and a size of nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ColorSurface_BadArguments_Throw()
    {
        using var frame = new CpuFrame(Side, Side);
        using var surface = new ColorSurface();
        SurfaceWriter<int> writer = static (RenderTarget _, in int _) => true;
        var maker = frame.Backend.Surfaces;

        using (Assert.Multiple())
        {
            await Assert.That(() => surface.Get(null!, Side, Side, 0, 0, writer)).Throws<ArgumentNullException>();
            await Assert.That(() => surface.Get(maker, Side, Side, 0, 0, null!)).Throws<ArgumentNullException>();
            await Assert.That(() => surface.Get(maker, AtRunTime.Value(0), Side, 0, 0, writer)).Throws<ArgumentOutOfRangeException>();
            await Assert.That(() => surface.Get(maker, Side, AtRunTime.Value(-1), 0, 0, writer)).Throws<ArgumentOutOfRangeException>();
        }
    }
}
