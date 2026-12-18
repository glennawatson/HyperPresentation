// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks a raster slot makes its surface again only for a new size or backend, and asks for a new picture only for new data or colours.</summary>
public sealed class RasterSlotTests
{
    /// <summary>A surface's width.</summary>
    private const int Width = 40;

    /// <summary>A length a little over the width.</summary>
    private const double FractionalWidth = 40.9;

    /// <summary>A surface's height.</summary>
    private const int Height = 30;

    /// <summary>A version of the data.</summary>
    private const int Version = 3;

    /// <summary>A key made from the colours.</summary>
    private const uint Key = 7;

    /// <summary>Checks the first use asks for a picture and a repeat of it asks for nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Prepare_AskForAPictureOnlyOnce()
    {
        using var frame = new CpuFrame(Width, Height);
        using var slot = new RasterSlot();

        var first = slot.Prepare(frame.Backend.Surfaces, Width, Height, Version, Key, out var firstStale);
        var again = slot.Prepare(frame.Backend.Surfaces, Width, Height, Version, Key, out var againStale);

        await Assert.That(firstStale).IsTrue();
        await Assert.That(againStale).IsFalse();
        await Assert.That(again).IsSameReferenceAs(first);
        await Assert.That(slot.Surface).IsSameReferenceAs(first);
    }

    /// <summary>Checks new data or new colours ask for a picture on the same surface.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Prepare_NewDataOrColours_AskForAPictureOnTheSameSurface()
    {
        using var frame = new CpuFrame(Width, Height);
        using var slot = new RasterSlot();
        var first = slot.Prepare(frame.Backend.Surfaces, Width, Height, Version, Key, out _);

        var data = slot.Prepare(frame.Backend.Surfaces, Width, Height, Version + 1, Key, out var dataStale);
        var colours = slot.Prepare(frame.Backend.Surfaces, Width, Height, Version + 1, Key + 1, out var coloursStale);

        await Assert.That(dataStale).IsTrue();
        await Assert.That(coloursStale).IsTrue();
        await Assert.That(data).IsSameReferenceAs(first);
        await Assert.That(colours).IsSameReferenceAs(first);
    }

    /// <summary>Checks a new size or a new backend makes a new surface and asks for a picture.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Prepare_NewSizeOrBackend_MakesANewSurface()
    {
        using var frame = new CpuFrame(Width, Height);
        using var other = new CpuFrame(Width, Height);
        using var slot = new RasterSlot();
        var first = slot.Prepare(frame.Backend.Surfaces, Width, Height, Version, Key, out _);

        var taller = slot.Prepare(frame.Backend.Surfaces, Width, Height + 1, Version, Key, out var tallerStale);
        var wider = slot.Prepare(frame.Backend.Surfaces, Width + 1, Height + 1, Version, Key, out var widerStale);
        var elsewhere = slot.Prepare(other.Backend.Surfaces, Width + 1, Height + 1, Version, Key, out var elsewhereStale);

        await Assert.That(tallerStale).IsTrue();
        await Assert.That(widerStale).IsTrue();
        await Assert.That(elsewhereStale).IsTrue();
        await Assert.That(taller).IsNotSameReferenceAs(first);
        await Assert.That(wider).IsNotSameReferenceAs(taller);
        await Assert.That(elsewhere).IsNotSameReferenceAs(wider);
        await Assert.That(elsewhere.Height).IsEqualTo(Height + 1);
    }

    /// <summary>Checks disposing lets the surface go, and the slot makes a new one when used again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_LetsTheSurfaceGo()
    {
        using var frame = new CpuFrame(Width, Height);
        var slot = new RasterSlot();
        _ = slot.Prepare(frame.Backend.Surfaces, Width, Height, Version, Key, out _);

        slot.Dispose();
        var surface = slot.Surface;
        _ = slot.Prepare(frame.Backend.Surfaces, Width, Height, Version, Key, out var stale);
        slot.Dispose();

        await Assert.That(surface).IsNull();
        await Assert.That(stale).IsTrue();
    }

    /// <summary>Checks a length becomes whole pixels held between none and the largest surface.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PixelsOf_HoldsLengthsToWholePixels()
    {
        await Assert.That(RasterSlot.PixelsOf(FractionalWidth)).IsEqualTo(Width);
        await Assert.That(RasterSlot.PixelsOf(-Width)).IsEqualTo(0);
        await Assert.That(RasterSlot.PixelsOf(double.NaN)).IsEqualTo(0);
        await Assert.That(RasterSlot.PixelsOf(double.PositiveInfinity)).IsEqualTo(RasterSlot.LargestSide);
    }
}
