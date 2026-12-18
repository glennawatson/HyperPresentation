// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Rendering.Vulkan.Interop;

namespace HyperPresentation.Rendering.Vulkan;

/// <summary>
/// The device commands a frame calls, with typed handles, enumerations and structures. Each one is the Vulkan command of the same name
/// without its <c>vk</c> prefix, called through the loader's export. A call needs no raw pointer: structures go in by <see langword="in"/>
/// reference or as spans, and results come back as a VkResult, or through <see langword="out"/>.
/// </summary>
/// <remarks>
/// The loader's exports dispatch on the first argument's handle (the command buffer, queue or device), so each call finds its own
/// device's driver function. Vulkan requires that handle to be valid and not in use by another thread where the command's
/// "Host Synchronization" section in the specification says it is externally synchronized: a command buffer and its pool are, so
/// record into one command buffer from one thread at a time. The handles come from <see cref="VulkanContext"/> and
/// <see cref="VulkanFrameCommands"/>, so a caller cannot make one up.
/// </remarks>
[DebuggerDisplay("VulkanDeviceCalls")]
public sealed class VulkanDeviceCalls
{
    /// <summary>The device the commands belong to.</summary>
    private readonly VkDevice _device;

    /// <summary>Whether the device was made with the swapchain extension, which the swapchain commands need.</summary>
    private readonly bool _hasSwapchain;

    /// <summary>Initializes a new instance of the <see cref="VulkanDeviceCalls"/> class.</summary>
    /// <param name="device">The device.</param>
    /// <param name="hasSwapchain">Whether the device was made with the swapchain extension.</param>
    internal VulkanDeviceCalls(VkDevice device, bool hasSwapchain)
    {
        _device = device;
        _hasSwapchain = hasSwapchain;
    }

    /// <summary>Gets the device the commands belong to.</summary>
    public VkDevice Device => _device;

    /// <summary>Gets a value indicating whether the device was made with the swapchain extension, so the swapchain commands may be called.</summary>
    public bool HasSwapchain => _hasSwapchain;

    /// <summary>Calls <c>vkResetCommandPool</c>, which returns every command buffer of the pool to the initial state and keeps the pool's memory.</summary>
    /// <param name="pool">The pool. None of its command buffers may be pending on the GPU (Vulkan specification, vkResetCommandPool).</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int ResetCommandPool(VkCommandPool pool) => NativeMethods.ResetCommandPool(_device.Value, pool.Value, 0);

    /// <summary>Calls <c>vkBeginCommandBuffer</c>.</summary>
    /// <param name="commandBuffer">The command buffer, in the initial state.</param>
    /// <param name="info">The VkCommandBufferBeginInfo.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int BeginCommandBuffer(VkCommandBuffer commandBuffer, ReadOnlySpan<byte> info) => NativeMethods.BeginCommandBuffer(commandBuffer.Value, info);

    /// <summary>Calls <c>vkEndCommandBuffer</c>.</summary>
    /// <param name="commandBuffer">The command buffer, in the recording state.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int EndCommandBuffer(VkCommandBuffer commandBuffer) => NativeMethods.EndCommandBuffer(commandBuffer.Value);

    /// <summary>Calls <c>vkCmdPipelineBarrier</c> with one image barrier and no memory or buffer barriers.</summary>
    /// <param name="commandBuffer">The command buffer.</param>
    /// <param name="sourceStage">The pipeline stages to wait for.</param>
    /// <param name="destinationStage">The pipeline stages that wait.</param>
    /// <param name="barrier">The VkImageMemoryBarrier.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void CmdPipelineBarrier(VkCommandBuffer commandBuffer, VkPipelineStages sourceStage, VkPipelineStages destinationStage, ReadOnlySpan<byte> barrier) =>
        NativeMethods.CmdPipelineBarrier(commandBuffer.Value, (uint)sourceStage, (uint)destinationStage, 0, 0, default, 0, default, 1, barrier);

    /// <summary>Calls <c>vkCmdCopyBufferToImage</c> with one region.</summary>
    /// <param name="commandBuffer">The command buffer.</param>
    /// <param name="buffer">The source buffer.</param>
    /// <param name="image">The destination image.</param>
    /// <param name="imageLayout">The layout of the image.</param>
    /// <param name="region">The region.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void CmdCopyBufferToImage(VkCommandBuffer commandBuffer, VkBuffer buffer, VkImage image, VkImageLayout imageLayout, in VkBufferImageCopy region) =>
        NativeMethods.CmdCopyBufferToImage(commandBuffer.Value, buffer.Value, image.Value, (uint)imageLayout, 1, in region);

    /// <summary>Calls <c>vkCmdCopyImageToBuffer</c> with one region.</summary>
    /// <param name="commandBuffer">The command buffer.</param>
    /// <param name="image">The source image.</param>
    /// <param name="imageLayout">The layout of the image.</param>
    /// <param name="buffer">The destination buffer.</param>
    /// <param name="region">The region.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void CmdCopyImageToBuffer(VkCommandBuffer commandBuffer, VkImage image, VkImageLayout imageLayout, VkBuffer buffer, in VkBufferImageCopy region) =>
        NativeMethods.CmdCopyImageToBuffer(commandBuffer.Value, image.Value, (uint)imageLayout, buffer.Value, 1, in region);

    /// <summary>Calls <c>vkCmdBeginRenderPass</c>.</summary>
    /// <param name="commandBuffer">The command buffer.</param>
    /// <param name="info">The VkRenderPassBeginInfo.</param>
    /// <param name="contents">How the subpass commands are provided.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void CmdBeginRenderPass(VkCommandBuffer commandBuffer, ReadOnlySpan<byte> info, VkSubpassContents contents) =>
        NativeMethods.CmdBeginRenderPass(commandBuffer.Value, info, (uint)contents);

    /// <summary>Calls <c>vkCmdEndRenderPass</c>.</summary>
    /// <param name="commandBuffer">The command buffer.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void CmdEndRenderPass(VkCommandBuffer commandBuffer) => NativeMethods.CmdEndRenderPass(commandBuffer.Value);

    /// <summary>Calls <c>vkCmdBindPipeline</c>.</summary>
    /// <param name="commandBuffer">The command buffer.</param>
    /// <param name="bindPoint">The kind of pipeline.</param>
    /// <param name="pipeline">The pipeline.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void CmdBindPipeline(VkCommandBuffer commandBuffer, VkPipelineBindPoint bindPoint, VkPipeline pipeline) =>
        NativeMethods.CmdBindPipeline(commandBuffer.Value, (uint)bindPoint, pipeline.Value);

    /// <summary>Calls <c>vkCmdBindDescriptorSets</c>, binding one set at set number 0 with no dynamic offsets.</summary>
    /// <param name="commandBuffer">The command buffer.</param>
    /// <param name="bindPoint">The kind of pipeline.</param>
    /// <param name="layout">The pipeline layout.</param>
    /// <param name="set">The descriptor set.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void CmdBindDescriptorSets(VkCommandBuffer commandBuffer, VkPipelineBindPoint bindPoint, VkPipelineLayout layout, VkDescriptorSet set) =>
        NativeMethods.CmdBindDescriptorSets(commandBuffer.Value, (uint)bindPoint, layout.Value, 0, 1, set.Value, 0, default);

    /// <summary>Calls <c>vkCmdPushConstants</c> at offset 0.</summary>
    /// <param name="commandBuffer">The command buffer.</param>
    /// <param name="layout">The pipeline layout.</param>
    /// <param name="stages">The stages that read the constants.</param>
    /// <param name="values">The values, whose length is the size pushed.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void CmdPushConstants(VkCommandBuffer commandBuffer, VkPipelineLayout layout, VkShaderStages stages, ReadOnlySpan<byte> values) =>
        NativeMethods.CmdPushConstants(commandBuffer.Value, layout.Value, (uint)stages, 0, (uint)values.Length, values);

    /// <summary>Calls <c>vkCmdSetViewport</c> for viewport 0.</summary>
    /// <param name="commandBuffer">The command buffer.</param>
    /// <param name="viewport">The viewport.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void CmdSetViewport(VkCommandBuffer commandBuffer, in VkViewport viewport) => NativeMethods.CmdSetViewport(commandBuffer.Value, 0, 1, in viewport);

    /// <summary>Calls <c>vkCmdSetScissor</c> for scissor 0.</summary>
    /// <param name="commandBuffer">The command buffer.</param>
    /// <param name="scissor">The scissor.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void CmdSetScissor(VkCommandBuffer commandBuffer, in VkRect2D scissor) => NativeMethods.CmdSetScissor(commandBuffer.Value, 0, 1, in scissor);

    /// <summary>Calls <c>vkCmdDraw</c>.</summary>
    /// <param name="commandBuffer">The command buffer.</param>
    /// <param name="vertexCount">The vertex count.</param>
    /// <param name="instanceCount">The instance count.</param>
    /// <param name="firstVertex">The first vertex.</param>
    /// <param name="firstInstance">The first instance.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void CmdDraw(VkCommandBuffer commandBuffer, uint vertexCount, uint instanceCount, uint firstVertex, uint firstInstance) =>
        NativeMethods.CmdDraw(commandBuffer.Value, vertexCount, instanceCount, firstVertex, firstInstance);

    /// <summary>Calls <c>vkCmdClearAttachments</c> with one attachment and one rectangle.</summary>
    /// <param name="commandBuffer">The command buffer, inside a render pass.</param>
    /// <param name="attachment">The attachment and its clear colour.</param>
    /// <param name="rect">The area to clear.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void CmdClearAttachments(VkCommandBuffer commandBuffer, in VkClearAttachment attachment, in VkClearRect rect) =>
        NativeMethods.CmdClearAttachments(commandBuffer.Value, 1, in attachment, 1, in rect);

    /// <summary>Calls <c>vkCmdBlitImage</c> with one region.</summary>
    /// <param name="commandBuffer">The command buffer.</param>
    /// <param name="source">The source image.</param>
    /// <param name="sourceLayout">The layout of the source image.</param>
    /// <param name="destination">The destination image.</param>
    /// <param name="destinationLayout">The layout of the destination image.</param>
    /// <param name="region">The region.</param>
    /// <param name="filter">The filter used when the sizes differ.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void CmdBlitImage(
        VkCommandBuffer commandBuffer,
        VkImage source,
        VkImageLayout sourceLayout,
        VkImage destination,
        VkImageLayout destinationLayout,
        in VkImageBlit region,
        VkFilter filter) =>
        NativeMethods.CmdBlitImage(commandBuffer.Value, source.Value, (uint)sourceLayout, destination.Value, (uint)destinationLayout, 1, in region, (uint)filter);

    /// <summary>Calls <c>vkCmdCopyImage</c> with one region.</summary>
    /// <param name="commandBuffer">The command buffer.</param>
    /// <param name="source">The source image.</param>
    /// <param name="sourceLayout">The layout of the source image.</param>
    /// <param name="destination">The destination image.</param>
    /// <param name="destinationLayout">The layout of the destination image.</param>
    /// <param name="region">The region.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void CmdCopyImage(
        VkCommandBuffer commandBuffer,
        VkImage source,
        VkImageLayout sourceLayout,
        VkImage destination,
        VkImageLayout destinationLayout,
        in VkImageCopy region) =>
        NativeMethods.CmdCopyImage(commandBuffer.Value, source.Value, (uint)sourceLayout, destination.Value, (uint)destinationLayout, 1, in region);

    /// <summary>Calls <c>vkQueueSubmit</c> with one submission.</summary>
    /// <param name="queue">The queue, which the caller must not use from another thread during the call.</param>
    /// <param name="submit">The VkSubmitInfo, whose arrays must stay valid until the call returns.</param>
    /// <param name="fence">The fence signalled when the work finishes, or the null handle.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int QueueSubmit(VkQueue queue, ReadOnlySpan<byte> submit, VkFence fence) => NativeMethods.QueueSubmit(queue.Value, 1, submit, fence.Value);

    /// <summary>Calls <c>vkWaitForFences</c> for one fence.</summary>
    /// <param name="fence">The fence.</param>
    /// <param name="timeout">The timeout in nanoseconds.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int WaitForFence(VkFence fence, ulong timeout) => NativeMethods.WaitForFences(_device.Value, 1, fence.Value, 1, timeout);

    /// <summary>Calls <c>vkResetFences</c> for one fence.</summary>
    /// <param name="fence">The fence, which must be signalled or idle.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int ResetFence(VkFence fence) => NativeMethods.ResetFences(_device.Value, 1, fence.Value);

    /// <summary>Calls <c>vkAcquireNextImageKHR</c>.</summary>
    /// <param name="swapchain">The swapchain.</param>
    /// <param name="timeout">The longest wait in nanoseconds.</param>
    /// <param name="semaphore">A semaphore to signal, or the null handle.</param>
    /// <param name="fence">A fence to signal, or the null handle.</param>
    /// <param name="index">Receives the index of the image.</param>
    /// <returns>A VkResult.</returns>
    /// <exception cref="PlatformNotSupportedException">The device has no swapchain extension, so the loader has no function to call for it.</exception>
    public int AcquireNextImage(VkSwapchain swapchain, ulong timeout, VkSemaphore semaphore, VkFence fence, out uint index)
    {
        RequireSwapchain();
        return NativeMethods.AcquireNextImage(_device.Value, swapchain.Value, timeout, semaphore.Value, fence.Value, out index);
    }

    /// <summary>Calls <c>vkQueuePresentKHR</c>.</summary>
    /// <param name="queue">The queue.</param>
    /// <param name="info">The VkPresentInfoKHR, whose arrays must stay valid until the call returns.</param>
    /// <returns>A VkResult.</returns>
    /// <exception cref="PlatformNotSupportedException">The device has no swapchain extension, so the loader has no function to call for it.</exception>
    public int QueuePresent(VkQueue queue, ReadOnlySpan<byte> info)
    {
        RequireSwapchain();
        return NativeMethods.QueuePresent(queue.Value, info);
    }

    /// <summary>Checks a device has the swapchain extension. The loader's swapchain exports jump through a table that holds nothing for a device without it.</summary>
    /// <param name="hasSwapchain">Whether the device was made with the swapchain extension.</param>
    /// <exception cref="PlatformNotSupportedException">The device has no swapchain extension.</exception>
    /// <remarks>Internal: tests call it with each answer, which a device made for the test cannot give.</remarks>
    internal static void RequireSwapchain(bool hasSwapchain)
    {
        if (!hasSwapchain)
        {
            throw new PlatformNotSupportedException("The Vulkan device has no swapchain extension.");
        }
    }

    /// <summary>Checks this device has the swapchain extension.</summary>
    /// <exception cref="PlatformNotSupportedException">The device has no swapchain extension.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void RequireSwapchain() => RequireSwapchain(_hasSwapchain);
}
