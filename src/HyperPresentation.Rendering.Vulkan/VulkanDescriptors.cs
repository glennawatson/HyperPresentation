// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Vulkan.Interop;

namespace HyperPresentation.Rendering.Vulkan;

/// <summary>Allocates, fills and frees the descriptor sets that let the tile shader sample a tile image.</summary>
public static class VulkanDescriptors
{
    /// <summary>A size that holds any structure built here.</summary>
    private const int StructSize = 96;

    /// <summary>Allocates one descriptor set. When the pool is full, another pool is made and the set comes from that.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="pipelines">The pipelines that own the pools and the set layout.</param>
    /// <returns>The set.</returns>
    /// <exception cref="InvalidOperationException">The GPU could not allocate a set even from a new pool.</exception>
    public static ulong Allocate(VulkanContext context, VulkanPipelines pipelines)
    {
        var pool = pipelines.DescriptorPool;
        var result = AllocateFrom(context, pipelines.SetLayout, pool, out var set);
        return Complete(context, pipelines, pool, result, set);
    }

    /// <summary>
    /// Takes the answer of an allocation from a pool: a full pool is replaced by a new one and the set comes from that, and the set made is
    /// recorded against its pool. A driver that hands out more sets than a pool was made for never answers that a pool is full.
    /// </summary>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="pipelines">The pipelines that own the pools and the set layout.</param>
    /// <param name="pool">The pool the set was asked of.</param>
    /// <param name="result">The VkResult of the allocation.</param>
    /// <param name="set">The set the allocation gave.</param>
    /// <returns>The set.</returns>
    /// <exception cref="InvalidOperationException">The GPU could not allocate a set even from a new pool.</exception>
    public static ulong Complete(VulkanContext context, VulkanPipelines pipelines, ulong pool, int result, ulong set)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(pipelines);
        if (IsPoolFull(result))
        {
            pool = pipelines.AddDescriptorPool();
            result = AllocateFrom(context, pipelines.SetLayout, pool, out set);
        }

        var made = VkResults.Made(result, set, "The GPU could not allocate a descriptor set.");
        pipelines.RecordSet(made, pool);
        return made;
    }

    /// <summary>Tells whether a failed allocation means the pool has no room, so a new pool can give the set.</summary>
    /// <param name="result">The VkResult of the allocation.</param>
    /// <returns><see langword="true"/> for an exhausted or fragmented pool.</returns>
    public static bool IsPoolFull(int result) => result is VkResultNames.OutOfPoolMemory or VkResultNames.FragmentedPool;

    /// <summary>Points a descriptor set at an image and a sampler.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="set">The descriptor set.</param>
    /// <param name="sampler">The sampler.</param>
    /// <param name="view">The image view.</param>
    public static void Write(VulkanContext context, ulong set, ulong sampler, ulong view)
    {
        Span<byte> image = stackalloc byte[StructSize];
        var imageWriter = new VkWriter(image);
        imageWriter.U64(sampler);
        imageWriter.U64(view);
        imageWriter.U32(VkEnums.LayoutShaderReadOnly);

        Span<byte> write = stackalloc byte[StructSize];
        var writer = new VkWriter(write);
        writer.U32(VkEnums.WriteDescriptorSetType);
        writer.Pointer(0);
        writer.U64(set);
        writer.U32(0);
        writer.U32(0);
        writer.U32(1);
        writer.U32(VkEnums.DescriptorCombinedImageSampler);
        writer.Pointer(VkWriter.AddressOf(image));
        writer.Pointer(0);
        writer.Pointer(0);
        NativeMethods.UpdateDescriptorSets(context.Device, write);
    }

    /// <summary>Returns one descriptor set to the pool it came from.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="pipelines">The pipelines that own the pools.</param>
    /// <param name="set">The set.</param>
    public static void Free(VulkanContext context, VulkanPipelines pipelines, ulong set)
    {
        if (pipelines.TakePoolOf(set, out var pool))
        {
            _ = NativeMethods.FreeDescriptorSets(context.Device, pool, [set]);
        }
    }

    /// <summary>Returns two descriptor sets to the pools they came from.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="pipelines">The pipelines that own the pools.</param>
    /// <param name="first">The first set, or zero.</param>
    /// <param name="second">The second set, or zero.</param>
    public static void Free(VulkanContext context, VulkanPipelines pipelines, ulong first, ulong second)
    {
        Free(context, pipelines, first);
        Free(context, pipelines, second);
    }

    /// <summary>Allocates one set from one pool.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="layout">The set layout.</param>
    /// <param name="pool">The pool.</param>
    /// <param name="set">Receives the set.</param>
    /// <returns>The VkResult.</returns>
    private static int AllocateFrom(VulkanContext context, ulong layout, ulong pool, out ulong set)
    {
        Span<byte> info = stackalloc byte[StructSize];
        var writer = new VkWriter(info);
        writer.U32(VkEnums.DescriptorSetAllocateInfoType);
        writer.Pointer(0);
        writer.U64(pool);
        writer.U32(1);
        writer.Pointer(VkWriter.AddressOf(new ReadOnlySpan<ulong>(in layout)));
        return NativeMethods.AllocateDescriptorSets(context.Device, info, out set);
    }
}
