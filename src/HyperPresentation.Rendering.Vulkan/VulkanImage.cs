// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Rendering.Vulkan.Interop;
using HyperPresentation.Windowing;

namespace HyperPresentation.Rendering.Vulkan;

/// <summary>A 2D BGRA image in GPU memory with a view, used for tiles and for the frame the compositor draws.</summary>
[DebuggerDisplay("VulkanImage: {Width} x {Height}")]
public sealed class VulkanImage : IDisposable
{
    /// <summary>A size that holds any structure built here.</summary>
    private const int InfoSize = 96;

    /// <summary>The image type 2D.</summary>
    private const uint Type2D = 1;

    /// <summary>The sample count of one sample per pixel.</summary>
    private const uint OneSample = 1;

    /// <summary>The context.</summary>
    private readonly VulkanContext _context;

    /// <summary>The memory handle.</summary>
    private readonly ulong _memory;

    /// <summary>Initializes a new instance of the <see cref="VulkanImage"/> class.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <param name="usage">The image usage bits.</param>
    /// <exception cref="InvalidOperationException">The GPU could not create or back the image. Nothing the GPU made is left behind.</exception>
    public VulkanImage(VulkanContext context, int width, int height, uint usage)
    {
        _context = context;
        Width = width;
        Height = height;
        Span<byte> info = stackalloc byte[InfoSize];
        var create = new VkWriter(info);
        create.U32(VkEnums.ImageCreateInfoType);
        create.Pointer(0);
        create.U32(0);
        create.U32(Type2D);
        create.U32(VkEnums.FormatB8G8R8A8Unorm);
        create.U32((uint)width);
        create.U32((uint)height);
        create.U32(1);
        create.U32(1);
        create.U32(1);
        create.U32(OneSample);
        create.U32(0);
        create.U32(usage);
        create.U32(0);
        create.U32(0);
        create.Pointer(0);
        create.U32(VkEnums.LayoutUndefined);
        Handle = VkResults.Made(NativeMethods.CreateImage(context.Device, info, out var image), image, "The GPU could not create an image.");

        // What is made after the image has no other owner, so a failure frees it all.
        _memory = DisposeOnFailure.Make(new OwnedImage(context, Handle, 0), static image => Back(image.Context, image.Handle));
        View = DisposeOnFailure.Make(new OwnedImage(context, Handle, _memory), static image => CreateView(image.Context, image.Handle));
    }

    /// <summary>Gets the width in pixels.</summary>
    public int Width { get; }

    /// <summary>Gets the height in pixels.</summary>
    public int Height { get; }

    /// <summary>Gets the image handle.</summary>
    public ulong Handle { get; }

    /// <summary>Gets the view handle.</summary>
    public ulong View { get; }

    /// <inheritdoc/>
    public void Dispose()
    {
        NativeMethods.DestroyImageView(_context.Device, View);
        NativeMethods.DestroyImage(_context.Device, Handle);
        NativeMethods.FreeMemory(_context.Device, _memory);
    }

    /// <summary>Allocates device memory for an image and binds it.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="image">The image.</param>
    /// <returns>The memory, which the caller frees.</returns>
    /// <exception cref="InvalidOperationException">The GPU could not allocate or bind the memory. The memory is freed when the bind fails.</exception>
    private static ulong Back(VulkanContext context, ulong image)
    {
        Span<byte> requirements = stackalloc byte[VkEnums.MemoryRequirementsSize];
        NativeMethods.GetImageMemoryRequirements(context.Device, image, requirements);
        var memory = VulkanMemory.Allocate(context, requirements, VkEnums.MemoryDeviceLocal);
        VkResults.CheckOrDispose(NativeMethods.BindImageMemory(context.Device, image, memory), new OwnedImage(context, 0, memory), "The GPU could not bind an image's memory.");
        return memory;
    }

    /// <summary>Creates the view of an image.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="image">The image.</param>
    /// <returns>The view handle.</returns>
    /// <exception cref="InvalidOperationException">The GPU could not create the view.</exception>
    private static ulong CreateView(VulkanContext context, ulong image)
    {
        Span<byte> info = stackalloc byte[InfoSize];
        var create = new VkWriter(info);
        create.U32(VkEnums.ImageViewCreateInfoType);
        create.Pointer(0);
        create.U32(0);
        create.U64(image);
        create.U32(Type2D);
        create.U32(VkEnums.FormatB8G8R8A8Unorm);

        // The four component swizzles stay identity, which is zero.
        create.U32(0);
        create.U32(0);
        create.U32(0);
        create.U32(0);
        create.U32(VkEnums.AspectColor);
        create.U32(0);
        create.U32(1);
        create.U32(0);
        create.U32(1);
        return VkResults.Made(NativeMethods.CreateImageView(context.Device, info, out var view), view, "The GPU could not create an image view.");
    }
}
