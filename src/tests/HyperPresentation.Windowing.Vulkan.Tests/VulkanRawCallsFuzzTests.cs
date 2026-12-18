// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Runtime.InteropServices;
using CsCheck;
using HyperPresentation.Rendering.Vulkan;
using HyperPresentation.Rendering.Vulkan.Interop;
using HyperPresentation.Testing;
using VulkanNative = HyperPresentation.Rendering.Vulkan.Interop.NativeMethods;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Records and submits frames through the device's own command table, with no helper between, and reads the pixels back.</summary>
public sealed class VulkanRawCallsFuzzTests
{
    /// <summary>The reason given when there is no driver.</summary>
    private const string NoDriver = "This machine has no Vulkan driver.";

    /// <summary>The largest side of an image or frame.</summary>
    private const int MostSide = 16;

    /// <summary>The bytes of one pixel.</summary>
    private const int PixelBytes = 4;

    /// <summary>The bytes of any structure written here.</summary>
    private const int StructSize = 96;

    /// <summary>The usage of an image that is copied from and to.</summary>
    private const uint CopyUsage = VkEnums.ImageUsageTransferSource | VkEnums.ImageUsageTransferDestination;

    /// <summary>The alpha of an opaque colour.</summary>
    private const uint Opaque = 0xFF000000;

    /// <summary>The change that readies a new image to be copied into.</summary>
    private static readonly ImageTransition Fill = new(
        VkEnums.LayoutUndefined,
        VkEnums.LayoutTransferDestination,
        0,
        VkEnums.AccessTransferWrite,
        VkEnums.StageTopOfPipe,
        VkEnums.StageTransfer);

    /// <summary>The change that readies a filled image to be copied from.</summary>
    private static readonly ImageTransition Drain = new(
        VkEnums.LayoutTransferDestination,
        VkEnums.LayoutTransferSource,
        VkEnums.AccessTransferWrite,
        VkEnums.AccessTransferRead,
        VkEnums.StageTransfer,
        VkEnums.StageTransfer);

    /// <summary>Verifies that pixels survive an upload, a copy, a blit and a download, and that a quad drawn in a render pass has its colour.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyFrameRecordedWithTheDeviceCalls_HoldsItsPixels()
    {
        using var probe = VulkanContext.TryCreate();
        Skip.When(probe is null, NoDriver);
        using var context = VulkanContext.TryCreate()!;
        using var resources = new VulkanFrameResources(context);
        using var queue = new RawQueue(context);
        var checkedCases = 0;
        Gen.Select(Gen.Int[1, MostSide], Gen.Int[1, MostSide], Gen.UInt).Sample(
            (width, height, color) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                resources.Resize(width, height);
                return CopiesKeepPixels(context, queue, width, height, color) && DrawsColour(context, queue, resources, color | Opaque);
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that only a device made with a swapchain says it has one, and one without refuses to present.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDevice_PresentsOnlyWithASwapchain()
    {
        using var probe = VulkanContext.TryCreate();
        Skip.When(probe is null, NoDriver);
        using var context = VulkanContext.TryCreate()!;
        var checkedCases = 0;
        Gen.Select(Gen.Bool, Gen.ULong).Sample(
            (swapchain, handle) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var calls = new VulkanDeviceCalls(context.LogicalDevice, swapchain);
                return calls.HasSwapchain == swapchain
                    && (swapchain || Refuses(calls, context.GraphicsQueue))
                    && new VkSemaphore(handle).IsNull == (handle == 0)
                    && !context.GraphicsQueue.IsNull;
            },
            iter: FuzzCounts.Iterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Tells whether presenting is refused.</summary>
    /// <param name="calls">The calls of a device without a swapchain.</param>
    /// <param name="queue">The queue.</param>
    /// <returns>Whether it threw.</returns>
    private static bool Refuses(VulkanDeviceCalls calls, VkQueue queue)
    {
        try
        {
            _ = calls.QueuePresent(queue, default);
            return false;
        }
        catch (PlatformNotSupportedException)
        {
            return true;
        }
    }

    /// <summary>Records an image change.</summary>
    /// <param name="buffer">The command buffer.</param>
    /// <param name="image">The image.</param>
    /// <param name="transition">The change.</param>
    private static void Barrier(in VulkanCommandBuffer buffer, ulong image, in ImageTransition transition)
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
        buffer.Calls.CmdPipelineBarrier(buffer.Handle, (VkPipelineStages)transition.SourceStage, (VkPipelineStages)transition.DestinationStage, barrier);
    }

    /// <summary>Uploads pixels, copies them through two images and downloads them.</summary>
    /// <param name="context">The context.</param>
    /// <param name="queue">The queue.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <param name="seed">The pixel pattern.</param>
    /// <returns>Whether the bytes came back.</returns>
    private static bool CopiesKeepPixels(VulkanContext context, RawQueue queue, int width, int height, uint seed)
    {
        var bytes = width * height * PixelBytes;
        using var upload = new VulkanBuffer(context, bytes, VkEnums.BufferUsageTransferSource);
        using var download = new VulkanBuffer(context, bytes, VkEnums.BufferUsageTransferDestination);
        using var first = new VulkanImage(context, width, height, CopyUsage);
        using var second = new VulkanImage(context, width, height, CopyUsage);
        using var third = new VulkanImage(context, width, height, CopyUsage);
        for (var i = 0; i < width * height; i++)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(upload.Memory[(i * PixelBytes)..], unchecked(seed + (uint)i));
        }

        var began = queue.Begin();
        var buffer = queue.Buffer;
        var region = new VkBufferImageCopy(0, 0, 0, VkEnums.AspectColor, 0, 0, 1, 0, 0, 0, (uint)width, (uint)height, 1);
        Barrier(buffer, first.Handle, Fill);
        buffer.Calls.CmdCopyBufferToImage(buffer.Handle, new(upload.Handle), new(first.Handle), VkImageLayout.TransferDestination, region);
        Barrier(buffer, first.Handle, Drain);
        Barrier(buffer, second.Handle, Fill);
        CopyImage(buffer, first.Handle, second.Handle, width, height);
        Barrier(buffer, second.Handle, Drain);
        Barrier(buffer, third.Handle, Fill);
        Blit(buffer, second.Handle, third.Handle, width, height);
        Barrier(buffer, third.Handle, Drain);
        buffer.Calls.CmdCopyImageToBuffer(buffer.Handle, new(third.Handle), VkImageLayout.TransferSource, new(download.Handle), region);
        var finished = queue.SubmitAndWait();
        return began && finished && download.Memory[..bytes].SequenceEqual(upload.Memory[..bytes]);
    }

    /// <summary>Copies the whole of one image into another.</summary>
    /// <param name="buffer">The command buffer.</param>
    /// <param name="source">The source image.</param>
    /// <param name="destination">The destination image.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    private static void CopyImage(in VulkanCommandBuffer buffer, ulong source, ulong destination, int width, int height)
    {
        var region = new VkImageCopy(VkEnums.AspectColor, 0, 0, 1, 0, 0, 0, VkEnums.AspectColor, 0, 0, 1, 0, 0, 0, (uint)width, (uint)height, 1);
        buffer.Calls.CmdCopyImage(buffer.Handle, new(source), VkImageLayout.TransferSource, new(destination), VkImageLayout.TransferDestination, region);
    }

    /// <summary>Blits the whole of one image into another of the same size.</summary>
    /// <param name="buffer">The command buffer.</param>
    /// <param name="source">The source image.</param>
    /// <param name="destination">The destination image.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    private static void Blit(in VulkanCommandBuffer buffer, ulong source, ulong destination, int width, int height)
    {
        var region = new VkImageBlit(VkEnums.AspectColor, 0, 0, 1, 0, 0, 0, width, height, 1, VkEnums.AspectColor, 0, 0, 1, 0, 0, 0, width, height, 1);
        buffer.Calls.CmdBlitImage(
            buffer.Handle,
            new(source),
            VkImageLayout.TransferSource,
            new(destination),
            VkImageLayout.TransferDestination,
            region,
            VkFilter.Nearest);
    }

    /// <summary>Draws one quad of a colour in a render pass over a cleared frame and reads the frame back.</summary>
    /// <param name="context">The context.</param>
    /// <param name="queue">The queue.</param>
    /// <param name="resources">The sized resources.</param>
    /// <param name="color">The opaque colour.</param>
    /// <returns>Whether the frame holds the colour.</returns>
    private static bool DrawsColour(VulkanContext context, RawQueue queue, VulkanFrameResources resources, uint color)
    {
        var target = resources.Target;
        var pipelines = resources.Pipelines;
        using var download = new VulkanBuffer(context, target.Width * target.Height * PixelBytes, VkEnums.BufferUsageTransferDestination);
        using var texture = new VulkanImage(context, 1, 1, CopyUsage | VkEnums.ImageUsageSampled);
        var set = VulkanDescriptors.Allocate(context, pipelines);
        VulkanDescriptors.Write(context, set, pipelines.NearestSampler, texture.View);
        var began = queue.Begin();
        var buffer = queue.Buffer;
        BeginPass(buffer, pipelines.RenderPass, target);
        DrawQuad(buffer, pipelines, set, target, VulkanColor.FromArgb(color));
        buffer.Calls.CmdEndRenderPass(buffer.Handle);
        Barrier(buffer, target.Image.Handle, ReadTransitions.ToRead);
        var region = new VkBufferImageCopy(0, 0, 0, VkEnums.AspectColor, 0, 0, 1, 0, 0, 0, (uint)target.Width, (uint)target.Height, 1);
        buffer.Calls.CmdCopyImageToBuffer(buffer.Handle, new(target.Image.Handle), VkImageLayout.TransferSource, new(download.Handle), region);
        var finished = queue.SubmitAndWait();
        VulkanDescriptors.Free(context, pipelines, set);
        return began && finished && BinaryPrimitives.ReadUInt32LittleEndian(download.Memory) == color;
    }

    /// <summary>Begins the render pass over a whole target, with its viewport and scissor.</summary>
    /// <param name="buffer">The command buffer.</param>
    /// <param name="renderPass">The render pass.</param>
    /// <param name="target">The target.</param>
    private static void BeginPass(in VulkanCommandBuffer buffer, ulong renderPass, VulkanFrameTarget target)
    {
        Span<byte> begin = stackalloc byte[StructSize];
        var writer = new VkWriter(begin);
        writer.U32(VkEnums.RenderPassBeginInfoType);
        writer.Pointer(0);
        writer.U64(renderPass);
        writer.U64(target.Framebuffer);
        writer.I32(0);
        writer.I32(0);
        writer.U32((uint)target.Width);
        writer.U32((uint)target.Height);
        writer.U32(0);
        writer.Pointer(0);
        buffer.Calls.CmdBeginRenderPass(buffer.Handle, begin, VkSubpassContents.Inline);
        buffer.Calls.CmdSetViewport(buffer.Handle, new(0, 0, target.Width, target.Height, 0, 1));
        buffer.Calls.CmdSetScissor(buffer.Handle, new(0, 0, (uint)target.Width, (uint)target.Height));
    }

    /// <summary>Clears the frame to black and draws one quad over all of it.</summary>
    /// <param name="buffer">The command buffer.</param>
    /// <param name="pipelines">The pipelines.</param>
    /// <param name="set">The descriptor set.</param>
    /// <param name="target">The target.</param>
    /// <param name="color">The colour.</param>
    private static void DrawQuad(in VulkanCommandBuffer buffer, VulkanPipelines pipelines, ulong set, VulkanFrameTarget target, in VulkanColor color)
    {
        buffer.Calls.CmdClearAttachments(buffer.Handle, new(VkEnums.AspectColor, 0, 0, 0, 0, 1), new(0, 0, (uint)target.Width, (uint)target.Height, 0, 1));
        buffer.Calls.CmdBindPipeline(buffer.Handle, VkPipelineBindPoint.Graphics, new(pipelines.SolidPipeline));
        buffer.Calls.CmdBindDescriptorSets(buffer.Handle, VkPipelineBindPoint.Graphics, new(pipelines.PipelineLayout), new(set));
        ReadOnlySpan<float> values =
        [
            color.Red, color.Green, color.Blue, color.Alpha,
            target.Width, target.Height, 0, 0,
            0, 0, target.Width, target.Height
        ];
        buffer.Calls.CmdPushConstants(buffer.Handle, new(pipelines.PipelineLayout), VkShaderStages.Vertex | VkShaderStages.Fragment, MemoryMarshal.AsBytes(values));
        buffer.Calls.CmdDraw(buffer.Handle, VkEnums.QuadVertexCount, 1, 0, 0);
    }

    /// <summary>A command pool, buffer and fence driven only through the device calls.</summary>
    private sealed class RawQueue : IDisposable
    {
        /// <summary>The context.</summary>
        private readonly VulkanContext _context;

        /// <summary>The command pool.</summary>
        private readonly ulong _pool;

        /// <summary>The fence.</summary>
        private readonly ulong _fence;

        /// <summary>Initializes a new instance of the <see cref="RawQueue"/> class.</summary>
        /// <param name="context">The context.</param>
        /// <exception cref="InvalidOperationException">The GPU made no pool, buffer or fence.</exception>
        public RawQueue(VulkanContext context)
        {
            _context = context;
            Span<byte> poolInfo = stackalloc byte[StructSize];
            var pool = new VkWriter(poolInfo);
            pool.U32(VkEnums.CommandPoolCreateInfoType);
            pool.Pointer(0);
            pool.U32(0);
            pool.U32(context.QueueFamily);
            _pool = VkResults.Made(VulkanNative.CreateCommandPool(context.Device, poolInfo, out var madePool), madePool, "make a command pool");
            Span<byte> allocateInfo = stackalloc byte[StructSize];
            var allocate = new VkWriter(allocateInfo);
            allocate.U32(VkEnums.CommandBufferAllocateInfoType);
            allocate.Pointer(0);
            allocate.U64(_pool);
            allocate.U32(VkEnums.CommandBufferPrimary);
            allocate.U32(1);
            var buffer = VkResults.Made(VulkanNative.AllocateCommandBuffer(context.Device, allocateInfo, out var madeBuffer), madeBuffer, "make a command buffer");
            Buffer = new(context.Calls, new(buffer));
            Span<byte> fenceInfo = stackalloc byte[StructSize];
            var fence = new VkWriter(fenceInfo);
            fence.U32(VkEnums.FenceCreateInfoType);
            fence.Pointer(0);
            fence.U32(0);
            _fence = VkResults.Made(VulkanNative.CreateFence(context.Device, fenceInfo, out var madeFence), madeFence, "make a fence");
        }

        /// <summary>Gets the command buffer.</summary>
        public VulkanCommandBuffer Buffer { get; }

        /// <inheritdoc/>
        public void Dispose()
        {
            VulkanNative.DestroyFence(_context.Device, _fence);
            VulkanNative.DestroyCommandPool(_context.Device, _pool);
        }

        /// <summary>Resets the pool and begins the buffer.</summary>
        /// <returns>Whether both succeeded.</returns>
        public bool Begin()
        {
            var reset = _context.Calls.ResetCommandPool(new(_pool));
            Span<byte> info = stackalloc byte[StructSize];
            var writer = new VkWriter(info);
            writer.U32(VkEnums.CommandBufferBeginInfoType);
            writer.Pointer(0);
            writer.U32(VkEnums.CommandBufferOneTimeSubmit);
            writer.Pointer(0);
            return reset == VkConstants.Success && _context.Calls.BeginCommandBuffer(Buffer.Handle, info) == VkConstants.Success;
        }

        /// <summary>Ends the buffer, submits it, waits for its fence and resets the fence.</summary>
        /// <returns>Whether every step succeeded.</returns>
        public bool SubmitAndWait()
        {
            var calls = _context.Calls;
            var ended = calls.EndCommandBuffer(Buffer.Handle);
            var handle = Buffer.Handle.Value;
            Span<byte> submit = stackalloc byte[StructSize];
            var writer = new VkWriter(submit);
            writer.U32(VkEnums.SubmitInfoType);
            writer.Pointer(0);
            writer.U32(0);
            writer.Pointer(0);
            writer.Pointer(0);
            writer.U32(1);
            writer.Pointer(VkWriter.AddressOf(new ReadOnlySpan<nint>(in handle)));
            writer.U32(0);
            writer.Pointer(0);
            var submitted = calls.QueueSubmit(_context.GraphicsQueue, submit, new(_fence));
            var waited = calls.WaitForFence(new(_fence), VkEnums.FenceTimeout);
            var reset = calls.ResetFence(new(_fence));
            return FieldValues.All(ended == VkConstants.Success, submitted == VkConstants.Success, waited == VkConstants.Success, reset == VkConstants.Success);
        }
    }
}
