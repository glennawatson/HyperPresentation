// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using HyperPresentation.Rendering.Vulkan;
using HyperPresentation.Rendering.Vulkan.Interop;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks how a Vulkan tile hands its GPU objects to the render thread when it is disposed, from any thread. The tests skip on machines with no Vulkan driver.</summary>
public sealed class VulkanTileSurfaceTests
{
    /// <summary>Why a test is skipped with no driver.</summary>
    private const string NoDriver = "This machine has no Vulkan driver.";

    /// <summary>The side of the test tiles.</summary>
    private const int Side = 4;

    /// <summary>The bytes in a pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>A descriptor set the tests pretend the render thread made for the nearest filter.</summary>
    private const ulong Nearest = 11;

    /// <summary>A descriptor set the tests pretend the render thread made for the linear filter.</summary>
    private const ulong Linear = 12;

    /// <summary>The number of threads that dispose one tile at the same time.</summary>
    private const int Threads = 8;

    /// <summary>Verifies a tile has no GPU objects before the first upload, and is dirty so the first frame uploads it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NewTile_HasNoGpuObjectsAndIsDirty()
    {
        ConcurrentQueue<VulkanRetired> retired = new();
        using var tile = new VulkanTileSurface(Side, Side, retired);

        await Assert.That(tile.Image).IsNull();
        await Assert.That(tile.NearestSet).IsEqualTo(0UL);
        await Assert.That(tile.LinearSet).IsEqualTo(0UL);
        await Assert.That(tile.TakeDirty()).IsTrue();
        await Assert.That(tile.TakeDirty()).IsFalse();
    }

    /// <summary>Verifies a write marks the tile dirty again, once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Write_MarksTheTileDirtyOnce()
    {
        ConcurrentQueue<VulkanRetired> retired = new();
        using var tile = new VulkanTileSurface(Side, Side, retired);
        _ = tile.TakeDirty();

        var written = tile.Write(0, static (_, in _) => true);

        await Assert.That(written).IsTrue();
        await Assert.That(tile.TakeDirty()).IsTrue();
        await Assert.That(tile.TakeDirty()).IsFalse();
    }

    /// <summary>Verifies a lease gives the pixels while the tile lives and nothing once it is disposed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryLease_OnlyWhileTheTileLives()
    {
        ConcurrentQueue<VulkanRetired> retired = new();
        var tile = new VulkanTileSurface(Side, Side, retired);

        var leased = tile.TryLease(out var pixels);
        var length = pixels.Length;
        tile.EndLease();
        tile.Dispose();
        var leasedAfter = tile.TryLease(out _);

        await Assert.That(leased).IsTrue();
        await Assert.That(length).IsEqualTo(tile.Width * tile.Height * BytesPerPixel);
        await Assert.That(leasedAfter).IsFalse();
        await Assert.That(tile.IsDisposed).IsTrue();
    }

    /// <summary>Verifies GPU objects attached to a live tile are kept, and go to the retired queue once when the tile is disposed, however often.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_RetiresTheGpuObjectsOnce()
    {
        if (VulkanContext.TryCreate() is not { } context)
        {
            Skip.Test(NoDriver);
            return;
        }

        using (context)
        {
            ConcurrentQueue<VulkanRetired> retired = new();
            var tile = new VulkanTileSurface(Side, Side, retired);
            using var image = new VulkanImage(context, Side, Side, VkEnums.ImageUsageTransferDestination | VkEnums.ImageUsageSampled);

            var kept = tile.TryAttach(image, Nearest, Linear);
            var nearestSet = tile.NearestSet;
            var linearSet = tile.LinearSet;
            var beforeDispose = retired.Count;
            tile.Dispose();
            tile.Dispose();

            await Assert.That(kept).IsTrue();
            await Assert.That(tile.Image).IsNull();
            await Assert.That(nearestSet).IsEqualTo(Nearest);
            await Assert.That(linearSet).IsEqualTo(Linear);
            await Assert.That(beforeDispose).IsEqualTo(0);
            await Assert.That(retired.ToArray()).IsEquivalentTo([new VulkanRetired(image, Nearest, Linear)]);
        }
    }

    /// <summary>Verifies GPU objects made for a tile that was disposed meanwhile are refused and retired, so they are freed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryAttach_AfterDispose_RetiresAtOnce()
    {
        if (VulkanContext.TryCreate() is not { } context)
        {
            Skip.Test(NoDriver);
            return;
        }

        using (context)
        {
            ConcurrentQueue<VulkanRetired> retired = new();
            var tile = new VulkanTileSurface(Side, Side, retired);
            using var image = new VulkanImage(context, Side, Side, VkEnums.ImageUsageTransferDestination | VkEnums.ImageUsageSampled);
            tile.Dispose();

            var kept = tile.TryAttach(image, Nearest, Linear);

            await Assert.That(kept).IsFalse();
            await Assert.That(tile.Image).IsNull();
            await Assert.That(retired.ToArray()).IsEquivalentTo([new VulkanRetired(image, Nearest, Linear)]);
        }
    }

    /// <summary>Verifies tiles disposed from many threads at once give their GPU objects to the queue exactly once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_FromManyThreads_RetiresOnce()
    {
        if (VulkanContext.TryCreate() is not { } context)
        {
            Skip.Test(NoDriver);
            return;
        }

        using (context)
        {
            ConcurrentQueue<VulkanRetired> retired = new();
            var tile = new VulkanTileSurface(Side, Side, retired);
            using var image = new VulkanImage(context, Side, Side, VkEnums.ImageUsageTransferDestination | VkEnums.ImageUsageSampled);
            _ = tile.TryAttach(image, Nearest, Linear);

            await Task.WhenAll(Enumerable.Range(0, Threads).Select(_ => Task.Run(tile.Dispose)));

            await Assert.That(retired.Count).IsEqualTo(1);
        }
    }
}
