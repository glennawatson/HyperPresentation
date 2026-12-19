// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using HyperPresentation.Core.Platform;

namespace HyperPresentation.Rendering.Vulkan.Interop;

/// <summary>
/// The calls of the Vulkan loader as this library makes them: one structure in, one handle out, and no allocation callbacks. Structures
/// go in and out as spans and handles as values, so no caller needs a raw pointer for a call. Dispatchable handles (instance, physical
/// device, device, queue and command buffer) are pointers in Vulkan and are <see cref="nint"/> here; every other handle is 64 bits wide
/// on every system and is <see cref="ulong"/>. Each import has the parameters of the C function in the Vulkan specification and goes to the loader's trampoline, which jumps to the driver's function.
/// Internal: the native interop declarations of this library, whose raw handles a caller could misuse to corrupt native memory.
/// </summary>
internal static partial class NativeMethods
{
    /// <summary>The logical name every import uses. The resolver below maps it to the loader's file name on this system.</summary>
    private const string Library = "vulkan";

    /// <summary>The names the Vulkan loader goes by on Windows and Linux, most specific first.</summary>
    private static readonly string[] LoaderNames = ["vulkan-1.dll", "libvulkan.so.1", "libvulkan.so"];

    /// <summary>The loader's handle, or 0 when no loader is installed.</summary>
    private static readonly nint LoaderHandle = Load(LoaderNames);

    /// <summary>
    /// Initializes static members of the <see cref="NativeMethods"/> class. The loader's file name differs on each system, so the
    /// runtime asks the resolver for the library the imports name.
    /// </summary>
    static NativeMethods() => NativeLibrary.SetDllImportResolver(typeof(NativeMethods).Assembly, ResolveLibrary);

    /// <summary>Native <c>vkCreateInstance</c>.</summary>
    /// <param name="info">The VkInstanceCreateInfo.</param>
    /// <param name="instance">Receives the instance.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int CreateInstance(ReadOnlySpan<byte> info, out nint instance) => CreateInstance(info, 0, out instance);

    /// <summary>Native <c>vkCreateInstance</c>.</summary>
    /// <param name="info">The VkInstanceCreateInfo.</param>
    /// <param name="allocator">The allocation callbacks, always 0.</param>
    /// <param name="instance">Receives the instance.</param>
    /// <returns>A VkResult.</returns>
    [LibraryImport(Library, EntryPoint = "vkCreateInstance")]
    internal static partial int CreateInstance(ReadOnlySpan<byte> info, nint allocator, out nint instance);

    /// <summary>Native <c>vkDestroyInstance</c>.</summary>
    /// <param name="instance">The instance.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void DestroyInstance(nint instance) => DestroyInstance(instance, 0);

    /// <summary>Native <c>vkDestroyInstance</c>.</summary>
    /// <param name="instance">The instance.</param>
    /// <param name="allocator">The allocation callbacks, always 0.</param>
    [LibraryImport(Library, EntryPoint = "vkDestroyInstance")]
    internal static partial void DestroyInstance(nint instance, nint allocator);

    /// <summary>Native <c>vkEnumerateDeviceExtensionProperties</c>, for the driver's own extensions.</summary>
    /// <param name="physicalDevice">The GPU.</param>
    /// <param name="count">The capacity of <paramref name="properties"/>, replaced by the number found.</param>
    /// <param name="properties">Receives the VkExtensionProperties.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int EnumerateDeviceExtensionProperties(nint physicalDevice, ref uint count, Span<byte> properties) =>
        EnumerateDeviceExtensionProperties(physicalDevice, 0, ref count, properties);

    /// <summary>Native <c>vkEnumerateDeviceExtensionProperties</c>.</summary>
    /// <param name="physicalDevice">The GPU.</param>
    /// <param name="layerName">The UTF-8 name of a layer, or 0 for the driver's own extensions.</param>
    /// <param name="count">The capacity of <paramref name="properties"/>, replaced by the number found.</param>
    /// <param name="properties">Receives the VkExtensionProperties.</param>
    /// <returns>A VkResult.</returns>
    [LibraryImport(Library, EntryPoint = "vkEnumerateDeviceExtensionProperties")]
    internal static partial int EnumerateDeviceExtensionProperties(nint physicalDevice, nint layerName, ref uint count, Span<byte> properties);

    /// <summary>Native <c>vkCreateDevice</c>.</summary>
    /// <param name="physicalDevice">The GPU.</param>
    /// <param name="info">The VkDeviceCreateInfo.</param>
    /// <param name="device">Receives the device.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int CreateDevice(nint physicalDevice, ReadOnlySpan<byte> info, out nint device) => CreateDevice(physicalDevice, info, 0, out device);

    /// <summary>Native <c>vkCreateDevice</c>.</summary>
    /// <param name="physicalDevice">The GPU.</param>
    /// <param name="info">The VkDeviceCreateInfo.</param>
    /// <param name="allocator">The allocation callbacks, always 0.</param>
    /// <param name="device">Receives the device.</param>
    /// <returns>A VkResult.</returns>
    [LibraryImport(Library, EntryPoint = "vkCreateDevice")]
    internal static partial int CreateDevice(nint physicalDevice, ReadOnlySpan<byte> info, nint allocator, out nint device);

    /// <summary>Native <c>vkDestroyDevice</c>.</summary>
    /// <param name="device">The device.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void DestroyDevice(nint device) => DestroyDevice(device, 0);

    /// <summary>Native <c>vkDestroyDevice</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="allocator">The allocation callbacks, always 0.</param>
    [LibraryImport(Library, EntryPoint = "vkDestroyDevice")]
    internal static partial void DestroyDevice(nint device, nint allocator);

    /// <summary>Native <c>vkGetDeviceQueue</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="queueFamily">The queue family.</param>
    /// <param name="queueIndex">The queue in the family.</param>
    /// <returns>The queue.</returns>
    internal static nint GetDeviceQueue(nint device, uint queueFamily, uint queueIndex)
    {
        GetDeviceQueue(device, queueFamily, queueIndex, out var queue);
        return queue;
    }

    /// <summary>Native <c>vkGetDeviceQueue</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="queueFamily">The queue family.</param>
    /// <param name="queueIndex">The queue in the family.</param>
    /// <param name="queue">Receives the queue.</param>
    [LibraryImport(Library, EntryPoint = "vkGetDeviceQueue")]
    internal static partial void GetDeviceQueue(nint device, uint queueFamily, uint queueIndex, out nint queue);

    /// <summary>Native <c>vkAllocateMemory</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkMemoryAllocateInfo.</param>
    /// <param name="memory">Receives the memory.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int AllocateMemory(nint device, ReadOnlySpan<byte> info, out ulong memory) => AllocateMemory(device, info, 0, out memory);

    /// <summary>Native <c>vkAllocateMemory</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkMemoryAllocateInfo.</param>
    /// <param name="allocator">The allocation callbacks, always 0.</param>
    /// <param name="memory">Receives the memory.</param>
    /// <returns>A VkResult.</returns>
    [LibraryImport(Library, EntryPoint = "vkAllocateMemory")]
    internal static partial int AllocateMemory(nint device, ReadOnlySpan<byte> info, nint allocator, out ulong memory);

    /// <summary>Native <c>vkFreeMemory</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="memory">The memory.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void FreeMemory(nint device, ulong memory) => FreeMemory(device, memory, 0);

    /// <summary>Native <c>vkFreeMemory</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="memory">The memory.</param>
    /// <param name="allocator">The allocation callbacks, always 0.</param>
    [LibraryImport(Library, EntryPoint = "vkFreeMemory")]
    internal static partial void FreeMemory(nint device, ulong memory, nint allocator);

    /// <summary>Native <c>vkMapMemory</c>, mapping a whole allocation or a range of it.</summary>
    /// <param name="device">The device.</param>
    /// <param name="memory">The memory.</param>
    /// <param name="size">The number of bytes to map, from the start.</param>
    /// <param name="data">Receives the address of the first byte.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int MapMemory(nint device, ulong memory, ulong size, out nint data) => MapMemory(device, memory, 0, size, 0, out data);

    /// <summary>Native <c>vkMapMemory</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="memory">The memory.</param>
    /// <param name="offset">The offset of the range to map.</param>
    /// <param name="size">The number of bytes to map.</param>
    /// <param name="flags">The flags, which Vulkan reserves and must be 0.</param>
    /// <param name="data">Receives the address of the first byte.</param>
    /// <returns>A VkResult.</returns>
    [LibraryImport(Library, EntryPoint = "vkMapMemory")]
    internal static partial int MapMemory(nint device, ulong memory, ulong offset, ulong size, uint flags, out nint data);

    /// <summary>Native <c>vkCreateBuffer</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkBufferCreateInfo.</param>
    /// <param name="buffer">Receives the buffer.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int CreateBuffer(nint device, ReadOnlySpan<byte> info, out ulong buffer) => CreateBuffer(device, info, 0, out buffer);

    /// <summary>Native <c>vkCreateBuffer</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkBufferCreateInfo.</param>
    /// <param name="allocator">The allocation callbacks, always 0.</param>
    /// <param name="buffer">Receives the buffer.</param>
    /// <returns>A VkResult.</returns>
    [LibraryImport(Library, EntryPoint = "vkCreateBuffer")]
    internal static partial int CreateBuffer(nint device, ReadOnlySpan<byte> info, nint allocator, out ulong buffer);

    /// <summary>Native <c>vkDestroyBuffer</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="buffer">The buffer.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void DestroyBuffer(nint device, ulong buffer) => DestroyBuffer(device, buffer, 0);

    /// <summary>Native <c>vkDestroyBuffer</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="buffer">The buffer.</param>
    /// <param name="allocator">The allocation callbacks, always 0.</param>
    [LibraryImport(Library, EntryPoint = "vkDestroyBuffer")]
    internal static partial void DestroyBuffer(nint device, ulong buffer, nint allocator);

    /// <summary>Native <c>vkBindBufferMemory</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="buffer">The buffer.</param>
    /// <param name="memory">The memory.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int BindBufferMemory(nint device, ulong buffer, ulong memory) => BindBufferMemory(device, buffer, memory, 0);

    /// <summary>Native <c>vkBindBufferMemory</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="buffer">The buffer.</param>
    /// <param name="memory">The memory.</param>
    /// <param name="offset">The offset in the memory.</param>
    /// <returns>A VkResult.</returns>
    [LibraryImport(Library, EntryPoint = "vkBindBufferMemory")]
    internal static partial int BindBufferMemory(nint device, ulong buffer, ulong memory, ulong offset);

    /// <summary>Native <c>vkCreateImage</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkImageCreateInfo.</param>
    /// <param name="image">Receives the image.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int CreateImage(nint device, ReadOnlySpan<byte> info, out ulong image) => CreateImage(device, info, 0, out image);

    /// <summary>Native <c>vkCreateImage</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkImageCreateInfo.</param>
    /// <param name="allocator">The allocation callbacks, always 0.</param>
    /// <param name="image">Receives the image.</param>
    /// <returns>A VkResult.</returns>
    [LibraryImport(Library, EntryPoint = "vkCreateImage")]
    internal static partial int CreateImage(nint device, ReadOnlySpan<byte> info, nint allocator, out ulong image);

    /// <summary>Native <c>vkDestroyImage</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="image">The image.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void DestroyImage(nint device, ulong image) => DestroyImage(device, image, 0);

    /// <summary>Native <c>vkDestroyImage</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="image">The image.</param>
    /// <param name="allocator">The allocation callbacks, always 0.</param>
    [LibraryImport(Library, EntryPoint = "vkDestroyImage")]
    internal static partial void DestroyImage(nint device, ulong image, nint allocator);

    /// <summary>Native <c>vkBindImageMemory</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="image">The image.</param>
    /// <param name="memory">The memory.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int BindImageMemory(nint device, ulong image, ulong memory) => BindImageMemory(device, image, memory, 0);

    /// <summary>Native <c>vkBindImageMemory</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="image">The image.</param>
    /// <param name="memory">The memory.</param>
    /// <param name="offset">The offset in the memory.</param>
    /// <returns>A VkResult.</returns>
    [LibraryImport(Library, EntryPoint = "vkBindImageMemory")]
    internal static partial int BindImageMemory(nint device, ulong image, ulong memory, ulong offset);

    /// <summary>Native <c>vkCreateImageView</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkImageViewCreateInfo.</param>
    /// <param name="view">Receives the view.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int CreateImageView(nint device, ReadOnlySpan<byte> info, out ulong view) => CreateImageView(device, info, 0, out view);

    /// <summary>Native <c>vkCreateImageView</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkImageViewCreateInfo.</param>
    /// <param name="allocator">The allocation callbacks, always 0.</param>
    /// <param name="view">Receives the view.</param>
    /// <returns>A VkResult.</returns>
    [LibraryImport(Library, EntryPoint = "vkCreateImageView")]
    internal static partial int CreateImageView(nint device, ReadOnlySpan<byte> info, nint allocator, out ulong view);

    /// <summary>Native <c>vkDestroyImageView</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="view">The view.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void DestroyImageView(nint device, ulong view) => DestroyImageView(device, view, 0);

    /// <summary>Native <c>vkDestroyImageView</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="view">The view.</param>
    /// <param name="allocator">The allocation callbacks, always 0.</param>
    [LibraryImport(Library, EntryPoint = "vkDestroyImageView")]
    internal static partial void DestroyImageView(nint device, ulong view, nint allocator);

    /// <summary>Native <c>vkCreateSampler</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkSamplerCreateInfo.</param>
    /// <param name="sampler">Receives the sampler.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int CreateSampler(nint device, ReadOnlySpan<byte> info, out ulong sampler) => CreateSampler(device, info, 0, out sampler);

    /// <summary>Native <c>vkCreateSampler</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkSamplerCreateInfo.</param>
    /// <param name="allocator">The allocation callbacks, always 0.</param>
    /// <param name="sampler">Receives the sampler.</param>
    /// <returns>A VkResult.</returns>
    [LibraryImport(Library, EntryPoint = "vkCreateSampler")]
    internal static partial int CreateSampler(nint device, ReadOnlySpan<byte> info, nint allocator, out ulong sampler);

    /// <summary>Native <c>vkDestroySampler</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="sampler">The sampler.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void DestroySampler(nint device, ulong sampler) => DestroySampler(device, sampler, 0);

    /// <summary>Native <c>vkDestroySampler</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="sampler">The sampler.</param>
    /// <param name="allocator">The allocation callbacks, always 0.</param>
    [LibraryImport(Library, EntryPoint = "vkDestroySampler")]
    internal static partial void DestroySampler(nint device, ulong sampler, nint allocator);

    /// <summary>Native <c>vkCreateRenderPass</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkRenderPassCreateInfo.</param>
    /// <param name="renderPass">Receives the render pass.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int CreateRenderPass(nint device, ReadOnlySpan<byte> info, out ulong renderPass) => CreateRenderPass(device, info, 0, out renderPass);

    /// <summary>Native <c>vkCreateRenderPass</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkRenderPassCreateInfo.</param>
    /// <param name="allocator">The allocation callbacks, always 0.</param>
    /// <param name="renderPass">Receives the render pass.</param>
    /// <returns>A VkResult.</returns>
    [LibraryImport(Library, EntryPoint = "vkCreateRenderPass")]
    internal static partial int CreateRenderPass(nint device, ReadOnlySpan<byte> info, nint allocator, out ulong renderPass);

    /// <summary>Native <c>vkDestroyRenderPass</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="renderPass">The render pass.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void DestroyRenderPass(nint device, ulong renderPass) => DestroyRenderPass(device, renderPass, 0);

    /// <summary>Native <c>vkDestroyRenderPass</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="renderPass">The render pass.</param>
    /// <param name="allocator">The allocation callbacks, always 0.</param>
    [LibraryImport(Library, EntryPoint = "vkDestroyRenderPass")]
    internal static partial void DestroyRenderPass(nint device, ulong renderPass, nint allocator);

    /// <summary>Native <c>vkCreateFramebuffer</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkFramebufferCreateInfo.</param>
    /// <param name="framebuffer">Receives the framebuffer.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int CreateFramebuffer(nint device, ReadOnlySpan<byte> info, out ulong framebuffer) => CreateFramebuffer(device, info, 0, out framebuffer);

    /// <summary>Native <c>vkCreateFramebuffer</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkFramebufferCreateInfo.</param>
    /// <param name="allocator">The allocation callbacks, always 0.</param>
    /// <param name="framebuffer">Receives the framebuffer.</param>
    /// <returns>A VkResult.</returns>
    [LibraryImport(Library, EntryPoint = "vkCreateFramebuffer")]
    internal static partial int CreateFramebuffer(nint device, ReadOnlySpan<byte> info, nint allocator, out ulong framebuffer);

    /// <summary>Native <c>vkDestroyFramebuffer</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="framebuffer">The framebuffer.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void DestroyFramebuffer(nint device, ulong framebuffer) => DestroyFramebuffer(device, framebuffer, 0);

    /// <summary>Native <c>vkDestroyFramebuffer</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="framebuffer">The framebuffer.</param>
    /// <param name="allocator">The allocation callbacks, always 0.</param>
    [LibraryImport(Library, EntryPoint = "vkDestroyFramebuffer")]
    internal static partial void DestroyFramebuffer(nint device, ulong framebuffer, nint allocator);

    /// <summary>Native <c>vkCreateShaderModule</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkShaderModuleCreateInfo.</param>
    /// <param name="module">Receives the module.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int CreateShaderModule(nint device, ReadOnlySpan<byte> info, out ulong module) => CreateShaderModule(device, info, 0, out module);

    /// <summary>Native <c>vkCreateShaderModule</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkShaderModuleCreateInfo.</param>
    /// <param name="allocator">The allocation callbacks, always 0.</param>
    /// <param name="module">Receives the module.</param>
    /// <returns>A VkResult.</returns>
    [LibraryImport(Library, EntryPoint = "vkCreateShaderModule")]
    internal static partial int CreateShaderModule(nint device, ReadOnlySpan<byte> info, nint allocator, out ulong module);

    /// <summary>Native <c>vkDestroyShaderModule</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="module">The module.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void DestroyShaderModule(nint device, ulong module) => DestroyShaderModule(device, module, 0);

    /// <summary>Native <c>vkDestroyShaderModule</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="module">The module.</param>
    /// <param name="allocator">The allocation callbacks, always 0.</param>
    [LibraryImport(Library, EntryPoint = "vkDestroyShaderModule")]
    internal static partial void DestroyShaderModule(nint device, ulong module, nint allocator);

    /// <summary>Native <c>vkCreateDescriptorSetLayout</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkDescriptorSetLayoutCreateInfo.</param>
    /// <param name="layout">Receives the layout.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int CreateDescriptorSetLayout(nint device, ReadOnlySpan<byte> info, out ulong layout) => CreateDescriptorSetLayout(device, info, 0, out layout);

    /// <summary>Native <c>vkCreateDescriptorSetLayout</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkDescriptorSetLayoutCreateInfo.</param>
    /// <param name="allocator">The allocation callbacks, always 0.</param>
    /// <param name="layout">Receives the layout.</param>
    /// <returns>A VkResult.</returns>
    [LibraryImport(Library, EntryPoint = "vkCreateDescriptorSetLayout")]
    internal static partial int CreateDescriptorSetLayout(nint device, ReadOnlySpan<byte> info, nint allocator, out ulong layout);

    /// <summary>Native <c>vkDestroyDescriptorSetLayout</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="layout">The layout.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void DestroyDescriptorSetLayout(nint device, ulong layout) => DestroyDescriptorSetLayout(device, layout, 0);

    /// <summary>Native <c>vkDestroyDescriptorSetLayout</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="layout">The layout.</param>
    /// <param name="allocator">The allocation callbacks, always 0.</param>
    [LibraryImport(Library, EntryPoint = "vkDestroyDescriptorSetLayout")]
    internal static partial void DestroyDescriptorSetLayout(nint device, ulong layout, nint allocator);

    /// <summary>Native <c>vkCreatePipelineLayout</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkPipelineLayoutCreateInfo.</param>
    /// <param name="layout">Receives the layout.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int CreatePipelineLayout(nint device, ReadOnlySpan<byte> info, out ulong layout) => CreatePipelineLayout(device, info, 0, out layout);

    /// <summary>Native <c>vkCreatePipelineLayout</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkPipelineLayoutCreateInfo.</param>
    /// <param name="allocator">The allocation callbacks, always 0.</param>
    /// <param name="layout">Receives the layout.</param>
    /// <returns>A VkResult.</returns>
    [LibraryImport(Library, EntryPoint = "vkCreatePipelineLayout")]
    internal static partial int CreatePipelineLayout(nint device, ReadOnlySpan<byte> info, nint allocator, out ulong layout);

    /// <summary>Native <c>vkDestroyPipelineLayout</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="layout">The layout.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void DestroyPipelineLayout(nint device, ulong layout) => DestroyPipelineLayout(device, layout, 0);

    /// <summary>Native <c>vkDestroyPipelineLayout</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="layout">The layout.</param>
    /// <param name="allocator">The allocation callbacks, always 0.</param>
    [LibraryImport(Library, EntryPoint = "vkDestroyPipelineLayout")]
    internal static partial void DestroyPipelineLayout(nint device, ulong layout, nint allocator);

    /// <summary>Native <c>vkCreateDescriptorPool</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkDescriptorPoolCreateInfo.</param>
    /// <param name="pool">Receives the pool.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int CreateDescriptorPool(nint device, ReadOnlySpan<byte> info, out ulong pool) => CreateDescriptorPool(device, info, 0, out pool);

    /// <summary>Native <c>vkCreateDescriptorPool</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkDescriptorPoolCreateInfo.</param>
    /// <param name="allocator">The allocation callbacks, always 0.</param>
    /// <param name="pool">Receives the pool.</param>
    /// <returns>A VkResult.</returns>
    [LibraryImport(Library, EntryPoint = "vkCreateDescriptorPool")]
    internal static partial int CreateDescriptorPool(nint device, ReadOnlySpan<byte> info, nint allocator, out ulong pool);

    /// <summary>Native <c>vkDestroyDescriptorPool</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="pool">The pool.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void DestroyDescriptorPool(nint device, ulong pool) => DestroyDescriptorPool(device, pool, 0);

    /// <summary>Native <c>vkDestroyDescriptorPool</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="pool">The pool.</param>
    /// <param name="allocator">The allocation callbacks, always 0.</param>
    [LibraryImport(Library, EntryPoint = "vkDestroyDescriptorPool")]
    internal static partial void DestroyDescriptorPool(nint device, ulong pool, nint allocator);

    /// <summary>Native <c>vkFreeDescriptorSets</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="pool">The pool.</param>
    /// <param name="sets">The sets.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int FreeDescriptorSets(nint device, ulong pool, ReadOnlySpan<ulong> sets) => FreeDescriptorSets(device, pool, (uint)sets.Length, sets);

    /// <summary>Native <c>vkFreeDescriptorSets</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="pool">The pool.</param>
    /// <param name="count">The number of sets.</param>
    /// <param name="sets">The sets.</param>
    /// <returns>A VkResult.</returns>
    [LibraryImport(Library, EntryPoint = "vkFreeDescriptorSets")]
    internal static partial int FreeDescriptorSets(nint device, ulong pool, uint count, ReadOnlySpan<ulong> sets);

    /// <summary>Native <c>vkUpdateDescriptorSets</c>, for one write and no copies.</summary>
    /// <param name="device">The device.</param>
    /// <param name="write">The VkWriteDescriptorSet.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void UpdateDescriptorSets(nint device, ReadOnlySpan<byte> write) => UpdateDescriptorSets(device, 1, write, 0, default);

    /// <summary>Native <c>vkUpdateDescriptorSets</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="writeCount">The number of writes.</param>
    /// <param name="writes">The VkWriteDescriptorSet values.</param>
    /// <param name="copyCount">The number of copies.</param>
    /// <param name="copies">The VkCopyDescriptorSet values.</param>
    [LibraryImport(Library, EntryPoint = "vkUpdateDescriptorSets")]
    internal static partial void UpdateDescriptorSets(nint device, uint writeCount, ReadOnlySpan<byte> writes, uint copyCount, ReadOnlySpan<byte> copies);

    /// <summary>Native <c>vkCreateGraphicsPipelines</c>, for one pipeline and no pipeline cache.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkGraphicsPipelineCreateInfo.</param>
    /// <param name="pipeline">Receives the pipeline.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int CreateGraphicsPipeline(nint device, ReadOnlySpan<byte> info, out ulong pipeline) => CreateGraphicsPipelines(device, 0, 1, info, 0, out pipeline);

    /// <summary>Native <c>vkDestroyPipeline</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="pipeline">The pipeline.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void DestroyPipeline(nint device, ulong pipeline) => DestroyPipeline(device, pipeline, 0);

    /// <summary>Native <c>vkDestroyPipeline</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="pipeline">The pipeline.</param>
    /// <param name="allocator">The allocation callbacks, always 0.</param>
    [LibraryImport(Library, EntryPoint = "vkDestroyPipeline")]
    internal static partial void DestroyPipeline(nint device, ulong pipeline, nint allocator);

    /// <summary>Native <c>vkCreateCommandPool</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkCommandPoolCreateInfo.</param>
    /// <param name="pool">Receives the pool.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int CreateCommandPool(nint device, ReadOnlySpan<byte> info, out ulong pool) => CreateCommandPool(device, info, 0, out pool);

    /// <summary>Native <c>vkCreateCommandPool</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkCommandPoolCreateInfo.</param>
    /// <param name="allocator">The allocation callbacks, always 0.</param>
    /// <param name="pool">Receives the pool.</param>
    /// <returns>A VkResult.</returns>
    [LibraryImport(Library, EntryPoint = "vkCreateCommandPool")]
    internal static partial int CreateCommandPool(nint device, ReadOnlySpan<byte> info, nint allocator, out ulong pool);

    /// <summary>Native <c>vkDestroyCommandPool</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="pool">The pool.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void DestroyCommandPool(nint device, ulong pool) => DestroyCommandPool(device, pool, 0);

    /// <summary>Native <c>vkDestroyCommandPool</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="pool">The pool.</param>
    /// <param name="allocator">The allocation callbacks, always 0.</param>
    [LibraryImport(Library, EntryPoint = "vkDestroyCommandPool")]
    internal static partial void DestroyCommandPool(nint device, ulong pool, nint allocator);

    /// <summary>Native <c>vkAllocateCommandBuffers</c>, for one command buffer.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkCommandBufferAllocateInfo, which asks for one buffer.</param>
    /// <param name="buffer">Receives the command buffer.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int AllocateCommandBuffer(nint device, ReadOnlySpan<byte> info, out nint buffer) => AllocateCommandBuffers(device, info, out buffer);

    /// <summary>Native <c>vkCreateFence</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkFenceCreateInfo.</param>
    /// <param name="fence">Receives the fence.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int CreateFence(nint device, ReadOnlySpan<byte> info, out ulong fence) => CreateFence(device, info, 0, out fence);

    /// <summary>Native <c>vkCreateFence</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkFenceCreateInfo.</param>
    /// <param name="allocator">The allocation callbacks, always 0.</param>
    /// <param name="fence">Receives the fence.</param>
    /// <returns>A VkResult.</returns>
    [LibraryImport(Library, EntryPoint = "vkCreateFence")]
    internal static partial int CreateFence(nint device, ReadOnlySpan<byte> info, nint allocator, out ulong fence);

    /// <summary>Native <c>vkDestroyFence</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="fence">The fence.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void DestroyFence(nint device, ulong fence) => DestroyFence(device, fence, 0);

    /// <summary>Native <c>vkDestroyFence</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="fence">The fence.</param>
    /// <param name="allocator">The allocation callbacks, always 0.</param>
    [LibraryImport(Library, EntryPoint = "vkDestroyFence")]
    internal static partial void DestroyFence(nint device, ulong fence, nint allocator);

    /// <summary>Native <c>vkCreateSemaphore</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkSemaphoreCreateInfo.</param>
    /// <param name="semaphore">Receives the semaphore.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int CreateSemaphore(nint device, ReadOnlySpan<byte> info, out ulong semaphore) => CreateSemaphore(device, info, 0, out semaphore);

    /// <summary>Native <c>vkCreateSemaphore</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkSemaphoreCreateInfo.</param>
    /// <param name="allocator">The allocation callbacks, always 0.</param>
    /// <param name="semaphore">Receives the semaphore.</param>
    /// <returns>A VkResult.</returns>
    [LibraryImport(Library, EntryPoint = "vkCreateSemaphore")]
    internal static partial int CreateSemaphore(nint device, ReadOnlySpan<byte> info, nint allocator, out ulong semaphore);

    /// <summary>Native <c>vkDestroySemaphore</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="semaphore">The semaphore.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void DestroySemaphore(nint device, ulong semaphore) => DestroySemaphore(device, semaphore, 0);

    /// <summary>Native <c>vkDestroySemaphore</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="semaphore">The semaphore.</param>
    /// <param name="allocator">The allocation callbacks, always 0.</param>
    [LibraryImport(Library, EntryPoint = "vkDestroySemaphore")]
    internal static partial void DestroySemaphore(nint device, ulong semaphore, nint allocator);

    /// <summary>Native <c>vkCreateWin32SurfaceKHR</c>.</summary>
    /// <param name="instance">The instance.</param>
    /// <param name="info">The VkWin32SurfaceCreateInfoKHR.</param>
    /// <param name="surface">Receives the surface.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int CreateWin32Surface(nint instance, ReadOnlySpan<byte> info, out ulong surface) => CreateWin32Surface(instance, info, 0, out surface);

    /// <summary>Native <c>vkCreateWin32SurfaceKHR</c>, which only the Windows loader exports.</summary>
    /// <param name="instance">The instance, made with VK_KHR_win32_surface.</param>
    /// <param name="info">The VkWin32SurfaceCreateInfoKHR.</param>
    /// <param name="allocator">The allocation callbacks, always 0.</param>
    /// <param name="surface">Receives the surface.</param>
    /// <returns>A VkResult.</returns>
    [LibraryImport(Library, EntryPoint = "vkCreateWin32SurfaceKHR")]
    internal static partial int CreateWin32Surface(nint instance, ReadOnlySpan<byte> info, nint allocator, out ulong surface);

    /// <summary>Native <c>vkCreateXlibSurfaceKHR</c>.</summary>
    /// <param name="instance">The instance.</param>
    /// <param name="info">The VkXlibSurfaceCreateInfoKHR.</param>
    /// <param name="surface">Receives the surface.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int CreateXlibSurface(nint instance, ReadOnlySpan<byte> info, out ulong surface) => CreateXlibSurface(instance, info, 0, out surface);

    /// <summary>Native <c>vkCreateXlibSurfaceKHR</c>, which the Linux loader exports.</summary>
    /// <param name="instance">The instance, made with VK_KHR_xlib_surface.</param>
    /// <param name="info">The VkXlibSurfaceCreateInfoKHR.</param>
    /// <param name="allocator">The allocation callbacks, always 0.</param>
    /// <param name="surface">Receives the surface.</param>
    /// <returns>A VkResult.</returns>
    [LibraryImport(Library, EntryPoint = "vkCreateXlibSurfaceKHR")]
    internal static partial int CreateXlibSurface(nint instance, ReadOnlySpan<byte> info, nint allocator, out ulong surface);

    /// <summary>Native <c>vkDestroySurfaceKHR</c>.</summary>
    /// <param name="instance">The instance.</param>
    /// <param name="surface">The surface.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void DestroySurface(nint instance, ulong surface) => DestroySurface(instance, surface, 0);

    /// <summary>Native <c>vkDestroySurfaceKHR</c>.</summary>
    /// <param name="instance">The instance.</param>
    /// <param name="surface">The surface.</param>
    /// <param name="allocator">The allocation callbacks, always 0.</param>
    [LibraryImport(Library, EntryPoint = "vkDestroySurfaceKHR")]
    internal static partial void DestroySurface(nint instance, ulong surface, nint allocator);

    /// <summary>Native <c>vkCreateSwapchainKHR</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkSwapchainCreateInfoKHR.</param>
    /// <param name="swapchain">Receives the swapchain.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int CreateSwapchain(nint device, ReadOnlySpan<byte> info, out ulong swapchain) => CreateSwapchain(device, info, 0, out swapchain);

    /// <summary>Native <c>vkCreateSwapchainKHR</c>.</summary>
    /// <param name="device">The device, made with VK_KHR_swapchain.</param>
    /// <param name="info">The VkSwapchainCreateInfoKHR.</param>
    /// <param name="allocator">The allocation callbacks, always 0.</param>
    /// <param name="swapchain">Receives the swapchain.</param>
    /// <returns>A VkResult.</returns>
    [LibraryImport(Library, EntryPoint = "vkCreateSwapchainKHR")]
    internal static partial int CreateSwapchain(nint device, ReadOnlySpan<byte> info, nint allocator, out ulong swapchain);

    /// <summary>Native <c>vkDestroySwapchainKHR</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="swapchain">The swapchain.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void DestroySwapchain(nint device, ulong swapchain) => DestroySwapchain(device, swapchain, 0);

    /// <summary>Native <c>vkDestroySwapchainKHR</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="swapchain">The swapchain.</param>
    /// <param name="allocator">The allocation callbacks, always 0.</param>
    [LibraryImport(Library, EntryPoint = "vkDestroySwapchainKHR")]
    internal static partial void DestroySwapchain(nint device, ulong swapchain, nint allocator);

    /// <summary>Gets the bytes a driver mapped at an address.</summary>
    /// <param name="address">The address <c>vkMapMemory</c> gave.</param>
    /// <param name="length">The number of bytes mapped.</param>
    /// <returns>The bytes, valid until the memory is unmapped.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static Span<byte> MappedBytes(nint address, int length) =>
        MemoryMarshal.CreateSpan(ref Unsafe.AddByteOffset(ref Unsafe.NullRef<byte>(), address), length);

    /// <summary>Native <c>vkEnumeratePhysicalDevices</c>. Called with a full list, it reports at most that many and says whether more exist.</summary>
    /// <param name="instance">The instance.</param>
    /// <param name="count">The capacity of <paramref name="devices"/>, replaced by the number found.</param>
    /// <param name="devices">Receives the physical devices.</param>
    /// <returns>A VkResult.</returns>
    [LibraryImport(Library, EntryPoint = "vkEnumeratePhysicalDevices")]
    internal static partial int EnumeratePhysicalDevices(nint instance, ref uint count, Span<nint> devices);

    /// <summary>Native <c>vkGetPhysicalDeviceProperties</c>.</summary>
    /// <param name="physicalDevice">The GPU.</param>
    /// <param name="properties">Receives the VkPhysicalDeviceProperties.</param>
    [LibraryImport(Library, EntryPoint = "vkGetPhysicalDeviceProperties")]
    internal static partial void GetPhysicalDeviceProperties(nint physicalDevice, Span<byte> properties);

    /// <summary>Native <c>vkGetPhysicalDeviceQueueFamilyProperties</c>.</summary>
    /// <param name="physicalDevice">The GPU.</param>
    /// <param name="count">The capacity of <paramref name="properties"/>, replaced by the number found.</param>
    /// <param name="properties">Receives the VkQueueFamilyProperties.</param>
    [LibraryImport(Library, EntryPoint = "vkGetPhysicalDeviceQueueFamilyProperties")]
    internal static partial void GetPhysicalDeviceQueueFamilyProperties(nint physicalDevice, ref uint count, Span<byte> properties);

    /// <summary>Native <c>vkDeviceWaitIdle</c>.</summary>
    /// <param name="device">The device.</param>
    /// <returns>A VkResult.</returns>
    [LibraryImport(Library, EntryPoint = "vkDeviceWaitIdle")]
    internal static partial int DeviceWaitIdle(nint device);

    /// <summary>Native <c>vkGetPhysicalDeviceMemoryProperties</c>.</summary>
    /// <param name="physicalDevice">The GPU.</param>
    /// <param name="properties">Receives the VkPhysicalDeviceMemoryProperties, 520 bytes.</param>
    [LibraryImport(Library, EntryPoint = "vkGetPhysicalDeviceMemoryProperties")]
    internal static partial void GetPhysicalDeviceMemoryProperties(nint physicalDevice, Span<byte> properties);

    /// <summary>Native <c>vkGetPhysicalDeviceFormatProperties</c>.</summary>
    /// <param name="physicalDevice">The GPU.</param>
    /// <param name="format">The VkFormat.</param>
    /// <param name="properties">Receives the VkFormatProperties, 12 bytes.</param>
    [LibraryImport(Library, EntryPoint = "vkGetPhysicalDeviceFormatProperties")]
    internal static partial void GetPhysicalDeviceFormatProperties(nint physicalDevice, uint format, Span<byte> properties);

    /// <summary>Native <c>vkGetPhysicalDeviceImageFormatProperties2</c>, which Vulkan 1.1 and later have.</summary>
    /// <param name="physicalDevice">The GPU.</param>
    /// <param name="info">The VkPhysicalDeviceImageFormatInfo2.</param>
    /// <param name="properties">Receives the VkImageFormatProperties2, with the structures chained to it.</param>
    /// <returns>A VkResult.</returns>
    [LibraryImport(Library, EntryPoint = "vkGetPhysicalDeviceImageFormatProperties2")]
    internal static partial int GetPhysicalDeviceImageFormatProperties2(nint physicalDevice, ReadOnlySpan<byte> info, Span<byte> properties);

    /// <summary>Native <c>vkUnmapMemory</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="memory">The memory.</param>
    [LibraryImport(Library, EntryPoint = "vkUnmapMemory")]
    internal static partial void UnmapMemory(nint device, ulong memory);

    /// <summary>Native <c>vkGetBufferMemoryRequirements</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="buffer">The buffer.</param>
    /// <param name="requirements">Receives the VkMemoryRequirements, 24 bytes.</param>
    [LibraryImport(Library, EntryPoint = "vkGetBufferMemoryRequirements")]
    internal static partial void GetBufferMemoryRequirements(nint device, ulong buffer, Span<byte> requirements);

    /// <summary>Native <c>vkGetImageMemoryRequirements</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="image">The image.</param>
    /// <param name="requirements">Receives the VkMemoryRequirements, 24 bytes.</param>
    [LibraryImport(Library, EntryPoint = "vkGetImageMemoryRequirements")]
    internal static partial void GetImageMemoryRequirements(nint device, ulong image, Span<byte> requirements);

    /// <summary>Native <c>vkAllocateDescriptorSets</c>. The number of sets is in the info, and <paramref name="sets"/> must hold that many.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkDescriptorSetAllocateInfo.</param>
    /// <param name="sets">Receives the sets.</param>
    /// <returns>A VkResult.</returns>
    [LibraryImport(Library, EntryPoint = "vkAllocateDescriptorSets")]
    internal static partial int AllocateDescriptorSets(nint device, ReadOnlySpan<byte> info, out ulong sets);

    /// <summary>Native <c>vkCreateGraphicsPipelines</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="cache">The pipeline cache, or 0 for none.</param>
    /// <param name="count">The number of pipelines.</param>
    /// <param name="infos">The VkGraphicsPipelineCreateInfo values.</param>
    /// <param name="allocator">The allocation callbacks, always 0.</param>
    /// <param name="pipelines">Receives the pipelines.</param>
    /// <returns>A VkResult.</returns>
    [LibraryImport(Library, EntryPoint = "vkCreateGraphicsPipelines")]
    internal static partial int CreateGraphicsPipelines(nint device, ulong cache, uint count, ReadOnlySpan<byte> infos, nint allocator, out ulong pipelines);

    /// <summary>Native <c>vkAllocateCommandBuffers</c>. The number of buffers is in the info, and <paramref name="buffers"/> must hold that many.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkCommandBufferAllocateInfo.</param>
    /// <param name="buffers">Receives the command buffers.</param>
    /// <returns>A VkResult.</returns>
    [LibraryImport(Library, EntryPoint = "vkAllocateCommandBuffers")]
    internal static partial int AllocateCommandBuffers(nint device, ReadOnlySpan<byte> info, out nint buffers);

    /// <summary>Native <c>vkGetPhysicalDeviceSurfaceSupportKHR</c>.</summary>
    /// <param name="physicalDevice">The GPU.</param>
    /// <param name="queueFamily">The queue family.</param>
    /// <param name="surface">The surface.</param>
    /// <param name="supported">Receives nonzero when the queue family can present to the surface.</param>
    /// <returns>A VkResult.</returns>
    [LibraryImport(Library, EntryPoint = "vkGetPhysicalDeviceSurfaceSupportKHR")]
    internal static partial int GetSurfaceSupport(nint physicalDevice, uint queueFamily, ulong surface, out uint supported);

    /// <summary>Native <c>vkGetPhysicalDeviceSurfaceCapabilitiesKHR</c>.</summary>
    /// <param name="physicalDevice">The GPU.</param>
    /// <param name="surface">The surface.</param>
    /// <param name="capabilities">Receives the VkSurfaceCapabilitiesKHR, 52 bytes.</param>
    /// <returns>A VkResult.</returns>
    [LibraryImport(Library, EntryPoint = "vkGetPhysicalDeviceSurfaceCapabilitiesKHR")]
    internal static partial int GetSurfaceCapabilities(nint physicalDevice, ulong surface, Span<byte> capabilities);

    /// <summary>Native <c>vkGetPhysicalDeviceSurfaceFormatsKHR</c>.</summary>
    /// <param name="physicalDevice">The GPU.</param>
    /// <param name="surface">The surface.</param>
    /// <param name="count">The room in formats on entry and the number written on return.</param>
    /// <param name="formats">Receives VkSurfaceFormatKHR values, 8 bytes each.</param>
    /// <returns>A VkResult.</returns>
    [LibraryImport(Library, EntryPoint = "vkGetPhysicalDeviceSurfaceFormatsKHR")]
    internal static partial int GetSurfaceFormats(nint physicalDevice, ulong surface, ref uint count, Span<byte> formats);

    /// <summary>Native <c>vkGetSwapchainImagesKHR</c>. Called twice by convention: once for the count and once for the images.</summary>
    /// <param name="device">The device.</param>
    /// <param name="swapchain">The swapchain.</param>
    /// <param name="count">The room in images on entry and the number written on return.</param>
    /// <param name="images">Receives the image handles.</param>
    /// <returns>A VkResult.</returns>
    [LibraryImport(Library, EntryPoint = "vkGetSwapchainImagesKHR")]
    internal static partial int GetSwapchainImages(nint device, ulong swapchain, ref uint count, Span<ulong> images);

    /// <summary>Native <c>vkGetImageSubresourceLayout</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="image">The image, made with linear tiling.</param>
    /// <param name="subresource">The VkImageSubresource.</param>
    /// <param name="layout">Receives the VkSubresourceLayout, 40 bytes.</param>
    [LibraryImport(Library, EntryPoint = "vkGetImageSubresourceLayout")]
    internal static partial void GetImageSubresourceLayout(nint device, ulong image, ReadOnlySpan<byte> subresource, Span<byte> layout);

    /// <summary>Native <c>vkGetDeviceProcAddr</c>, for the device extension commands the loader does not export.</summary>
    /// <param name="device">The device.</param>
    /// <param name="name">The UTF-8 function name, ending in a zero byte.</param>
    /// <returns>The function, or 0 when the device does not have it.</returns>
    [LibraryImport(Library, EntryPoint = "vkGetDeviceProcAddr")]
    internal static partial nint GetDeviceProcAddr(nint device, ReadOnlySpan<byte> name);

    /// <summary>Native <c>vkResetCommandPool</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="pool">The pool.</param>
    /// <param name="flags">The flags, 0 to keep the memory.</param>
    /// <returns>A VkResult.</returns>
    [LibraryImport(Library, EntryPoint = "vkResetCommandPool")]
    internal static partial int ResetCommandPool(nint device, ulong pool, uint flags);

    /// <summary>Native <c>vkBeginCommandBuffer</c>.</summary>
    /// <param name="commandBuffer">The command buffer.</param>
    /// <param name="info">The VkCommandBufferBeginInfo.</param>
    /// <returns>A VkResult.</returns>
    [LibraryImport(Library, EntryPoint = "vkBeginCommandBuffer")]
    internal static partial int BeginCommandBuffer(nint commandBuffer, ReadOnlySpan<byte> info);

    /// <summary>Native <c>vkEndCommandBuffer</c>.</summary>
    /// <param name="commandBuffer">The command buffer.</param>
    /// <returns>A VkResult.</returns>
    [LibraryImport(Library, EntryPoint = "vkEndCommandBuffer")]
    internal static partial int EndCommandBuffer(nint commandBuffer);

    /// <summary>Native <c>vkCmdPipelineBarrier</c>.</summary>
    /// <param name="commandBuffer">The command buffer.</param>
    /// <param name="sourceStage">The pipeline stages to wait for.</param>
    /// <param name="destinationStage">The pipeline stages that wait.</param>
    /// <param name="dependencyFlags">The dependency flags.</param>
    /// <param name="memoryBarrierCount">The number of memory barriers.</param>
    /// <param name="memoryBarriers">The VkMemoryBarrier values.</param>
    /// <param name="bufferBarrierCount">The number of buffer barriers.</param>
    /// <param name="bufferBarriers">The VkBufferMemoryBarrier values.</param>
    /// <param name="imageBarrierCount">The number of image barriers.</param>
    /// <param name="imageBarriers">The VkImageMemoryBarrier values.</param>
    [LibraryImport(Library, EntryPoint = "vkCmdPipelineBarrier")]
    internal static partial void CmdPipelineBarrier(
        nint commandBuffer,
        uint sourceStage,
        uint destinationStage,
        uint dependencyFlags,
        uint memoryBarrierCount,
        ReadOnlySpan<byte> memoryBarriers,
        uint bufferBarrierCount,
        ReadOnlySpan<byte> bufferBarriers,
        uint imageBarrierCount,
        ReadOnlySpan<byte> imageBarriers);

    /// <summary>Native <c>vkCmdCopyBufferToImage</c>.</summary>
    /// <param name="commandBuffer">The command buffer.</param>
    /// <param name="buffer">The source buffer.</param>
    /// <param name="image">The destination image.</param>
    /// <param name="imageLayout">The layout of the image.</param>
    /// <param name="regionCount">The number of regions.</param>
    /// <param name="regions">The regions.</param>
    [LibraryImport(Library, EntryPoint = "vkCmdCopyBufferToImage")]
    internal static partial void CmdCopyBufferToImage(nint commandBuffer, ulong buffer, ulong image, uint imageLayout, uint regionCount, in VkBufferImageCopy regions);

    /// <summary>Native <c>vkCmdCopyImageToBuffer</c>.</summary>
    /// <param name="commandBuffer">The command buffer.</param>
    /// <param name="image">The source image.</param>
    /// <param name="imageLayout">The layout of the image.</param>
    /// <param name="buffer">The destination buffer.</param>
    /// <param name="regionCount">The number of regions.</param>
    /// <param name="regions">The regions.</param>
    [LibraryImport(Library, EntryPoint = "vkCmdCopyImageToBuffer")]
    internal static partial void CmdCopyImageToBuffer(nint commandBuffer, ulong image, uint imageLayout, ulong buffer, uint regionCount, in VkBufferImageCopy regions);

    /// <summary>Native <c>vkCmdBeginRenderPass</c>.</summary>
    /// <param name="commandBuffer">The command buffer.</param>
    /// <param name="info">The VkRenderPassBeginInfo.</param>
    /// <param name="contents">The subpass contents.</param>
    [LibraryImport(Library, EntryPoint = "vkCmdBeginRenderPass")]
    internal static partial void CmdBeginRenderPass(nint commandBuffer, ReadOnlySpan<byte> info, uint contents);

    /// <summary>Native <c>vkCmdEndRenderPass</c>.</summary>
    /// <param name="commandBuffer">The command buffer.</param>
    [LibraryImport(Library, EntryPoint = "vkCmdEndRenderPass")]
    internal static partial void CmdEndRenderPass(nint commandBuffer);

    /// <summary>Native <c>vkCmdBindPipeline</c>.</summary>
    /// <param name="commandBuffer">The command buffer.</param>
    /// <param name="bindPoint">The bind point.</param>
    /// <param name="pipeline">The pipeline.</param>
    [LibraryImport(Library, EntryPoint = "vkCmdBindPipeline")]
    internal static partial void CmdBindPipeline(nint commandBuffer, uint bindPoint, ulong pipeline);

    /// <summary>Native <c>vkCmdBindDescriptorSets</c>.</summary>
    /// <param name="commandBuffer">The command buffer.</param>
    /// <param name="bindPoint">The bind point.</param>
    /// <param name="layout">The pipeline layout.</param>
    /// <param name="firstSet">The set number of the first set.</param>
    /// <param name="setCount">The number of sets.</param>
    /// <param name="sets">The descriptor sets.</param>
    /// <param name="dynamicOffsetCount">The number of dynamic offsets.</param>
    /// <param name="dynamicOffsets">The dynamic offsets.</param>
    [LibraryImport(Library, EntryPoint = "vkCmdBindDescriptorSets")]
    internal static partial void CmdBindDescriptorSets(
        nint commandBuffer,
        uint bindPoint,
        ulong layout,
        uint firstSet,
        uint setCount,
        in ulong sets,
        uint dynamicOffsetCount,
        ReadOnlySpan<uint> dynamicOffsets);

    /// <summary>Native <c>vkCmdPushConstants</c>.</summary>
    /// <param name="commandBuffer">The command buffer.</param>
    /// <param name="layout">The pipeline layout.</param>
    /// <param name="stages">The stages that read the constants.</param>
    /// <param name="offset">The offset of the first byte.</param>
    /// <param name="size">The number of bytes.</param>
    /// <param name="values">The values.</param>
    [LibraryImport(Library, EntryPoint = "vkCmdPushConstants")]
    internal static partial void CmdPushConstants(nint commandBuffer, ulong layout, uint stages, uint offset, uint size, ReadOnlySpan<byte> values);

    /// <summary>Native <c>vkCmdSetViewport</c>.</summary>
    /// <param name="commandBuffer">The command buffer.</param>
    /// <param name="firstViewport">The first viewport.</param>
    /// <param name="viewportCount">The number of viewports.</param>
    /// <param name="viewports">The viewports.</param>
    [LibraryImport(Library, EntryPoint = "vkCmdSetViewport")]
    internal static partial void CmdSetViewport(nint commandBuffer, uint firstViewport, uint viewportCount, in VkViewport viewports);

    /// <summary>Native <c>vkCmdSetScissor</c>.</summary>
    /// <param name="commandBuffer">The command buffer.</param>
    /// <param name="firstScissor">The first scissor.</param>
    /// <param name="scissorCount">The number of scissors.</param>
    /// <param name="scissors">The scissors.</param>
    [LibraryImport(Library, EntryPoint = "vkCmdSetScissor")]
    internal static partial void CmdSetScissor(nint commandBuffer, uint firstScissor, uint scissorCount, in VkRect2D scissors);

    /// <summary>Native <c>vkCmdDraw</c>.</summary>
    /// <param name="commandBuffer">The command buffer.</param>
    /// <param name="vertexCount">The vertex count.</param>
    /// <param name="instanceCount">The instance count.</param>
    /// <param name="firstVertex">The first vertex.</param>
    /// <param name="firstInstance">The first instance.</param>
    [LibraryImport(Library, EntryPoint = "vkCmdDraw")]
    internal static partial void CmdDraw(nint commandBuffer, uint vertexCount, uint instanceCount, uint firstVertex, uint firstInstance);

    /// <summary>Native <c>vkCmdClearAttachments</c>.</summary>
    /// <param name="commandBuffer">The command buffer.</param>
    /// <param name="attachmentCount">The number of attachments.</param>
    /// <param name="attachments">The attachments.</param>
    /// <param name="rectCount">The number of rectangles.</param>
    /// <param name="rects">The rectangles.</param>
    [LibraryImport(Library, EntryPoint = "vkCmdClearAttachments")]
    internal static partial void CmdClearAttachments(nint commandBuffer, uint attachmentCount, in VkClearAttachment attachments, uint rectCount, in VkClearRect rects);

    /// <summary>Native <c>vkCmdBlitImage</c>.</summary>
    /// <param name="commandBuffer">The command buffer.</param>
    /// <param name="source">The source image.</param>
    /// <param name="sourceLayout">The layout of the source image.</param>
    /// <param name="destination">The destination image.</param>
    /// <param name="destinationLayout">The layout of the destination image.</param>
    /// <param name="regionCount">The number of regions.</param>
    /// <param name="regions">The regions.</param>
    /// <param name="filter">The filter used when the sizes differ.</param>
    [LibraryImport(Library, EntryPoint = "vkCmdBlitImage")]
    internal static partial void CmdBlitImage(
        nint commandBuffer,
        ulong source,
        uint sourceLayout,
        ulong destination,
        uint destinationLayout,
        uint regionCount,
        in VkImageBlit regions,
        uint filter);

    /// <summary>Native <c>vkCmdCopyImage</c>.</summary>
    /// <param name="commandBuffer">The command buffer.</param>
    /// <param name="source">The source image.</param>
    /// <param name="sourceLayout">The layout of the source image.</param>
    /// <param name="destination">The destination image.</param>
    /// <param name="destinationLayout">The layout of the destination image.</param>
    /// <param name="regionCount">The number of regions.</param>
    /// <param name="regions">The regions.</param>
    [LibraryImport(Library, EntryPoint = "vkCmdCopyImage")]
    internal static partial void CmdCopyImage(
        nint commandBuffer,
        ulong source,
        uint sourceLayout,
        ulong destination,
        uint destinationLayout,
        uint regionCount,
        in VkImageCopy regions);

    /// <summary>Native <c>vkQueueSubmit</c>.</summary>
    /// <param name="queue">The queue.</param>
    /// <param name="submitCount">The number of submissions.</param>
    /// <param name="submits">The VkSubmitInfo values.</param>
    /// <param name="fence">The fence signalled when the work finishes, or 0.</param>
    /// <returns>A VkResult.</returns>
    [LibraryImport(Library, EntryPoint = "vkQueueSubmit")]
    internal static partial int QueueSubmit(nint queue, uint submitCount, ReadOnlySpan<byte> submits, ulong fence);

    /// <summary>Native <c>vkWaitForFences</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="fenceCount">The number of fences.</param>
    /// <param name="fences">The fences.</param>
    /// <param name="waitAll">Nonzero to wait for every fence.</param>
    /// <param name="timeout">The timeout in nanoseconds.</param>
    /// <returns>A VkResult.</returns>
    [LibraryImport(Library, EntryPoint = "vkWaitForFences")]
    internal static partial int WaitForFences(nint device, uint fenceCount, in ulong fences, uint waitAll, ulong timeout);

    /// <summary>Native <c>vkResetFences</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="fenceCount">The number of fences.</param>
    /// <param name="fences">The fences.</param>
    /// <returns>A VkResult.</returns>
    [LibraryImport(Library, EntryPoint = "vkResetFences")]
    internal static partial int ResetFences(nint device, uint fenceCount, in ulong fences);

    /// <summary>Native <c>vkAcquireNextImageKHR</c>.</summary>
    /// <param name="device">The device, made with VK_KHR_swapchain.</param>
    /// <param name="swapchain">The swapchain.</param>
    /// <param name="timeout">The longest wait in nanoseconds.</param>
    /// <param name="semaphore">A semaphore to signal, or 0.</param>
    /// <param name="fence">A fence to signal, or 0.</param>
    /// <param name="index">Receives the index of the image.</param>
    /// <returns>A VkResult.</returns>
    [LibraryImport(Library, EntryPoint = "vkAcquireNextImageKHR")]
    internal static partial int AcquireNextImage(nint device, ulong swapchain, ulong timeout, ulong semaphore, ulong fence, out uint index);

    /// <summary>Native <c>vkQueuePresentKHR</c>.</summary>
    /// <param name="queue">The queue, of a device made with VK_KHR_swapchain.</param>
    /// <param name="info">The VkPresentInfoKHR.</param>
    /// <returns>A VkResult.</returns>
    [LibraryImport(Library, EntryPoint = "vkQueuePresentKHR")]
    internal static partial int QueuePresent(nint queue, ReadOnlySpan<byte> info);

    /// <summary>Gives the loader's handle to the runtime when it asks for the library every import names.</summary>
    /// <param name="name">The library name the import gave.</param>
    /// <param name="assembly">The assembly that has the import.</param>
    /// <param name="searchPath">The search path the import asked for.</param>
    /// <returns>The loader's handle, or 0 to let the runtime look for the name itself, which then fails as a missing library does.</returns>
    /// <remarks>Internal so the tests can ask for a name the loader does not answer to.</remarks>
    internal static nint ResolveLibrary(string name, Assembly assembly, DllImportSearchPath? searchPath) =>
        string.Equals(name, Library, StringComparison.Ordinal) ? LoaderHandle : 0;

    /// <summary>Loads the first of the loader's names that can be.</summary>
    /// <param name="names">The names, most specific first.</param>
    /// <returns>The handle, or 0 when none loads.</returns>
    private static nint Load(string[] names)
    {
        // A failed load leaves the handle 0.
        _ = NativeLibraries.TryLoad(names, out var handle);
        return handle;
    }
}
