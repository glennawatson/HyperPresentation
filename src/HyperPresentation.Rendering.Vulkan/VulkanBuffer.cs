// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Rendering.Vulkan.Interop;
using HyperPresentation.Windowing;

namespace HyperPresentation.Rendering.Vulkan;

/// <summary>A buffer in memory the CPU can write and the GPU can read, mapped for its whole life. It stages tile uploads and receives frame readbacks.</summary>
[DebuggerDisplay("VulkanBuffer: {Size} bytes")]
public sealed class VulkanBuffer : IDisposable
{
    /// <summary>The size of a VkBufferCreateInfo in bytes.</summary>
    private const int CreateInfoSize = 56;

    /// <summary>The context.</summary>
    private readonly VulkanContext _context;

    /// <summary>The memory handle.</summary>
    private readonly ulong _memory;

    /// <summary>The mapped address, held as a handle so no raw pointer is stored.</summary>
    private readonly nint _mapped;

    /// <summary>Initializes a new instance of the <see cref="VulkanBuffer"/> class.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="size">The size in bytes.</param>
    /// <param name="usage">The buffer usage bits.</param>
    /// <exception cref="InvalidOperationException">The GPU could not create, back or map the buffer. Nothing the GPU made is left behind.</exception>
    public VulkanBuffer(VulkanContext context, int size, uint usage)
    {
        _context = context;
        Size = size;
        Span<byte> info = stackalloc byte[CreateInfoSize];
        var writer = new VkWriter(info);
        writer.U32(VkEnums.BufferCreateInfoType);
        writer.Pointer(0);
        writer.U32(0);
        writer.U64((ulong)size);
        writer.U32(usage);
        Handle = VkResults.Made(NativeMethods.CreateBuffer(context.Device, info, out var buffer), buffer, "The GPU could not create a buffer.");

        // What is made after the buffer has no other owner, so a failure frees it all.
        _memory = DisposeOnFailure.Make(new OwnedBuffer(context, Handle, 0), Allocate);
        _mapped = DisposeOnFailure.Make(
            new OwnedBuffer(context, Handle, _memory),
            size,
            static (buffer, length) => BindAndMap(buffer.Context, buffer.Handle, buffer.Memory, length));
    }

    /// <summary>Gets the size in bytes.</summary>
    public int Size { get; }

    /// <summary>Gets the buffer handle.</summary>
    public ulong Handle { get; }

    /// <summary>Gets the mapped memory.</summary>
    public Span<byte> Memory
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => NativeMethods.MappedBytes(_mapped, Size);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        NativeMethods.UnmapMemory(_context.Device, _memory);
        NativeMethods.DestroyBuffer(_context.Device, Handle);
        NativeMethods.FreeMemory(_context.Device, _memory);
    }

    /// <summary>Allocates a buffer's memory.</summary>
    /// <param name="buffer">The buffer.</param>
    /// <returns>The memory.</returns>
    /// <exception cref="InvalidOperationException">The GPU could not allocate the memory.</exception>
    private static ulong Allocate(OwnedBuffer buffer)
    {
        Span<byte> requirements = stackalloc byte[VkEnums.MemoryRequirementsSize];
        NativeMethods.GetBufferMemoryRequirements(buffer.Context.Device, buffer.Handle, requirements);
        return VulkanMemory.Allocate(buffer.Context, requirements, VkEnums.MemoryHostVisible | VkEnums.MemoryHostCoherent);
    }

    /// <summary>Binds memory to a buffer and maps it.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="buffer">The buffer.</param>
    /// <param name="memory">The memory.</param>
    /// <param name="size">The number of bytes to map.</param>
    /// <returns>The address of the first mapped byte.</returns>
    /// <exception cref="InvalidOperationException">The GPU could not bind or map the memory.</exception>
    private static nint BindAndMap(VulkanContext context, ulong buffer, ulong memory, int size)
    {
        VkResults.Check(NativeMethods.BindBufferMemory(context.Device, buffer, memory), "The GPU could not bind a buffer's memory.");
        return VkResults.Made(NativeMethods.MapMemory(context.Device, memory, (ulong)size, out var mapped), mapped, "The GPU could not map a buffer's memory.");
    }
}
