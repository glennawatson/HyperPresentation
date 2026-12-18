// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Rendering.Vulkan.Interop;

namespace HyperPresentation.Rendering.Vulkan;

/// <summary>The image a frame is drawn into and the framebuffer that draws onto it.</summary>
[DebuggerDisplay("VulkanFrameTarget: {Width} x {Height}")]
public sealed class VulkanFrameTarget : IDisposable
{
    /// <summary>A size that holds any structure built here.</summary>
    private const int StructSize = 96;

    /// <summary>The context.</summary>
    private readonly VulkanContext _context;

    /// <summary>Initializes a new instance of the <see cref="VulkanFrameTarget"/> class.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="renderPass">The render pass the framebuffer is compatible with.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <exception cref="InvalidOperationException">The GPU could not create the target.</exception>
    public VulkanFrameTarget(VulkanContext context, ulong renderPass, int width, int height)
        : this(context, renderPass, width, height, VkEnums.ImageUsageColorAttachment | VkEnums.ImageUsageTransferSource)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="VulkanFrameTarget"/> class whose image has the uses asked for.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="renderPass">The render pass the framebuffer is compatible with.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <param name="usage">The image usage bits, which include drawing into the image.</param>
    /// <exception cref="InvalidOperationException">The GPU could not create the target.</exception>
    public VulkanFrameTarget(VulkanContext context, ulong renderPass, int width, int height, uint usage)
    {
        _context = context;
        Width = width;
        Height = height;
        Image = new(context, width, height, usage);
        var view = Image.View;
        Span<byte> info = stackalloc byte[StructSize];
        var writer = new VkWriter(info);
        writer.U32(VkEnums.FramebufferCreateInfoType);
        writer.Pointer(0);
        writer.U32(0);
        writer.U64(renderPass);
        writer.U32(1);
        writer.Pointer(VkWriter.AddressOf(new ReadOnlySpan<ulong>(in view)));
        writer.U32((uint)width);
        writer.U32((uint)height);
        writer.U32(1);
        var result = NativeMethods.CreateFramebuffer(context.Device, info, out var framebuffer);
        Framebuffer = VkResults.MadeOrDispose(result, framebuffer, Image, "The GPU could not create a framebuffer.");
    }

    /// <summary>Gets the width in pixels.</summary>
    public int Width { get; }

    /// <summary>Gets the height in pixels.</summary>
    public int Height { get; }

    /// <summary>Gets the image frames are drawn into.</summary>
    public VulkanImage Image { get; }

    /// <summary>Gets the framebuffer handle.</summary>
    public ulong Framebuffer { get; }

    /// <inheritdoc/>
    public void Dispose()
    {
        NativeMethods.DestroyFramebuffer(_context.Device, Framebuffer);
        Image.Dispose();
    }
}
