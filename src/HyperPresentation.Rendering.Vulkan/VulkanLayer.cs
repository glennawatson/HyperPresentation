// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Rendering.Vulkan.Interop;
using HyperPresentation.Windowing;

namespace HyperPresentation.Rendering.Vulkan;

/// <summary>The image a fading layer is drawn into, the size of the frame, and the descriptor set that draws it over the frame.</summary>
[DebuggerDisplay("VulkanLayer: {Target}")]
public sealed class VulkanLayer : IDisposable
{
    /// <summary>The context.</summary>
    private readonly VulkanContext _context;

    /// <summary>The pipelines that own the descriptor pool.</summary>
    private readonly VulkanPipelines _pipelines;

    /// <summary>Initializes a new instance of the <see cref="VulkanLayer"/> class.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="pipelines">The pipelines the layer is drawn with.</param>
    /// <param name="width">The frame width in pixels.</param>
    /// <param name="height">The frame height in pixels.</param>
    /// <exception cref="InvalidOperationException">The GPU could not create the layer.</exception>
    public VulkanLayer(VulkanContext context, VulkanPipelines pipelines, int width, int height)
    {
        _context = context;
        _pipelines = pipelines;
        Target = new(context, pipelines.RenderPass, width, height, VkEnums.ImageUsageColorAttachment | VkEnums.ImageUsageSampled);
        Set = DisposeOnFailure.Make(Target, this, static (_, layer) => VulkanDescriptors.Allocate(layer._context, layer._pipelines));

        // The layer is drawn over the frame pixel for pixel, so it is sampled at its nearest texel.
        VulkanDescriptors.Write(context, Set, pipelines.NearestSampler, Target.Image.View);
    }

    /// <summary>Gets the image and framebuffer the layer is drawn into.</summary>
    public VulkanFrameTarget Target { get; }

    /// <summary>Gets the descriptor set that samples the layer.</summary>
    public ulong Set { get; }

    /// <inheritdoc/>
    public void Dispose()
    {
        VulkanDescriptors.Free(_context, _pipelines, Set);
        Target.Dispose();
    }
}
