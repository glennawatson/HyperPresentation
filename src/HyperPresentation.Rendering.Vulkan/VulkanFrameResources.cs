// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using System.Diagnostics;
using HyperPresentation.Rendering.Vulkan.Interop;

namespace HyperPresentation.Rendering.Vulkan;

/// <summary>Everything a frame uses on the GPU: the fixed pipelines, the command buffer, the image being drawn into and the staging buffer for tile uploads.</summary>
[DebuggerDisplay("VulkanFrameResources")]
public sealed class VulkanFrameResources : IDisposable
{
    /// <summary>The smallest staging buffer, so small frames do not recreate it often.</summary>
    private const int MinimumStaging = 1 << 20;

    /// <summary>Initializes a new instance of the <see cref="VulkanFrameResources"/> class.</summary>
    /// <param name="context">The Vulkan context.</param>
    public VulkanFrameResources(VulkanContext context)
    {
        Context = context;
        Pipelines = new(context);
        Commands = new(context);
    }

    /// <summary>Gets the Vulkan context.</summary>
    public VulkanContext Context { get; }

    /// <summary>Gets the fixed pipelines.</summary>
    public VulkanPipelines Pipelines { get; }

    /// <summary>Gets the command buffer.</summary>
    public VulkanFrameCommands Commands { get; }

    /// <summary>Gets the GPU objects of tiles that were disposed and wait for the next frame to free them.</summary>
    public ConcurrentQueue<VulkanRetired> Retired { get; } = new();

    /// <summary>Gets the image being drawn into, or <see langword="null"/> before the first resize.</summary>
    public VulkanFrameTarget? TargetOrNull { get; private set; }

    /// <summary>Gets the image being drawn into.</summary>
    /// <exception cref="InvalidOperationException">The backend has not been resized yet.</exception>
    public VulkanFrameTarget Target => TargetOrNull ?? throw new InvalidOperationException("The Vulkan backend has no size yet.");

    /// <summary>Gets the staging buffer, or <see langword="null"/> before the first upload.</summary>
    public VulkanBuffer? Staging { get; private set; }

    /// <summary>Gets the layer a fade draws into, or <see langword="null"/> until a frame of this size fades.</summary>
    public VulkanLayer? LayerOrNull { get; private set; }

    /// <inheritdoc/>
    public void Dispose()
    {
        _ = NativeMethods.DeviceWaitIdle(Context.Device);
        LayerOrNull?.Dispose();
        Staging?.Dispose();
        TargetOrNull?.Dispose();
        Commands.Dispose();
        Pipelines.Dispose();
    }

    /// <summary>Gets the layer a fade draws into, making it for the current size on first use.</summary>
    /// <returns>The layer.</returns>
    /// <exception cref="InvalidOperationException">The backend has not been resized yet, or the GPU could not create the layer.</exception>
    public VulkanLayer EnsureLayer() => LayerOrNull ??= new(Context, Pipelines, Target.Width, Target.Height);

    /// <summary>Replaces the frame image with one of a new size.</summary>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    public void Resize(int width, int height)
    {
        _ = NativeMethods.DeviceWaitIdle(Context.Device);
        TargetOrNull?.Dispose();
        TargetOrNull = null;
        LayerOrNull?.Dispose();
        LayerOrNull = null;
        if (width <= 0 || height <= 0)
        {
            return;
        }

        var target = new VulkanFrameTarget(Context, Pipelines.RenderPass, width, height);

        // A lost device cannot take the first barrier, and every frame on it is dropped anyway.
        if (Commands.Begin())
        {
            VulkanCommands.Barrier(
                Commands.Buffer,
                target.Image.Handle,
                new(VkEnums.LayoutUndefined, VkEnums.LayoutColorAttachment, 0, VkEnums.AccessColorAttachmentWrite, VkEnums.StageTopOfPipe, VkEnums.StageColorAttachmentOutput));
            _ = Commands.SubmitAndWait();
        }

        TargetOrNull = target;
    }

    /// <summary>Makes sure the staging buffer holds at least a number of bytes.</summary>
    /// <param name="bytes">The bytes needed.</param>
    /// <returns>The staging buffer.</returns>
    public VulkanBuffer EnsureStaging(int bytes)
    {
        if (Staging is { } staging && staging.Size >= bytes)
        {
            return staging;
        }

        Staging?.Dispose();
        var made = new VulkanBuffer(Context, Math.Max(bytes, MinimumStaging), VkEnums.BufferUsageTransferSource | VkEnums.BufferUsageTransferDestination);
        Staging = made;
        return made;
    }

    /// <summary>Frees the GPU objects of tiles that were disposed, which is safe because the last frame has finished.</summary>
    /// <param name="retired">The queue of disposed tiles' objects.</param>
    public void ReleaseRetired(ConcurrentQueue<VulkanRetired> retired)
    {
        while (retired.TryDequeue(out var tile))
        {
            VulkanDescriptors.Free(Context, Pipelines, tile.NearestSet, tile.LinearSet);
            tile.Image.Dispose();
        }
    }
}
