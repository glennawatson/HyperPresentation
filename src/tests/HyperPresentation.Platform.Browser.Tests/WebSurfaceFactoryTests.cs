// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Rendering;
using HyperPresentation.Rendering.Web;

namespace HyperPresentation.Platform.Browser.Tests;

/// <summary>Checks that the browser backend's surface factory hands outlines to its device's filler, and says so when it has none.</summary>
public sealed class WebSurfaceFactoryTests
{
    /// <summary>The coverage's width.</summary>
    private const int Width = 3;

    /// <summary>The coverage's height.</summary>
    private const int Height = 2;

    /// <summary>The horizontal shift.</summary>
    private const float ShiftX = 0.25F;

    /// <summary>The vertical shift.</summary>
    private const float ShiftY = 0.5F;

    /// <summary>One edge.</summary>
    private static readonly float[] Edge = [0, 0, 1, 1];

    /// <summary>Verifies a factory with a filler passes it the outline as given, and reports what the filler reports.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryFill_WithAFiller_PassesTheOutlineOn()
    {
        var filling = new FixedCoverageFiller(true);
        var declining = new FixedCoverageFiller(false);
        var coverage = new byte[Width * Height];

        var filled = new WebSurfaceFactory(filling).TryFill(Edge, ShiftX, ShiftY, Width, Height, coverage);
        var declined = new WebSurfaceFactory(declining).TryFill(Edge, ShiftX, ShiftY, Width, Height, new byte[Width * Height]);

        using (Assert.Multiple())
        {
            await Assert.That(filled).IsTrue();
            await Assert.That(declined).IsFalse();
            await Assert.That(filling.Last).IsEqualTo((Edge.Length, ShiftX, ShiftY, Width, Height));
            await Assert.That(Array.TrueForAll(coverage, static level => level == byte.MaxValue)).IsTrue();
        }
    }

    /// <summary>Verifies a factory with no filler fills nothing, so text fills its own outlines.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryFill_WithNoFiller_LeavesItToTheCaller()
    {
        var coverage = new byte[Width * Height];

        var filled = new WebSurfaceFactory().TryFill(Edge, ShiftX, ShiftY, Width, Height, coverage);

        using (Assert.Multiple())
        {
            await Assert.That(filled).IsFalse();
            await Assert.That(Array.TrueForAll(coverage, static level => level == 0)).IsTrue();
        }
    }

    /// <summary>Verifies a backend whose device fills no outlines has a factory that fills none either.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Backend_DeviceThatFillsNothing_HasAFactoryThatFillsNothing()
    {
        using var backend = new WebQuadBackend(new RecordingQuadDevice());

        var filler = backend.Surfaces as ICoverageFiller;

        using (Assert.Multiple())
        {
            await Assert.That(filler).IsNotNull();
            await Assert.That(filler!.TryFill(Edge, 0, 0, Width, Height, new byte[Width * Height])).IsFalse();
        }
    }
}
