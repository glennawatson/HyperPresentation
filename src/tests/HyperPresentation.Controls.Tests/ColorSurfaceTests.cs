// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Rendering;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the surface a colour chooser fills once and shows every frame.</summary>
public sealed class ColorSurfaceTests
{
    /// <summary>The side of a frame.</summary>
    private const int Side = 32;

    /// <summary>The width of a surface.</summary>
    private const int Width = 8;

    /// <summary>The height of a surface.</summary>
    private const int Height = 4;

    /// <summary>The times a surface is filled when it has to be filled again once.</summary>
    private const int Twice = 2;

    /// <summary>The key a fill is made for.</summary>
    private const uint Key = 7;

    /// <summary>Verifies the surface is filled once for one key and size, and again for a new key.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Get_FillsOncePerKey()
    {
        using var frame = new CpuFrame(Side, Side);
        using var surface = new ColorSurface();
        var fills = 0;
        SurfaceWriter<int> writer = (RenderTarget _, in int _) =>
        {
            fills++;
            return true;
        };

        var first = surface.Get(frame.Backend.Surfaces, Width, Height, Key, 0, writer);
        var same = surface.Get(frame.Backend.Surfaces, Width, Height, Key, 0, writer);
        var fillsAfterSame = fills;
        var other = surface.Get(frame.Backend.Surfaces, Width, Height, Key + 1, 0, writer);

        using (Assert.Multiple())
        {
            await Assert.That(same).IsSameReferenceAs(first);
            await Assert.That(other).IsSameReferenceAs(first);
            await Assert.That(fillsAfterSame).IsEqualTo(1);
            await Assert.That(fills).IsEqualTo(Twice);
            await Assert.That(first.Width).IsEqualTo(Width);
        }
    }

    /// <summary>Verifies a new size makes a new surface, which is filled again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Get_NewSize_MakesAndFillsANewSurface()
    {
        using var frame = new CpuFrame(Side, Side);
        using var surface = new ColorSurface();
        var fills = 0;
        SurfaceWriter<int> writer = (RenderTarget _, in int _) =>
        {
            fills++;
            return true;
        };

        var first = surface.Get(frame.Backend.Surfaces, Width, Height, Key, 0, writer);
        var wider = surface.Get(frame.Backend.Surfaces, Width + 1, Height, Key, 0, writer);

        using (Assert.Multiple())
        {
            await Assert.That(wider).IsNotSameReferenceAs(first);
            await Assert.That(wider.Width).IsEqualTo(Width + 1);
            await Assert.That(fills).IsEqualTo(Twice);
        }
    }

    /// <summary>Verifies a new backend makes a new surface, which is filled again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Get_NewBackend_MakesAndFillsANewSurface()
    {
        using var first = new CpuFrame(Side, Side);
        using var second = new CpuFrame(Side, Side);
        using var surface = new ColorSurface();
        var fills = 0;
        SurfaceWriter<int> writer = (RenderTarget _, in int _) =>
        {
            fills++;
            return true;
        };

        _ = surface.Get(first.Backend.Surfaces, Width, Height, Key, 0, writer);
        _ = surface.Get(second.Backend.Surfaces, Width, Height, Key, 0, writer);

        await Assert.That(fills).IsEqualTo(Twice);
    }

    /// <summary>Verifies a surface let go of is made and filled again when asked for, and letting go twice is harmless.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_ThenGet_FillsAgain()
    {
        using var frame = new CpuFrame(Side, Side);
        var surface = new ColorSurface();
        var fills = 0;
        SurfaceWriter<int> writer = (RenderTarget _, in int _) =>
        {
            fills++;
            return true;
        };

        _ = surface.Get(frame.Backend.Surfaces, Width, Height, Key, 0, writer);
        surface.Dispose();
        surface.Dispose();
        _ = surface.Get(frame.Backend.Surfaces, Width, Height, Key, 0, writer);
        surface.Dispose();

        await Assert.That(fills).IsEqualTo(Twice);
    }
}
