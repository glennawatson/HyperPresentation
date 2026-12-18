// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using HyperPresentation.Rendering.Vulkan.Interop;

namespace HyperPresentation.Rendering.Vulkan;

/// <summary>Records the commands of a frame into a command buffer.</summary>
public static class VulkanCommands
{
    /// <summary>A size that holds any structure built here.</summary>
    private const int StructSize = 96;

    /// <summary>The depth range end of a viewport.</summary>
    private const float MaxDepth = 1F;

    /// <summary>Records a barrier that moves an image between layouts.</summary>
    /// <param name="commandBuffer">The command buffer.</param>
    /// <param name="image">The image.</param>
    /// <param name="transition">What changes.</param>
    public static void Barrier(in VulkanCommandBuffer commandBuffer, ulong image, in ImageTransition transition)
    {
        Span<byte> barrier = stackalloc byte[StructSize];
        var writer = new VkWriter(barrier);
        writer.U32(VkEnums.ImageMemoryBarrierType);
        writer.Pointer(0);
        writer.U32(transition.SourceAccess);
        writer.U32(transition.DestinationAccess);
        writer.U32(transition.OldLayout);
        writer.U32(transition.NewLayout);
        writer.U32(transition.SourceQueueFamily);
        writer.U32(transition.DestinationQueueFamily);
        writer.U64(image);
        writer.U32(VkEnums.AspectColor);
        writer.U32(0);
        writer.U32(1);
        writer.U32(0);
        writer.U32(1);
        commandBuffer.Calls.CmdPipelineBarrier(commandBuffer.Handle, (VkPipelineStages)transition.SourceStage, (VkPipelineStages)transition.DestinationStage, barrier);
    }

    /// <summary>Records a copy from a buffer into an image that is in the transfer destination layout.</summary>
    /// <param name="commandBuffer">The command buffer.</param>
    /// <param name="buffer">The source buffer.</param>
    /// <param name="bufferOffset">The offset of the pixels in the buffer.</param>
    /// <param name="image">The destination image.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void CopyBufferToImage(in VulkanCommandBuffer commandBuffer, ulong buffer, ulong bufferOffset, ulong image, int width, int height) =>
        commandBuffer.Calls.CmdCopyBufferToImage(commandBuffer.Handle, new(buffer), new(image), VkImageLayout.TransferDestination, WholeImageCopy(bufferOffset, width, height));

    /// <summary>Records a copy from an image in the transfer source layout into a buffer.</summary>
    /// <param name="commandBuffer">The command buffer.</param>
    /// <param name="image">The source image.</param>
    /// <param name="buffer">The destination buffer.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void CopyImageToBuffer(in VulkanCommandBuffer commandBuffer, ulong image, ulong buffer, int width, int height) =>
        commandBuffer.Calls.CmdCopyImageToBuffer(commandBuffer.Handle, new(image), VkImageLayout.TransferSource, new(buffer), WholeImageCopy(0, width, height));

    /// <summary>Records a copy of a whole image into another whole image, scaled when their sizes differ and converted when their formats differ.</summary>
    /// <param name="commandBuffer">The command buffer.</param>
    /// <param name="source">The source image, in the transfer source layout.</param>
    /// <param name="destination">The destination image, in the transfer destination layout.</param>
    /// <param name="size">The sizes of the two images.</param>
    public static void Blit(in VulkanCommandBuffer commandBuffer, ulong source, ulong destination, in BlitSize size)
    {
        // Each side names the colour of mip level 0 and layer 0, and spans the image from its corner to its far corner.
        var region = new VkImageBlit(
            VkEnums.AspectColor,
            0,
            0,
            1,
            0,
            0,
            0,
            size.SourceWidth,
            size.SourceHeight,
            1,
            VkEnums.AspectColor,
            0,
            0,
            1,
            0,
            0,
            0,
            size.TargetWidth,
            size.TargetHeight,
            1);
        commandBuffer.Calls.CmdBlitImage(
            commandBuffer.Handle,
            new(source),
            VkImageLayout.TransferSource,
            new(destination),
            VkImageLayout.TransferDestination,
            region,
            VkFilter.Nearest);
    }

    /// <summary>Records a copy of a whole image into another whole image of the same size and format.</summary>
    /// <param name="commandBuffer">The command buffer.</param>
    /// <param name="source">The source image, in the transfer source layout.</param>
    /// <param name="destination">The destination image, in the transfer destination layout.</param>
    /// <param name="width">The width of both images.</param>
    /// <param name="height">The height of both images.</param>
    public static void CopyImage(in VulkanCommandBuffer commandBuffer, ulong source, ulong destination, int width, int height)
    {
        // Each side names the colour of mip level 0 and layer 0, and starts at the image's corner.
        var region = new VkImageCopy(
            VkEnums.AspectColor,
            0,
            0,
            1,
            0,
            0,
            0,
            VkEnums.AspectColor,
            0,
            0,
            1,
            0,
            0,
            0,
            (uint)width,
            (uint)height,
            1);
        commandBuffer.Calls.CmdCopyImage(commandBuffer.Handle, new(source), VkImageLayout.TransferSource, new(destination), VkImageLayout.TransferDestination, region);
    }

    /// <summary>Begins the frame's render pass and sets the viewport and scissor to the whole frame.</summary>
    /// <param name="commandBuffer">The command buffer.</param>
    /// <param name="renderPass">The render pass.</param>
    /// <param name="framebuffer">The framebuffer.</param>
    /// <param name="width">The frame width.</param>
    /// <param name="height">The frame height.</param>
    public static void BeginFrame(in VulkanCommandBuffer commandBuffer, ulong renderPass, ulong framebuffer, int width, int height)
    {
        Span<byte> begin = stackalloc byte[StructSize];
        var writer = new VkWriter(begin);
        writer.U32(VkEnums.RenderPassBeginInfoType);
        writer.Pointer(0);
        writer.U64(renderPass);
        writer.U64(framebuffer);
        writer.I32(0);
        writer.I32(0);
        writer.U32((uint)width);
        writer.U32((uint)height);
        writer.U32(0);
        writer.Pointer(0);
        commandBuffer.Calls.CmdBeginRenderPass(commandBuffer.Handle, begin, VkSubpassContents.Inline);
        SetViewport(commandBuffer, width, height);
    }

    /// <summary>Ends the render pass the commands are in.</summary>
    /// <param name="commandBuffer">The command buffer.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void EndRenderPass(in VulkanCommandBuffer commandBuffer) => commandBuffer.Calls.CmdEndRenderPass(commandBuffer.Handle);

    /// <summary>Binds a graphics pipeline.</summary>
    /// <param name="commandBuffer">The command buffer.</param>
    /// <param name="pipeline">The pipeline.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void BindPipeline(in VulkanCommandBuffer commandBuffer, ulong pipeline) =>
        commandBuffer.Calls.CmdBindPipeline(commandBuffer.Handle, VkPipelineBindPoint.Graphics, new(pipeline));

    /// <summary>Binds the descriptor set of the image the next draw samples.</summary>
    /// <param name="commandBuffer">The command buffer.</param>
    /// <param name="layout">The pipeline layout.</param>
    /// <param name="set">The descriptor set.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void BindSet(in VulkanCommandBuffer commandBuffer, ulong layout, ulong set) =>
        commandBuffer.Calls.CmdBindDescriptorSets(commandBuffer.Handle, VkPipelineBindPoint.Graphics, new(layout), new(set));

    /// <summary>Clears the whole frame to a premultiplied colour inside the render pass.</summary>
    /// <param name="commandBuffer">The command buffer.</param>
    /// <param name="width">The frame width.</param>
    /// <param name="height">The frame height.</param>
    /// <param name="color">The premultiplied colour.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void ClearFrame(in VulkanCommandBuffer commandBuffer, int width, int height, in VulkanColor color) =>
        commandBuffer.Calls.CmdClearAttachments(
            commandBuffer.Handle,
            new(VkEnums.AspectColor, 0, color.Red, color.Green, color.Blue, color.Alpha),
            new(0, 0, (uint)width, (uint)height, 0, 1));

    /// <summary>Draws one quad: pushes the rectangle and colour, and draws the strip.</summary>
    /// <param name="commandBuffer">The command buffer.</param>
    /// <param name="layout">The pipeline layout.</param>
    /// <param name="push">The values for the push constants.</param>
    public static void DrawQuad(in VulkanCommandBuffer commandBuffer, ulong layout, in QuadPush push)
    {
        // The block is written as floats in shader order: the colour, the frame size, two unused floats and the rectangle. The colour is
        // first because Mesa's software rasteriser, on the fast path for a shader that only writes a constant, reads it from offset zero
        // once a texture is bound.
        ReadOnlySpan<float> values =
        [
            push.Color.Red, push.Color.Green, push.Color.Blue, push.Color.Alpha,
            push.ViewportWidth, push.ViewportHeight, 0, 0,
            push.X, push.Y, push.Width, push.Height
        ];
        commandBuffer.Calls.CmdPushConstants(commandBuffer.Handle, new(layout), VkShaderStages.Vertex | VkShaderStages.Fragment, MemoryMarshal.AsBytes(values));
        commandBuffer.Calls.CmdDraw(commandBuffer.Handle, VkEnums.QuadVertexCount, 1, 0, 0);
    }

    /// <summary>Sets the dynamic scissor, the part of the frame drawing may reach.</summary>
    /// <param name="commandBuffer">The command buffer.</param>
    /// <param name="left">The first column.</param>
    /// <param name="top">The first row.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void SetScissor(in VulkanCommandBuffer commandBuffer, int left, int top, int width, int height) =>
        commandBuffer.Calls.CmdSetScissor(commandBuffer.Handle, new(left, top, (uint)width, (uint)height));

    /// <summary>Builds a VkBufferImageCopy for a whole colour image.</summary>
    /// <param name="bufferOffset">The offset in the buffer.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <returns>The region, which reads or writes tightly packed rows of the image's mip level 0 and layer 0.</returns>
    private static VkBufferImageCopy WholeImageCopy(ulong bufferOffset, int width, int height) =>
        new(bufferOffset, 0, 0, VkEnums.AspectColor, 0, 0, 1, 0, 0, 0, (uint)width, (uint)height, 1);

    /// <summary>Sets the dynamic viewport and scissor to the whole frame.</summary>
    /// <param name="commandBuffer">The command buffer.</param>
    /// <param name="width">The frame width.</param>
    /// <param name="height">The frame height.</param>
    private static void SetViewport(in VulkanCommandBuffer commandBuffer, int width, int height)
    {
        commandBuffer.Calls.CmdSetViewport(commandBuffer.Handle, new(0, 0, width, height, 0, MaxDepth));
        SetScissor(commandBuffer, 0, 0, width, height);
    }
}
