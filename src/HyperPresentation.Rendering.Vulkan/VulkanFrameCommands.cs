// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Rendering.Vulkan.Interop;

namespace HyperPresentation.Rendering.Vulkan;

/// <summary>One command buffer, its pool and a fence. A frame records into it, submits it and waits, so the next frame can reuse everything.</summary>
[DebuggerDisplay("VulkanFrameCommands")]
public sealed class VulkanFrameCommands : IDisposable
{
    /// <summary>A size that holds any structure built here.</summary>
    private const int StructSize = 96;

    /// <summary>The context.</summary>
    private readonly VulkanContext _context;

    /// <summary>The command pool.</summary>
    private readonly ulong _pool;

    /// <summary>The fence signalled when a submission finishes.</summary>
    private readonly ulong _fence;

    /// <summary>Initializes a new instance of the <see cref="VulkanFrameCommands"/> class.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <exception cref="InvalidOperationException">The GPU could not create the objects.</exception>
    public VulkanFrameCommands(VulkanContext context)
    {
        _context = context;
        Span<byte> poolInfo = stackalloc byte[StructSize];
        var pool = new VkWriter(poolInfo);
        pool.U32(VkEnums.CommandPoolCreateInfoType);
        pool.Pointer(0);
        pool.U32(0);
        pool.U32(context.QueueFamily);
        var poolHandle = VkResults.Made(NativeMethods.CreateCommandPool(context.Device, poolInfo, out var madePool), madePool, "The GPU could not create a command pool.");

        _pool = poolHandle;
        Span<byte> allocateInfo = stackalloc byte[StructSize];
        var allocate = new VkWriter(allocateInfo);
        allocate.U32(VkEnums.CommandBufferAllocateInfoType);
        allocate.Pointer(0);
        allocate.U64(poolHandle);
        allocate.U32(VkEnums.CommandBufferPrimary);
        allocate.U32(1);
        VkResults.CheckOrDispose(
            NativeMethods.AllocateCommandBuffer(context.Device, allocateInfo, out var madeBuffer),
            new OwnedCommandPool(context, poolHandle),
            "The GPU could not allocate a command buffer.");

        Buffer = new(context.Calls, new(madeBuffer));
        Span<byte> fenceInfo = stackalloc byte[StructSize];
        var fence = new VkWriter(fenceInfo);
        fence.U32(VkEnums.FenceCreateInfoType);
        fence.Pointer(0);
        fence.U32(0);
        VkResults.CheckOrDispose(NativeMethods.CreateFence(context.Device, fenceInfo, out var madeFence), new OwnedCommandPool(context, poolHandle), "The GPU could not create a fence.");
        _fence = madeFence;
    }

    /// <summary>Gets the command buffer.</summary>
    public VulkanCommandBuffer Buffer { get; }

    /// <inheritdoc/>
    public void Dispose()
    {
        NativeMethods.DestroyFence(_context.Device, _fence);
        NativeMethods.DestroyCommandPool(_context.Device, _pool);
    }

    /// <summary>Starts recording a new command buffer.</summary>
    /// <returns><see langword="true"/> when the command buffer is recording; <see langword="false"/> when the device is lost, in which case the frame is dropped.</returns>
    /// <exception cref="InvalidOperationException">The GPU could not start the command buffer.</exception>
    public bool Begin()
    {
        if (_context.IsLost)
        {
            return false;
        }

        var calls = _context.Calls;
        var reset = calls.ResetCommandPool(new(_pool));

        Span<byte> info = stackalloc byte[StructSize];
        var writer = new VkWriter(info);
        writer.U32(VkEnums.CommandBufferBeginInfoType);
        writer.Pointer(0);
        writer.U32(VkEnums.CommandBufferOneTimeSubmit);
        writer.Pointer(0);

        // Beginning after a failed reset only fails again, so both results are read together.
        var begun = calls.BeginCommandBuffer(Buffer.Handle, info);
        return Settled(VkResults.FirstFailure(reset, begun), "The GPU could not begin the command buffer.");
    }

    /// <summary>Finishes recording, submits the commands and waits for the GPU to finish them.</summary>
    /// <returns><see langword="true"/> when the GPU ran the commands; <see langword="false"/> when the device is lost, in which case the frame is dropped.</returns>
    /// <exception cref="InvalidOperationException">The GPU could not take the commands, or did not finish in time.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool SubmitAndWait() => SubmitAndWait(default);

    /// <summary>Finishes recording, submits the commands, which wait on and signal the given semaphores, and waits for the GPU to finish them.</summary>
    /// <param name="sync">The semaphores the submission waits on before it copies and signals when done, or none.</param>
    /// <returns><see langword="true"/> when the GPU ran the commands; <see langword="false"/> when the device is lost, in which case the frame is dropped.</returns>
    /// <exception cref="InvalidOperationException">The GPU could not take the commands, or did not finish in time.</exception>
    public bool SubmitAndWait(in VulkanSubmitSync sync)
    {
        var calls = _context.Calls;
        if (_context.IsLost || !Settled(calls.EndCommandBuffer(Buffer.Handle), "The GPU could not end the command buffer."))
        {
            return false;
        }

        // The submission points at these locals, which stay in this frame until the call returns.
        var handle = Buffer.Handle.Value;
        var (waitSemaphore, signalSemaphore) = sync;
        var waitStage = VkEnums.StageTransfer;
        Span<byte> submit = stackalloc byte[StructSize];
        var writer = new VkWriter(submit);
        writer.U32(VkEnums.SubmitInfoType);
        writer.Pointer(0);

        // A count of zero makes Vulkan ignore the pointer next to it, so the pointers are always written.
        writer.U32(Convert.ToUInt32(waitSemaphore != 0));
        writer.Pointer(VkWriter.AddressOf(new ReadOnlySpan<ulong>(in waitSemaphore)));
        writer.Pointer(VkWriter.AddressOf(new ReadOnlySpan<uint>(in waitStage)));
        writer.U32(1);
        writer.Pointer(VkWriter.AddressOf(new ReadOnlySpan<nint>(in handle)));
        writer.U32(Convert.ToUInt32(signalSemaphore != 0));
        writer.Pointer(VkWriter.AddressOf(new ReadOnlySpan<ulong>(in signalSemaphore)));
        var result = VkResults.WaitWhenTaken(
            calls.QueueSubmit(_context.GraphicsQueue, submit, new(_fence)),
            this,
            static commands => commands._context.Calls.WaitForFence(new(commands._fence), VkEnums.FenceTimeout));

        // A fence that timed out is still unsignalled, and resetting it would break the rule that only a signalled or idle fence is reset.
        if (result == VkConstants.Success)
        {
            VkResults.Check(calls.ResetFence(new(_fence)), "The GPU could not reset the frame fence.");
        }

        return Settled(result, "The GPU did not take and finish the frame in time.");
    }

    /// <summary>Takes the result of a call: success goes on, a lost device is recorded so the frame is dropped, any other failure is an exception.</summary>
    /// <param name="result">The VkResult.</param>
    /// <param name="failure">What failed.</param>
    /// <returns><see langword="true"/> when the call worked.</returns>
    /// <exception cref="InvalidOperationException">The call failed and the device is not lost.</exception>
    public bool Settled(int result, string failure)
    {
        if (result == VkConstants.Success)
        {
            return true;
        }

        if (!_context.NoteResult(result))
        {
            throw new InvalidOperationException(VkResults.Describe(failure, result));
        }

        return false;
    }
}
