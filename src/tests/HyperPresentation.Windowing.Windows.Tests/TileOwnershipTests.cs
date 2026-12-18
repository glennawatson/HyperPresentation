// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using System.Runtime.Versioning;
using HyperPresentation.Rendering.Direct3D;
using HyperPresentation.Rendering.Direct3D.Interop;
using HyperPresentation.Rendering.Direct3D12;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Verifies that the GPU objects a Direct3D tile holds go back to the backend that made them when another backend
/// uploads the tile, or when it is disposed.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class TileOwnershipTests
{
    /// <summary>The width and height of the tiles.</summary>
    private const int Side = 2;

    /// <summary>Verifies a Direct3D 11 tile.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Direct3D11Tile_HandsObjectsBackToTheirOwner()
    {
        var first = new ConcurrentQueue<Direct3DRetired>();
        var second = new ConcurrentQueue<Direct3DRetired>();
        var tile = new Direct3DTileSurface(Side, Side, first);
        var texture = new Direct3DObjectHandle(0, ownsHandle: false);
        var view = new Direct3DObjectHandle(0, ownsHandle: false);

        var beforeUpload = tile.IsUploadedBy(first);
        _ = tile.TryAttach(texture, view);
        var onFirst = tile.IsUploadedBy(first);
        _ = tile.TryAttach(texture, view, first);
        var unchanged = first.IsEmpty;
        _ = tile.TryAttach(new(0, ownsHandle: false), view, second);
        var moved = first.Count;
        tile.Dispose();

        await Assert.That(beforeUpload).IsFalse();
        await Assert.That(onFirst).IsTrue();
        await Assert.That(unchanged).IsTrue();
        await Assert.That(moved).IsEqualTo(1);
        await Assert.That(first.Count).IsEqualTo(1);
        await Assert.That(second.Count).IsEqualTo(1);
        await Assert.That(tile.TryAttach(texture, view, second)).IsFalse();
        await Assert.That(second.Count).IsEqualTo(1 + 1);
    }

    /// <summary>Verifies a Direct3D 12 tile.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Direct3D12Tile_HandsTheTextureBackToItsOwner()
    {
        var first = new ConcurrentQueue<Direct3D12Retired>();
        var second = new ConcurrentQueue<Direct3D12Retired>();
        var tile = new Direct3D12TileSurface(Side, Side, first);
        var texture = new Direct3DObjectHandle(0, ownsHandle: false);

        var beforeUpload = tile.IsUploadedBy(first);
        _ = tile.TryAttach(texture);
        var onFirst = tile.IsUploadedBy(first);
        _ = tile.TryAttach(texture, first);
        var unchanged = first.IsEmpty;
        _ = tile.TryAttach(new(0, ownsHandle: false), second);
        var onSecond = tile.IsUploadedBy(second);
        tile.Dispose();

        await Assert.That(beforeUpload).IsFalse();
        await Assert.That(onFirst).IsTrue();
        await Assert.That(unchanged).IsTrue();
        await Assert.That(onSecond).IsTrue();
        await Assert.That(first.Count).IsEqualTo(1);
        await Assert.That(second.Count).IsEqualTo(1);
    }
}
