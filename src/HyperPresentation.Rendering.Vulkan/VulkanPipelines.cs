// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Rendering.Vulkan.Interop;

namespace HyperPresentation.Rendering.Vulkan;

/// <summary>The fixed objects every frame uses: the render pass, the layouts, the two pipelines, the samplers and the pools of descriptor sets.</summary>
[DebuggerDisplay("VulkanPipelines: {DescriptorPools.Count} pools")]
public sealed class VulkanPipelines : IDisposable
{
    /// <summary>The most descriptor sets one pool holds.</summary>
    private const uint TilesPerPool = 8192;

    /// <summary>The context.</summary>
    private readonly VulkanContext _context;

    /// <summary>The descriptor pools, oldest first. Sets come from the last one.</summary>
    private readonly List<ulong> _pools = [];

    /// <summary>The pool each live set came from, so a set returns to its own pool.</summary>
    private readonly Dictionary<ulong, ulong> _poolOfSet = [];

    /// <summary>Initializes a new instance of the <see cref="VulkanPipelines"/> class.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <exception cref="InvalidOperationException">The GPU rejected an object.</exception>
    public VulkanPipelines(VulkanContext context)
    {
        _context = context;
        RenderPass = VulkanPipelineParts.CreateRenderPass(context);
        SetLayout = VulkanPipelineParts.CreateSetLayout(context);
        PipelineLayout = VulkanPipelineParts.CreatePipelineLayout(context, SetLayout);
        _pools.Add(VulkanPipelineParts.CreateDescriptorPool(context));
        NearestSampler = VulkanPipelineParts.CreateSampler(context, VkEnums.FilterNearest);
        LinearSampler = VulkanPipelineParts.CreateSampler(context, VkEnums.FilterLinear);
        var vertex = VulkanPipelineParts.CreateShaderModule(context, VulkanShaderCode.Vertex);
        var tileFragment = VulkanPipelineParts.CreateShaderModule(context, VulkanShaderCode.TileFragment);
        var solidFragment = VulkanPipelineParts.CreateShaderModule(context, VulkanShaderCode.SolidFragment);
        TilePipeline = VulkanPipelineParts.CreatePipeline(context, vertex, tileFragment, PipelineLayout, RenderPass);
        SolidPipeline = VulkanPipelineParts.CreatePipeline(context, vertex, solidFragment, PipelineLayout, RenderPass);
        VulkanPipelineParts.DestroyShaderModules(context, vertex, tileFragment, solidFragment);
    }

    /// <summary>Gets the most descriptor sets one pool holds. A pool that is full is followed by another, so this is not a limit on the tiles.</summary>
    public static uint MaxTiles => TilesPerPool;

    /// <summary>Gets the render pass that draws onto the frame image.</summary>
    public ulong RenderPass { get; }

    /// <summary>Gets the layout of the descriptor set that holds one tile.</summary>
    public ulong SetLayout { get; }

    /// <summary>Gets the layout shared by both pipelines.</summary>
    public ulong PipelineLayout { get; }

    /// <summary>Gets the pool the tile descriptor sets come from now.</summary>
    public ulong DescriptorPool => _pools[^1];

    /// <summary>Gets every descriptor pool, oldest first.</summary>
    public IReadOnlyList<ulong> DescriptorPools => _pools;

    /// <summary>Gets the sampler that picks the nearest texel.</summary>
    public ulong NearestSampler { get; }

    /// <summary>Gets the sampler that blends the four nearest texels.</summary>
    public ulong LinearSampler { get; }

    /// <summary>Gets the pipeline that draws a tile.</summary>
    public ulong TilePipeline { get; }

    /// <summary>Gets the pipeline that fills a rectangle.</summary>
    public ulong SolidPipeline { get; }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => VulkanPipelineParts.Destroy(_context, this);

    /// <summary>Makes another descriptor pool, which every new set is taken from.</summary>
    /// <returns>The new pool.</returns>
    /// <exception cref="InvalidOperationException">The GPU rejected the pool.</exception>
    public ulong AddDescriptorPool()
    {
        var pool = VulkanPipelineParts.CreateDescriptorPool(_context);
        _pools.Add(pool);
        return pool;
    }

    /// <summary>Remembers which pool a set came from.</summary>
    /// <param name="set">The set.</param>
    /// <param name="pool">The pool.</param>
    public void RecordSet(ulong set, ulong pool) => _poolOfSet[set] = pool;

    /// <summary>Forgets a set and says which pool it came from.</summary>
    /// <param name="set">The set.</param>
    /// <param name="pool">Receives the pool.</param>
    /// <returns><see langword="true"/> when the set was one of this object's live sets.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TakePoolOf(ulong set, out ulong pool) => _poolOfSet.Remove(set, out pool);
}
