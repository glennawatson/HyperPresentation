// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using System.Runtime.Versioning;
using HyperPresentation.Rendering.Metal;

namespace HyperPresentation.Windowing.Tests;

/// <summary>The Metal backend's tiles and the pieces around them. They hold pixels in managed memory and touch no GPU, so the tests run on every operating system.</summary>
[SupportedOSPlatform("macos")]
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

    /// <summary>How far from the end of the shader text the last real character is.</summary>
    private const int BeforeLast = 2;

    /// <summary>A texture handle as the render thread would keep.</summary>
    private const ulong TextureHandle = 77;

    /// <summary>A new tile has its size, its bytes and pixels to upload, and writing marks it changed.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task TileHoldsPixelsAndTracksChanges()
    {
        ConcurrentQueue<ulong> retired = [];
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
        ConcurrentQueue<ulong> retired = [];
        var bare = new MetalTileSurface(TileWidth, TileHeight, retired);
        bare.Dispose();

        await Assert.That(retired).IsEmpty();

        var uploaded = new MetalTileSurface(TileWidth, TileHeight, retired) { Texture = TextureHandle };
        uploaded.Dispose();
        uploaded.Dispose();

        await Assert.That(retired.ToArray()).IsEquivalentTo([TextureHandle]);
        await Assert.That(uploaded.Texture).IsEqualTo(0UL);
    }

    /// <summary>The factory makes tiles of the size asked that retire their textures to its queue.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task FactoryMakesTiles()
    {
        ConcurrentQueue<ulong> retired = [];
        var factory = new MetalSurfaceFactory(retired);

        using var tile = factory.Create(TileWidth, TileHeight);

        await Assert.That(tile).IsTypeOf<MetalTileSurface>();
        await Assert.That(tile.Width).IsEqualTo(TileWidth);
        await Assert.That(tile.Height).IsEqualTo(TileHeight);
    }

    /// <summary>A machine with no GPU Metal can use gets no device, before anything is asked of Metal.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task DeviceWithoutAGpuIsRefused() =>
        await Assert.That(static () => MetalDevice.Create(0, 0)).Throws<InvalidOperationException>();

    /// <summary>The shader source is null terminated, as Metal's text API needs.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ShaderSourceEndsWithANull()
    {
        var length = MetalShaderSource.Text.Length;
        var last = MetalShaderSource.Text[^1];
        var beforeLast = MetalShaderSource.Text[^BeforeLast];

        await Assert.That(length).IsGreaterThan(1);
        await Assert.That(last).IsEqualTo((byte)0);
        await Assert.That(beforeLast).IsNotEqualTo((byte)0);
    }
}
