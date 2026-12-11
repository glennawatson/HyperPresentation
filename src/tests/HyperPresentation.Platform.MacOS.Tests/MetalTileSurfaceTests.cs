// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using HyperPresentation.Rendering.Metal;
using HyperPresentation.Testing;
using Metal;

namespace HyperPresentation.Platform.MacOS.Tests;

/// <summary>The Metal backend's tiles and the pieces around them.</summary>
public sealed class MetalTileSurfaceTests
{
    /// <summary>The tile width in pixels.</summary>
    private const int TileWidth = 6;

    /// <summary>The tile height in pixels.</summary>
    private const int TileHeight = 4;

    /// <summary>The bytes per pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The value the writer puts in every byte.</summary>
    private const byte Written = 0x42;

    /// <summary>The reason a test skips on a Mac with no GPU Metal can use.</summary>
    private const string NoGpu = "This Mac has no GPU Metal can use.";

    /// <summary>A new tile has its size, its bytes and pixels to upload, and writing marks it changed.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task TileHoldsPixelsAndTracksChanges()
    {
        ConcurrentQueue<IMTLTexture> retired = [];
        using var tile = new MetalTileSurface(TileWidth, TileHeight, retired);

        await Assert.That(tile.Width).IsEqualTo(TileWidth);
        await Assert.That(tile.Height).IsEqualTo(TileHeight);
        await Assert.That(tile.ByteSize).IsGreaterThanOrEqualTo(TileWidth * TileHeight * BytesPerPixel);
        await Assert.That(tile.Stride).IsGreaterThanOrEqualTo(TileWidth * BytesPerPixel);

        // A new tile has never been uploaded, so it counts as changed; taking the flag clears it.
        await Assert.That(tile.TakeDirty()).IsTrue();
        await Assert.That(tile.TakeDirty()).IsFalse();

        var written = tile.Write(Written, static (target, in value) =>
        {
            target.Pixels.Fill(value);
            return true;
        });

        await Assert.That(written).IsTrue();
        await Assert.That(tile.Pixels[0]).IsEqualTo(Written);
        await Assert.That(tile.TakeDirty()).IsTrue();
    }

    /// <summary>A tile with no texture leaves nothing to release, and a tile with one hands the texture to the queue once.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task DisposeRetiresTheTexture()
    {
        if (MTLDevice.SystemDefault is not { } device)
        {
            Skip.Test(NoGpu);
            return;
        }

        using (device)
        {
            ConcurrentQueue<IMTLTexture> retired = [];
            var bare = new MetalTileSurface(TileWidth, TileHeight, retired);
            bare.Dispose();
            var noneRetired = retired.IsEmpty;

            using var descriptor = MTLTextureDescriptor.CreateTexture2DDescriptor(MTLPixelFormat.BGRA8Unorm, TileWidth, TileHeight, false);
            using var texture = device.CreateTexture(descriptor)!;
            var uploaded = new MetalTileSurface(TileWidth, TileHeight, retired) { Texture = texture };
            Disposal.Twice(uploaded);

            using (Assert.Multiple())
            {
                await Assert.That(noneRetired).IsTrue();
                await Assert.That(retired.Count).IsEqualTo(1);
                await Assert.That(retired.TryPeek(out var first) && ReferenceEquals(first, texture)).IsTrue();
                await Assert.That(uploaded.Texture).IsNull();
            }
        }
    }

    /// <summary>The factory makes tiles of the size asked that retire their textures to its queue.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task FactoryMakesTiles()
    {
        ConcurrentQueue<IMTLTexture> retired = [];
        var factory = new MetalSurfaceFactory(retired);

        using var tile = factory.Create(TileWidth, TileHeight);

        await Assert.That(tile).IsTypeOf<MetalTileSurface>();
        await Assert.That(tile.Width).IsEqualTo(TileWidth);
        await Assert.That(tile.Height).IsEqualTo(TileHeight);
    }

    /// <summary>The shader source holds the vertex and fragment functions the pipeline asks for.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ShaderSourceHoldsThePipelineFunctions()
    {
        using (Assert.Multiple())
        {
            await Assert.That(MetalShaderSource.Text).Contains($"{MetalShaderSource.VertexFunction}(");
            await Assert.That(MetalShaderSource.Text).Contains($"{MetalShaderSource.FragmentFunction}(");
        }
    }
}
