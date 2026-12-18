// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace HyperPresentation.Rendering.Vulkan.Interop;

/// <summary>
/// The calls of the Vulkan loader as this library makes them: one structure in, one handle out, and no allocation callbacks. Structures
/// go in and out as spans and handles as values, so no caller needs a raw pointer for a call. Dispatchable handles (instance, physical
/// device, device, queue and command buffer) are pointers in Vulkan and are <see cref="nint"/> here; every other handle is 64 bits wide
/// on every system and is <see cref="ulong"/>. The functions the loader exports are in <c>NativeMethods.Loader.cs</c>.
/// Internal: the native interop declarations of this library, whose raw handles a caller could misuse to corrupt native memory.
/// </summary>
internal static partial class NativeMethods
{
    /// <summary>Native <c>vkCreateInstance</c>.</summary>
    /// <param name="info">The VkInstanceCreateInfo.</param>
    /// <param name="instance">Receives the instance.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int CreateInstance(ReadOnlySpan<byte> info, out nint instance) => CreateInstance(info, 0, out instance);

    /// <summary>Native <c>vkDestroyInstance</c>.</summary>
    /// <param name="instance">The instance.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void DestroyInstance(nint instance) => DestroyInstance(instance, 0);

    /// <summary>Native <c>vkEnumerateDeviceExtensionProperties</c>, for the driver's own extensions.</summary>
    /// <param name="physicalDevice">The GPU.</param>
    /// <param name="count">The capacity of <paramref name="properties"/>, replaced by the number found.</param>
    /// <param name="properties">Receives the VkExtensionProperties.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int EnumerateDeviceExtensionProperties(nint physicalDevice, ref uint count, Span<byte> properties) =>
        EnumerateDeviceExtensionProperties(physicalDevice, 0, ref count, properties);

    /// <summary>Native <c>vkCreateDevice</c>.</summary>
    /// <param name="physicalDevice">The GPU.</param>
    /// <param name="info">The VkDeviceCreateInfo.</param>
    /// <param name="device">Receives the device.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int CreateDevice(nint physicalDevice, ReadOnlySpan<byte> info, out nint device) => CreateDevice(physicalDevice, info, 0, out device);

    /// <summary>Native <c>vkDestroyDevice</c>.</summary>
    /// <param name="device">The device.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void DestroyDevice(nint device) => DestroyDevice(device, 0);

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

    /// <summary>Native <c>vkAllocateMemory</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkMemoryAllocateInfo.</param>
    /// <param name="memory">Receives the memory.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int AllocateMemory(nint device, ReadOnlySpan<byte> info, out ulong memory) => AllocateMemory(device, info, 0, out memory);

    /// <summary>Native <c>vkFreeMemory</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="memory">The memory.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void FreeMemory(nint device, ulong memory) => FreeMemory(device, memory, 0);

    /// <summary>Native <c>vkMapMemory</c>, mapping a whole allocation or a range of it.</summary>
    /// <param name="device">The device.</param>
    /// <param name="memory">The memory.</param>
    /// <param name="size">The number of bytes to map, from the start.</param>
    /// <param name="data">Receives the address of the first byte.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int MapMemory(nint device, ulong memory, ulong size, out nint data) => MapMemory(device, memory, 0, size, 0, out data);

    /// <summary>Native <c>vkCreateBuffer</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkBufferCreateInfo.</param>
    /// <param name="buffer">Receives the buffer.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int CreateBuffer(nint device, ReadOnlySpan<byte> info, out ulong buffer) => CreateBuffer(device, info, 0, out buffer);

    /// <summary>Native <c>vkDestroyBuffer</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="buffer">The buffer.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void DestroyBuffer(nint device, ulong buffer) => DestroyBuffer(device, buffer, 0);

    /// <summary>Native <c>vkBindBufferMemory</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="buffer">The buffer.</param>
    /// <param name="memory">The memory.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int BindBufferMemory(nint device, ulong buffer, ulong memory) => BindBufferMemory(device, buffer, memory, 0);

    /// <summary>Native <c>vkCreateImage</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkImageCreateInfo.</param>
    /// <param name="image">Receives the image.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int CreateImage(nint device, ReadOnlySpan<byte> info, out ulong image) => CreateImage(device, info, 0, out image);

    /// <summary>Native <c>vkDestroyImage</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="image">The image.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void DestroyImage(nint device, ulong image) => DestroyImage(device, image, 0);

    /// <summary>Native <c>vkBindImageMemory</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="image">The image.</param>
    /// <param name="memory">The memory.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int BindImageMemory(nint device, ulong image, ulong memory) => BindImageMemory(device, image, memory, 0);

    /// <summary>Native <c>vkCreateImageView</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkImageViewCreateInfo.</param>
    /// <param name="view">Receives the view.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int CreateImageView(nint device, ReadOnlySpan<byte> info, out ulong view) => CreateImageView(device, info, 0, out view);

    /// <summary>Native <c>vkDestroyImageView</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="view">The view.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void DestroyImageView(nint device, ulong view) => DestroyImageView(device, view, 0);

    /// <summary>Native <c>vkCreateSampler</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkSamplerCreateInfo.</param>
    /// <param name="sampler">Receives the sampler.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int CreateSampler(nint device, ReadOnlySpan<byte> info, out ulong sampler) => CreateSampler(device, info, 0, out sampler);

    /// <summary>Native <c>vkDestroySampler</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="sampler">The sampler.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void DestroySampler(nint device, ulong sampler) => DestroySampler(device, sampler, 0);

    /// <summary>Native <c>vkCreateRenderPass</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkRenderPassCreateInfo.</param>
    /// <param name="renderPass">Receives the render pass.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int CreateRenderPass(nint device, ReadOnlySpan<byte> info, out ulong renderPass) => CreateRenderPass(device, info, 0, out renderPass);

    /// <summary>Native <c>vkDestroyRenderPass</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="renderPass">The render pass.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void DestroyRenderPass(nint device, ulong renderPass) => DestroyRenderPass(device, renderPass, 0);

    /// <summary>Native <c>vkCreateFramebuffer</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkFramebufferCreateInfo.</param>
    /// <param name="framebuffer">Receives the framebuffer.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int CreateFramebuffer(nint device, ReadOnlySpan<byte> info, out ulong framebuffer) => CreateFramebuffer(device, info, 0, out framebuffer);

    /// <summary>Native <c>vkDestroyFramebuffer</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="framebuffer">The framebuffer.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void DestroyFramebuffer(nint device, ulong framebuffer) => DestroyFramebuffer(device, framebuffer, 0);

    /// <summary>Native <c>vkCreateShaderModule</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkShaderModuleCreateInfo.</param>
    /// <param name="module">Receives the module.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int CreateShaderModule(nint device, ReadOnlySpan<byte> info, out ulong module) => CreateShaderModule(device, info, 0, out module);

    /// <summary>Native <c>vkDestroyShaderModule</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="module">The module.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void DestroyShaderModule(nint device, ulong module) => DestroyShaderModule(device, module, 0);

    /// <summary>Native <c>vkCreateDescriptorSetLayout</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkDescriptorSetLayoutCreateInfo.</param>
    /// <param name="layout">Receives the layout.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int CreateDescriptorSetLayout(nint device, ReadOnlySpan<byte> info, out ulong layout) => CreateDescriptorSetLayout(device, info, 0, out layout);

    /// <summary>Native <c>vkDestroyDescriptorSetLayout</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="layout">The layout.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void DestroyDescriptorSetLayout(nint device, ulong layout) => DestroyDescriptorSetLayout(device, layout, 0);

    /// <summary>Native <c>vkCreatePipelineLayout</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkPipelineLayoutCreateInfo.</param>
    /// <param name="layout">Receives the layout.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int CreatePipelineLayout(nint device, ReadOnlySpan<byte> info, out ulong layout) => CreatePipelineLayout(device, info, 0, out layout);

    /// <summary>Native <c>vkDestroyPipelineLayout</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="layout">The layout.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void DestroyPipelineLayout(nint device, ulong layout) => DestroyPipelineLayout(device, layout, 0);

    /// <summary>Native <c>vkCreateDescriptorPool</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkDescriptorPoolCreateInfo.</param>
    /// <param name="pool">Receives the pool.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int CreateDescriptorPool(nint device, ReadOnlySpan<byte> info, out ulong pool) => CreateDescriptorPool(device, info, 0, out pool);

    /// <summary>Native <c>vkDestroyDescriptorPool</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="pool">The pool.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void DestroyDescriptorPool(nint device, ulong pool) => DestroyDescriptorPool(device, pool, 0);

    /// <summary>Native <c>vkFreeDescriptorSets</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="pool">The pool.</param>
    /// <param name="sets">The sets.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int FreeDescriptorSets(nint device, ulong pool, ReadOnlySpan<ulong> sets) => FreeDescriptorSets(device, pool, (uint)sets.Length, sets);

    /// <summary>Native <c>vkUpdateDescriptorSets</c>, for one write and no copies.</summary>
    /// <param name="device">The device.</param>
    /// <param name="write">The VkWriteDescriptorSet.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void UpdateDescriptorSets(nint device, ReadOnlySpan<byte> write) => UpdateDescriptorSets(device, 1, write, 0, default);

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

    /// <summary>Native <c>vkCreateCommandPool</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkCommandPoolCreateInfo.</param>
    /// <param name="pool">Receives the pool.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int CreateCommandPool(nint device, ReadOnlySpan<byte> info, out ulong pool) => CreateCommandPool(device, info, 0, out pool);

    /// <summary>Native <c>vkDestroyCommandPool</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="pool">The pool.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void DestroyCommandPool(nint device, ulong pool) => DestroyCommandPool(device, pool, 0);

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

    /// <summary>Native <c>vkDestroyFence</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="fence">The fence.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void DestroyFence(nint device, ulong fence) => DestroyFence(device, fence, 0);

    /// <summary>Native <c>vkCreateSemaphore</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkSemaphoreCreateInfo.</param>
    /// <param name="semaphore">Receives the semaphore.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int CreateSemaphore(nint device, ReadOnlySpan<byte> info, out ulong semaphore) => CreateSemaphore(device, info, 0, out semaphore);

    /// <summary>Native <c>vkDestroySemaphore</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="semaphore">The semaphore.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void DestroySemaphore(nint device, ulong semaphore) => DestroySemaphore(device, semaphore, 0);

    /// <summary>Native <c>vkCreateWin32SurfaceKHR</c>.</summary>
    /// <param name="instance">The instance.</param>
    /// <param name="info">The VkWin32SurfaceCreateInfoKHR.</param>
    /// <param name="surface">Receives the surface.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int CreateWin32Surface(nint instance, ReadOnlySpan<byte> info, out ulong surface) => CreateWin32Surface(instance, info, 0, out surface);

    /// <summary>Native <c>vkCreateXlibSurfaceKHR</c>.</summary>
    /// <param name="instance">The instance.</param>
    /// <param name="info">The VkXlibSurfaceCreateInfoKHR.</param>
    /// <param name="surface">Receives the surface.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int CreateXlibSurface(nint instance, ReadOnlySpan<byte> info, out ulong surface) => CreateXlibSurface(instance, info, 0, out surface);

    /// <summary>Native <c>vkDestroySurfaceKHR</c>.</summary>
    /// <param name="instance">The instance.</param>
    /// <param name="surface">The surface.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void DestroySurface(nint instance, ulong surface) => DestroySurface(instance, surface, 0);

    /// <summary>Native <c>vkCreateSwapchainKHR</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkSwapchainCreateInfoKHR.</param>
    /// <param name="swapchain">Receives the swapchain.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int CreateSwapchain(nint device, ReadOnlySpan<byte> info, out ulong swapchain) => CreateSwapchain(device, info, 0, out swapchain);

    /// <summary>Native <c>vkDestroySwapchainKHR</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="swapchain">The swapchain.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void DestroySwapchain(nint device, ulong swapchain) => DestroySwapchain(device, swapchain, 0);

    /// <summary>Gets the bytes a driver mapped at an address.</summary>
    /// <param name="address">The address <c>vkMapMemory</c> gave.</param>
    /// <param name="length">The number of bytes mapped.</param>
    /// <returns>The bytes, valid until the memory is unmapped.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static Span<byte> MappedBytes(nint address, int length) =>
        MemoryMarshal.CreateSpan(ref Unsafe.AddByteOffset(ref Unsafe.NullRef<byte>(), address), length);
}
