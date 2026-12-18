// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using System.Runtime.Versioning;
using HyperPresentation.Rendering.Metal;
using HyperPresentation.Rendering.Metal.ObjectiveC;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Verifies that the GPU objects a Metal tile holds go back to the backend that made them when another backend
/// uploads the tile, or when it is disposed.
/// </summary>
[SupportedOSPlatform("macos26.0")]
public sealed class TileOwnershipTests
{
    /// <summary>The width and height of the tiles.</summary>
    private const int Side = 2;

    /// <summary>Verifies a Metal tile.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MetalTile_HandsTheTextureBackToItsOwner()
    {
        var first = new ConcurrentQueue<ObjectiveCReference>();
        var second = new ConcurrentQueue<ObjectiveCReference>();
        var tile = new MetalTileSurface(Side, Side, first);
        var holds = new CountingObjectiveCHolds();
        using var texture = ObjectiveCReference.Adopt(holds, 1)!;
        using var other = ObjectiveCReference.Adopt(holds, 1 + 1)!;

        var beforeUpload = tile.IsUploadedBy(first);
        _ = tile.TryAttach(texture);
        var onFirst = tile.IsUploadedBy(first);
        _ = tile.TryAttach(texture, first);
        var unchanged = first.IsEmpty;
        _ = tile.TryAttach(other, second);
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
