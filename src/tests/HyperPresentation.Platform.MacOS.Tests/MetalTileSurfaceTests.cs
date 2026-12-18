// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using HyperPresentation.Rendering.Metal;
using HyperPresentation.Rendering.Metal.ObjectiveC;
using HyperPresentation.Testing;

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

    /// <summary>The serial of the last frame a test says drew the tile.</summary>
    private const long LastSerial = 7;

    /// <summary>An address that stands for a texture; the tile only hands it on, so no GPU is needed.</summary>
    private const nint StandInTexture = 0x3000;

    /// <summary>A new tile has its size, its bytes and pixels to upload, and writing marks it changed.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task TileHoldsPixelsAndTracksChanges()
    {
        ConcurrentQueue<ObjectiveCReference> retired = [];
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
        ConcurrentQueue<ObjectiveCReference> retired = [];
        var bare = new MetalTileSurface(TileWidth, TileHeight, retired);
        bare.Dispose();
        var noneRetired = retired.IsEmpty;

        var holds = new CountingObjectiveCHolds();
        using var texture = ObjectiveCReference.Adopt(holds, StandInTexture)!;
        var uploaded = new MetalTileSurface(TileWidth, TileHeight, retired);
        var attached = uploaded.TryAttach(texture);
        Disposal.Twice(uploaded);

        using (Assert.Multiple())
        {
            await Assert.That(attached).IsTrue();
            await Assert.That(noneRetired).IsTrue();
            await Assert.That(retired.Count).IsEqualTo(1);
            await Assert.That(retired.TryPeek(out var first) && ReferenceEquals(first, texture)).IsTrue();
            await Assert.That(uploaded.Texture).IsNull();
            await Assert.That(uploaded.IsDisposed).IsTrue();

            // The tile hands the texture on rather than giving its hold back, as the GPU may still be reading it.
            await Assert.That(holds.Releases).IsEqualTo(0);
        }
    }

    /// <summary>A texture the render thread made for a tile that was disposed meanwhile is retired at once, and the tile keeps none and gives no pixels.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task TextureAttachedToADisposedTileIsRetired()
    {
        ConcurrentQueue<ObjectiveCReference> retired = [];
        using var texture = ObjectiveCReference.Adopt(new CountingObjectiveCHolds(), StandInTexture)!;
        var tile = new MetalTileSurface(TileWidth, TileHeight, retired);
        tile.Dispose();

        var attached = tile.TryAttach(texture);
        var leased = tile.TryLease(out _);

        using (Assert.Multiple())
        {
            await Assert.That(attached).IsFalse();
            await Assert.That(leased).IsFalse();
            await Assert.That(tile.Texture).IsNull();
            await Assert.That(retired.Count).IsEqualTo(1);
        }
    }

    /// <summary>A lease keeps the pixels readable while the tile is disposed, and the tile remembers which frame last drew it.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task LeaseOutlivesDisposeAndTileRemembersItsLastFrame()
    {
        ConcurrentQueue<ObjectiveCReference> retired = [];
        var tile = new MetalTileSurface(TileWidth, TileHeight, retired) { LastUsedSerial = LastSerial };
        var leased = tile.TryLease(out var pixels);
        var length = pixels.Length;
        tile.Dispose();
        var stillReadable = pixels.Length == length;
        tile.EndLease();

        using (Assert.Multiple())
        {
            await Assert.That(leased).IsTrue();
            await Assert.That(stillReadable).IsTrue();
            await Assert.That(tile.LastUsedSerial).IsEqualTo(LastSerial);
        }
    }

    /// <summary>The factory makes tiles of the size asked that retire their textures to its queue.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task FactoryMakesTiles()
    {
        ConcurrentQueue<ObjectiveCReference> retired = [];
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
