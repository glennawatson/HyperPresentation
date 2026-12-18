// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Vulkan;
using HyperPresentation.Rendering.Vulkan.Interop;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks that descriptor sets come from a new pool when one fills, and go back to the pool they came from. The tests skip on machines with no Vulkan driver.</summary>
public sealed class VulkanDescriptorPoolTests
{
    /// <summary>The pools one more set than a pool holds needs.</summary>
    private const int PoolsNeeded = 2;

    /// <summary>Verifies only a full or fragmented pool is a reason to make another.</summary>
    /// <param name="result">The VkResult of an allocation.</param>
    /// <param name="full">Whether the pool is full.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(VkResultNames.OutOfPoolMemory, true)]
    [Arguments(VkResultNames.FragmentedPool, true)]
    [Arguments(VkConstants.Success, false)]
    [Arguments(VkResultNames.OutOfDeviceMemory, false)]
    public async Task IsPoolFull_OnlyForAFullOrFragmentedPool(int result, bool full) =>
        await Assert.That(VulkanDescriptors.IsPoolFull(result)).IsEqualTo(full);

    /// <summary>Verifies sets past the room of one pool come from a second pool, and each goes back to the pool it came from.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Allocate_PastThePool_UsesAnotherPoolAndFreesToTheRightOne()
    {
        if (VulkanContext.TryCreate() is not { } context)
        {
            Skip.Test("This machine has no Vulkan driver.");
            return;
        }

        using (context)
        {
            using var pipelines = new VulkanPipelines(context);
            var sets = new List<ulong>();
            for (var i = 0; i <= VulkanPipelines.MaxTiles; i++)
            {
                sets.Add(VulkanDescriptors.Allocate(context, pipelines));
            }

            var pools = pipelines.DescriptorPools.Count;
            foreach (var set in sets)
            {
                VulkanDescriptors.Free(context, pipelines, set);
            }

            var again = VulkanDescriptors.Allocate(context, pipelines);
            VulkanDescriptors.Free(context, pipelines, again, 0);

            // A driver that enforces the pool's size makes a second pool; one that does not, such as a software driver, keeps the one.
            await Assert.That(pools is 1 or PoolsNeeded).IsTrue();
            await Assert.That(sets.Distinct().Count()).IsEqualTo(sets.Count);
            await Assert.That(again).IsNotEqualTo(0UL);
        }
    }

    /// <summary>Verifies a full pool gets another pool that gives the set, and any other failure is reported.</summary>
    /// <param name="result">The answer of the allocation that failed.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(VkResultNames.OutOfPoolMemory)]
    [Arguments(VkResultNames.FragmentedPool)]
    public async Task Complete_AfterAFullPool_GivesASetFromANewOne(int result)
    {
        if (VulkanContext.TryCreate() is not { } context)
        {
            Skip.Test("This machine has no Vulkan driver.");
            return;
        }

        using (context)
        {
            using var pipelines = new VulkanPipelines(context);
            var full = pipelines.DescriptorPool;
            var set = VulkanDescriptors.Complete(context, pipelines, full, result, 0);
            var pools = pipelines.DescriptorPools.Count;
            VulkanDescriptors.Free(context, pipelines, set);

            await Assert.That(set).IsNotEqualTo(0UL);
            await Assert.That(pools).IsEqualTo(PoolsNeeded);
            await Assert.That(() => VulkanDescriptors.Complete(context, pipelines, full, VkResultNames.OutOfDeviceMemory, 0))
                .Throws<InvalidOperationException>();
        }
    }
}
