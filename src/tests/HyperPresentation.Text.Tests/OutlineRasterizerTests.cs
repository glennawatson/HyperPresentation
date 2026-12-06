// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Cpu;

namespace HyperPresentation.Text.Tests;

/// <summary>Checks the reusable public outline rasterizer on actual mask bytes and a backend surface.</summary>
public sealed class OutlineRasterizerTests
{
    /// <summary>The square test surface size.</summary>
    private const int Side = 4;

    /// <summary>The stride of a mask with extra row padding.</summary>
    private const int Stride = 6;

    /// <summary>The byte kept in the mask padding.</summary>
    private const byte Padding = 17;

    /// <summary>The coverage of a full pixel.</summary>
    private const byte Full = byte.MaxValue;

    /// <summary>A translucent straight-alpha color.</summary>
    private const uint Ink = 0x80804020;

    /// <summary>The B, G, R, and A components of the premultiplied ink.</summary>
    private static readonly byte[] Premultiplied = [0x10, 0x20, 0x40, 0x80];

    /// <summary>The directed contours of a square with a one-pixel hole.</summary>
    private static readonly OutlineEdge[] WithHole =
    [
        new(0, 0, Side, 0), new(Side, 0, Side, Side), new(Side, Side, 0, Side), new(0, Side, 0, 0),
        new(1, 1, 1, 1 + 1), new(1, 1 + 1, 1 + 1, 1 + 1), new(1 + 1, 1 + 1, 1 + 1, 1), new(1 + 1, 1, 1, 1),
    ];

    /// <summary>Checks winding, row padding and clearing the same storage for another outline.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WriteMask_LeavesHolesAndDoesNotKeepThePreviousOutline()
    {
        var rasterizer = new OutlineRasterizer();
        var mask = new byte[Stride * Side];
        mask.AsSpan().Fill(Padding);
        rasterizer.WriteMask(WithHole, Side, Side, mask, Stride);
        var full = mask[0];
        var hole = mask[Stride + 1];
        var padding = mask[Side];
        rasterizer.WriteMask([], Side, Side, mask, Stride);

        await Assert.That(full).IsEqualTo(Full);
        await Assert.That(hole).IsEqualTo(0);
        await Assert.That(padding).IsEqualTo(Padding);
        await Assert.That(mask[0]).IsEqualTo(0);
        await Assert.That(mask[Side]).IsEqualTo(Padding);
    }

    /// <summary>Checks that the writer multiplies straight-alpha color and clears untouched pixels of an existing surface.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WriteSurface_ReplacesPixelsWithPremultipliedInk()
    {
        var rasterizer = new OutlineRasterizer();
        using var surface = new CpuPixelSurface(Side, Side);
        _ = rasterizer.WriteSurface(surface, WithHole.AsSpan(0, Side), Ink);
        var accepted = rasterizer.WriteSurface(surface, WithHole, Ink);
        var pixels = surface.Pixels.ToArray();
        var hole = surface.Stride + sizeof(uint);

        await Assert.That(accepted).IsTrue();
        await Assert.That(pixels[..sizeof(uint)]).IsEquivalentTo(Premultiplied);
        await Assert.That(pixels[hole..(hole + sizeof(uint))]).IsEquivalentTo(new byte[sizeof(uint)]);
    }

    /// <summary>Checks that far off-screen edges clip at the surface and invalid input is rejected.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WriteMask_ClipsLargeEdgesAndRejectsInvalidInput()
    {
        var rasterizer = new OutlineRasterizer();
        var mask = new byte[Side * Side];
        OutlineEdge[] large = [new(float.MinValue, 0, float.MinValue, Side), new(float.MaxValue, Side, float.MaxValue, 0)];
        rasterizer.WriteMask(large, Side, Side, mask, Side);

        await Assert.That(mask[0]).IsEqualTo(Full);
        await Assert.That(() => rasterizer.WriteMask([new(float.NaN, 0, 0, 1)], Side, Side, mask, Side)).Throws<ArgumentException>();
        await Assert.That(() => rasterizer.WriteMask([], Side, Side, mask.AsSpan(0, 1), Side)).Throws<ArgumentException>();
    }
}
