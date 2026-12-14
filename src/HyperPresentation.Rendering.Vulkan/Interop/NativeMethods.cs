// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using HyperPresentation.Core.Platform;

namespace HyperPresentation.Rendering.Vulkan.Interop;

/// <summary>
/// Entry points of the Vulkan loader, which exports every core function. The loader has a different file name on each system, so
/// it is loaded by name once and each function is called through its exported address.
/// </summary>
internal static unsafe class NativeMethods
{
    /// <summary>The names the Vulkan loader goes by on Windows, Linux and macOS, most specific first.</summary>
    private static readonly string[] LoaderNames = ["vulkan-1.dll", "libvulkan.so.1", "libvulkan.so", "libvulkan.1.dylib", "libMoltenVK.dylib"];

    /// <summary>The loader's handle, or 0 when no loader is installed.</summary>
    private static readonly nint Loader = Load(LoaderNames);

    /// <summary>The address of <c>vkCreateInstance</c>.</summary>
    private static readonly nint CreateInstanceAddress = Export("vkCreateInstance");

    /// <summary>The address of <c>vkDestroyInstance</c>.</summary>
    private static readonly nint DestroyInstanceAddress = Export("vkDestroyInstance");

    /// <summary>The address of <c>vkEnumeratePhysicalDevices</c>.</summary>
    private static readonly nint EnumeratePhysicalDevicesAddress = Export("vkEnumeratePhysicalDevices");

    /// <summary>The address of <c>vkGetPhysicalDeviceProperties</c>.</summary>
    private static readonly nint GetPhysicalDevicePropertiesAddress = Export("vkGetPhysicalDeviceProperties");

    /// <summary>The address of <c>vkGetPhysicalDeviceQueueFamilyProperties</c>.</summary>
    private static readonly nint GetPhysicalDeviceQueueFamilyPropertiesAddress = Export("vkGetPhysicalDeviceQueueFamilyProperties");

    /// <summary>The address of <c>vkEnumerateDeviceExtensionProperties</c>.</summary>
    private static readonly nint EnumerateDeviceExtensionPropertiesAddress = Export("vkEnumerateDeviceExtensionProperties");

    /// <summary>The address of <c>vkCreateDevice</c>.</summary>
    private static readonly nint CreateDeviceAddress = Export("vkCreateDevice");

    /// <summary>The address of <c>vkDestroyDevice</c>.</summary>
    private static readonly nint DestroyDeviceAddress = Export("vkDestroyDevice");

    /// <summary>The address of <c>vkGetDeviceQueue</c>.</summary>
    private static readonly nint GetDeviceQueueAddress = Export("vkGetDeviceQueue");

    /// <summary>The address of <c>vkDeviceWaitIdle</c>.</summary>
    private static readonly nint DeviceWaitIdleAddress = Export("vkDeviceWaitIdle");

    /// <summary>The address of <c>vkGetPhysicalDeviceMemoryProperties</c>.</summary>
    private static readonly nint GetPhysicalDeviceMemoryPropertiesAddress = Export("vkGetPhysicalDeviceMemoryProperties");

    /// <summary>The address of <c>vkAllocateMemory</c>.</summary>
    private static readonly nint AllocateMemoryAddress = Export("vkAllocateMemory");

    /// <summary>The address of <c>vkFreeMemory</c>.</summary>
    private static readonly nint FreeMemoryAddress = Export("vkFreeMemory");

    /// <summary>The address of <c>vkMapMemory</c>.</summary>
    private static readonly nint MapMemoryAddress = Export("vkMapMemory");

    /// <summary>The address of <c>vkUnmapMemory</c>.</summary>
    private static readonly nint UnmapMemoryAddress = Export("vkUnmapMemory");

    /// <summary>The address of <c>vkCreateBuffer</c>.</summary>
    private static readonly nint CreateBufferAddress = Export("vkCreateBuffer");

    /// <summary>The address of <c>vkDestroyBuffer</c>.</summary>
    private static readonly nint DestroyBufferAddress = Export("vkDestroyBuffer");

    /// <summary>The address of <c>vkGetBufferMemoryRequirements</c>.</summary>
    private static readonly nint GetBufferMemoryRequirementsAddress = Export("vkGetBufferMemoryRequirements");

    /// <summary>The address of <c>vkBindBufferMemory</c>.</summary>
    private static readonly nint BindBufferMemoryAddress = Export("vkBindBufferMemory");

    /// <summary>The address of <c>vkCreateImage</c>.</summary>
    private static readonly nint CreateImageAddress = Export("vkCreateImage");

    /// <summary>The address of <c>vkDestroyImage</c>.</summary>
    private static readonly nint DestroyImageAddress = Export("vkDestroyImage");

    /// <summary>The address of <c>vkGetImageMemoryRequirements</c>.</summary>
    private static readonly nint GetImageMemoryRequirementsAddress = Export("vkGetImageMemoryRequirements");

    /// <summary>The address of <c>vkBindImageMemory</c>.</summary>
    private static readonly nint BindImageMemoryAddress = Export("vkBindImageMemory");

    /// <summary>The address of <c>vkCreateImageView</c>.</summary>
    private static readonly nint CreateImageViewAddress = Export("vkCreateImageView");

    /// <summary>The address of <c>vkDestroyImageView</c>.</summary>
    private static readonly nint DestroyImageViewAddress = Export("vkDestroyImageView");

    /// <summary>The address of <c>vkCreateSampler</c>.</summary>
    private static readonly nint CreateSamplerAddress = Export("vkCreateSampler");

    /// <summary>The address of <c>vkDestroySampler</c>.</summary>
    private static readonly nint DestroySamplerAddress = Export("vkDestroySampler");

    /// <summary>The address of <c>vkCreateRenderPass</c>.</summary>
    private static readonly nint CreateRenderPassAddress = Export("vkCreateRenderPass");

    /// <summary>The address of <c>vkDestroyRenderPass</c>.</summary>
    private static readonly nint DestroyRenderPassAddress = Export("vkDestroyRenderPass");

    /// <summary>The address of <c>vkCreateFramebuffer</c>.</summary>
    private static readonly nint CreateFramebufferAddress = Export("vkCreateFramebuffer");

    /// <summary>The address of <c>vkDestroyFramebuffer</c>.</summary>
    private static readonly nint DestroyFramebufferAddress = Export("vkDestroyFramebuffer");

    /// <summary>The address of <c>vkCreateShaderModule</c>.</summary>
    private static readonly nint CreateShaderModuleAddress = Export("vkCreateShaderModule");

    /// <summary>The address of <c>vkDestroyShaderModule</c>.</summary>
    private static readonly nint DestroyShaderModuleAddress = Export("vkDestroyShaderModule");

    /// <summary>The address of <c>vkCreateDescriptorSetLayout</c>.</summary>
    private static readonly nint CreateDescriptorSetLayoutAddress = Export("vkCreateDescriptorSetLayout");

    /// <summary>The address of <c>vkDestroyDescriptorSetLayout</c>.</summary>
    private static readonly nint DestroyDescriptorSetLayoutAddress = Export("vkDestroyDescriptorSetLayout");

    /// <summary>The address of <c>vkCreatePipelineLayout</c>.</summary>
    private static readonly nint CreatePipelineLayoutAddress = Export("vkCreatePipelineLayout");

    /// <summary>The address of <c>vkDestroyPipelineLayout</c>.</summary>
    private static readonly nint DestroyPipelineLayoutAddress = Export("vkDestroyPipelineLayout");

    /// <summary>The address of <c>vkCreateDescriptorPool</c>.</summary>
    private static readonly nint CreateDescriptorPoolAddress = Export("vkCreateDescriptorPool");

    /// <summary>The address of <c>vkDestroyDescriptorPool</c>.</summary>
    private static readonly nint DestroyDescriptorPoolAddress = Export("vkDestroyDescriptorPool");

    /// <summary>The address of <c>vkAllocateDescriptorSets</c>.</summary>
    private static readonly nint AllocateDescriptorSetsAddress = Export("vkAllocateDescriptorSets");

    /// <summary>The address of <c>vkFreeDescriptorSets</c>.</summary>
    private static readonly nint FreeDescriptorSetsAddress = Export("vkFreeDescriptorSets");

    /// <summary>The address of <c>vkUpdateDescriptorSets</c>.</summary>
    private static readonly nint UpdateDescriptorSetsAddress = Export("vkUpdateDescriptorSets");

    /// <summary>The address of <c>vkCreateGraphicsPipelines</c>.</summary>
    private static readonly nint CreateGraphicsPipelinesAddress = Export("vkCreateGraphicsPipelines");

    /// <summary>The address of <c>vkDestroyPipeline</c>.</summary>
    private static readonly nint DestroyPipelineAddress = Export("vkDestroyPipeline");

    /// <summary>The address of <c>vkCreateCommandPool</c>.</summary>
    private static readonly nint CreateCommandPoolAddress = Export("vkCreateCommandPool");

    /// <summary>The address of <c>vkDestroyCommandPool</c>.</summary>
    private static readonly nint DestroyCommandPoolAddress = Export("vkDestroyCommandPool");

    /// <summary>The address of <c>vkAllocateCommandBuffers</c>.</summary>
    private static readonly nint AllocateCommandBuffersAddress = Export("vkAllocateCommandBuffers");

    /// <summary>The address of <c>vkResetCommandPool</c>.</summary>
    private static readonly nint ResetCommandPoolAddress = Export("vkResetCommandPool");

    /// <summary>The address of <c>vkBeginCommandBuffer</c>.</summary>
    private static readonly nint BeginCommandBufferAddress = Export("vkBeginCommandBuffer");

    /// <summary>The address of <c>vkEndCommandBuffer</c>.</summary>
    private static readonly nint EndCommandBufferAddress = Export("vkEndCommandBuffer");

    /// <summary>The address of <c>vkCmdPipelineBarrier</c>.</summary>
    private static readonly nint CmdPipelineBarrierAddress = Export("vkCmdPipelineBarrier");

    /// <summary>The address of <c>vkCmdCopyBufferToImage</c>.</summary>
    private static readonly nint CmdCopyBufferToImageAddress = Export("vkCmdCopyBufferToImage");

    /// <summary>The address of <c>vkCmdCopyImageToBuffer</c>.</summary>
    private static readonly nint CmdCopyImageToBufferAddress = Export("vkCmdCopyImageToBuffer");

    /// <summary>The address of <c>vkCmdBeginRenderPass</c>.</summary>
    private static readonly nint CmdBeginRenderPassAddress = Export("vkCmdBeginRenderPass");

    /// <summary>The address of <c>vkCmdEndRenderPass</c>.</summary>
    private static readonly nint CmdEndRenderPassAddress = Export("vkCmdEndRenderPass");

    /// <summary>The address of <c>vkCmdBindPipeline</c>.</summary>
    private static readonly nint CmdBindPipelineAddress = Export("vkCmdBindPipeline");

    /// <summary>The address of <c>vkCmdBindDescriptorSets</c>.</summary>
    private static readonly nint CmdBindDescriptorSetsAddress = Export("vkCmdBindDescriptorSets");

    /// <summary>The address of <c>vkCmdPushConstants</c>.</summary>
    private static readonly nint CmdPushConstantsAddress = Export("vkCmdPushConstants");

    /// <summary>The address of <c>vkCmdSetViewport</c>.</summary>
    private static readonly nint CmdSetViewportAddress = Export("vkCmdSetViewport");

    /// <summary>The address of <c>vkCmdSetScissor</c>.</summary>
    private static readonly nint CmdSetScissorAddress = Export("vkCmdSetScissor");

    /// <summary>The address of <c>vkCmdDraw</c>.</summary>
    private static readonly nint CmdDrawAddress = Export("vkCmdDraw");

    /// <summary>The address of <c>vkCmdClearAttachments</c>.</summary>
    private static readonly nint CmdClearAttachmentsAddress = Export("vkCmdClearAttachments");

    /// <summary>The address of <c>vkQueueSubmit</c>.</summary>
    private static readonly nint QueueSubmitAddress = Export("vkQueueSubmit");

    /// <summary>The address of <c>vkCreateFence</c>.</summary>
    private static readonly nint CreateFenceAddress = Export("vkCreateFence");

    /// <summary>The address of <c>vkDestroyFence</c>.</summary>
    private static readonly nint DestroyFenceAddress = Export("vkDestroyFence");

    /// <summary>The address of <c>vkWaitForFences</c>.</summary>
    private static readonly nint WaitForFencesAddress = Export("vkWaitForFences");

    /// <summary>The address of <c>vkResetFences</c>.</summary>
    private static readonly nint ResetFencesAddress = Export("vkResetFences");

    /// <summary>The address of <c>vkCreateWin32SurfaceKHR</c>.</summary>
    private static readonly nint CreateWin32SurfaceAddress = Export("vkCreateWin32SurfaceKHR");

    /// <summary>The address of <c>vkCreateXlibSurfaceKHR</c>.</summary>
    private static readonly nint CreateXlibSurfaceAddress = Export("vkCreateXlibSurfaceKHR");

    /// <summary>The address of <c>vkDestroySurfaceKHR</c>.</summary>
    private static readonly nint DestroySurfaceAddress = Export("vkDestroySurfaceKHR");

    /// <summary>The address of <c>vkGetPhysicalDeviceSurfaceSupportKHR</c>.</summary>
    private static readonly nint GetSurfaceSupportAddress = Export("vkGetPhysicalDeviceSurfaceSupportKHR");

    /// <summary>The address of <c>vkGetPhysicalDeviceSurfaceCapabilitiesKHR</c>.</summary>
    private static readonly nint GetSurfaceCapabilitiesAddress = Export("vkGetPhysicalDeviceSurfaceCapabilitiesKHR");

    /// <summary>The address of <c>vkGetPhysicalDeviceSurfaceFormatsKHR</c>.</summary>
    private static readonly nint GetSurfaceFormatsAddress = Export("vkGetPhysicalDeviceSurfaceFormatsKHR");

    /// <summary>The address of <c>vkCreateSwapchainKHR</c>.</summary>
    private static readonly nint CreateSwapchainAddress = Export("vkCreateSwapchainKHR");

    /// <summary>The address of <c>vkDestroySwapchainKHR</c>.</summary>
    private static readonly nint DestroySwapchainAddress = Export("vkDestroySwapchainKHR");

    /// <summary>The address of <c>vkGetSwapchainImagesKHR</c>.</summary>
    private static readonly nint GetSwapchainImagesAddress = Export("vkGetSwapchainImagesKHR");

    /// <summary>The address of <c>vkAcquireNextImageKHR</c>.</summary>
    private static readonly nint AcquireNextImageAddress = Export("vkAcquireNextImageKHR");

    /// <summary>The address of <c>vkQueuePresentKHR</c>.</summary>
    private static readonly nint QueuePresentAddress = Export("vkQueuePresentKHR");

    /// <summary>The address of <c>vkCmdBlitImage</c>.</summary>
    private static readonly nint CmdBlitImageAddress = Export("vkCmdBlitImage");

    /// <summary>The address of <c>vkCmdCopyImage</c>.</summary>
    private static readonly nint CmdCopyImageAddress = Export("vkCmdCopyImage");

    /// <summary>The address of <c>vkGetImageSubresourceLayout</c>.</summary>
    private static readonly nint GetImageSubresourceLayoutAddress = Export("vkGetImageSubresourceLayout");

    /// <summary>The address of <c>vkGetDeviceProcAddr</c>.</summary>
    private static readonly nint GetDeviceProcAddrAddress = Export("vkGetDeviceProcAddr");

    /// <summary>
    /// Gets native <c>vkCmdPipelineBarrier</c>, called with the command buffer, the source and destination stage masks, the
    /// dependency flags, then the count and array of memory, buffer and image barriers.
    /// </summary>
    internal static delegate* unmanaged<ulong, uint, uint, uint, uint, byte*, uint, byte*, uint, byte*, void> CmdPipelineBarrier
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => (delegate* unmanaged<ulong, uint, uint, uint, uint, byte*, uint, byte*, uint, byte*, void>)Function(CmdPipelineBarrierAddress);
    }

    /// <summary>
    /// Gets native <c>vkCmdBindDescriptorSets</c>, called with the command buffer, the bind point, the pipeline layout, the first
    /// set number, the count and array of sets, then the count and array of dynamic offsets.
    /// </summary>
    internal static delegate* unmanaged<ulong, uint, ulong, uint, uint, ulong*, uint, uint*, void> CmdBindDescriptorSets
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => (delegate* unmanaged<ulong, uint, ulong, uint, uint, ulong*, uint, uint*, void>)Function(CmdBindDescriptorSetsAddress);
    }

    /// <summary>
    /// Gets native <c>vkCmdBlitImage</c>, called with the command buffer, the source image and its layout, the destination image
    /// and its layout, the count and array of VkImageBlit regions, then the filter used when the sizes differ.
    /// </summary>
    internal static delegate* unmanaged<ulong, ulong, uint, ulong, uint, uint, byte*, uint, void> CmdBlitImage
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => (delegate* unmanaged<ulong, ulong, uint, ulong, uint, uint, byte*, uint, void>)Function(CmdBlitImageAddress);
    }

    /// <summary>Native <c>vkCreateInstance</c>.</summary>
    /// <param name="createInfo">The creation info.</param>
    /// <param name="allocator">The allocation callbacks, or null.</param>
    /// <param name="instance">Receives the instance.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int CreateInstance(VkInstanceCreateInfo* createInfo, void* allocator, ulong* instance) =>
        ((delegate* unmanaged<VkInstanceCreateInfo*, void*, ulong*, int>)Function(CreateInstanceAddress))(createInfo, allocator, instance);

    /// <summary>Native <c>vkDestroyInstance</c>.</summary>
    /// <param name="instance">The instance.</param>
    /// <param name="allocator">The allocation callbacks, or null.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void DestroyInstance(ulong instance, void* allocator) =>
        ((delegate* unmanaged<ulong, void*, void>)Function(DestroyInstanceAddress))(instance, allocator);

    /// <summary>Native <c>vkEnumeratePhysicalDevices</c>.</summary>
    /// <param name="instance">The instance.</param>
    /// <param name="count">The capacity of <paramref name="devices"/>, replaced by the number found.</param>
    /// <param name="devices">Receives the physical devices.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int EnumeratePhysicalDevices(ulong instance, uint* count, ulong* devices) =>
        ((delegate* unmanaged<ulong, uint*, ulong*, int>)Function(EnumeratePhysicalDevicesAddress))(instance, count, devices);

    /// <summary>Native <c>vkGetPhysicalDeviceProperties</c>.</summary>
    /// <param name="physicalDevice">The GPU.</param>
    /// <param name="properties">Receives the VkPhysicalDeviceProperties.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void GetPhysicalDeviceProperties(ulong physicalDevice, byte* properties) =>
        ((delegate* unmanaged<ulong, byte*, void>)Function(GetPhysicalDevicePropertiesAddress))(physicalDevice, properties);

    /// <summary>Native <c>vkGetPhysicalDeviceQueueFamilyProperties</c>.</summary>
    /// <param name="physicalDevice">The GPU.</param>
    /// <param name="count">The capacity of <paramref name="properties"/>, replaced by the number found.</param>
    /// <param name="properties">Receives the VkQueueFamilyProperties.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void GetPhysicalDeviceQueueFamilyProperties(ulong physicalDevice, uint* count, byte* properties) =>
        ((delegate* unmanaged<ulong, uint*, byte*, void>)Function(GetPhysicalDeviceQueueFamilyPropertiesAddress))(physicalDevice, count, properties);

    /// <summary>Native <c>vkEnumerateDeviceExtensionProperties</c>.</summary>
    /// <param name="physicalDevice">The GPU.</param>
    /// <param name="layerName">The layer, or null for the driver's own extensions.</param>
    /// <param name="count">The capacity of <paramref name="properties"/>, replaced by the number found.</param>
    /// <param name="properties">Receives the VkExtensionProperties.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int EnumerateDeviceExtensionProperties(ulong physicalDevice, byte* layerName, uint* count, byte* properties) =>
        ((delegate* unmanaged<ulong, byte*, uint*, byte*, int>)Function(EnumerateDeviceExtensionPropertiesAddress))(physicalDevice, layerName, count, properties);

    /// <summary>Native <c>vkCreateDevice</c>.</summary>
    /// <param name="physicalDevice">The GPU.</param>
    /// <param name="createInfo">The creation info.</param>
    /// <param name="allocator">The allocation callbacks, or null.</param>
    /// <param name="device">Receives the device.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int CreateDevice(ulong physicalDevice, VkDeviceCreateInfo* createInfo, void* allocator, ulong* device) =>
        ((delegate* unmanaged<ulong, VkDeviceCreateInfo*, void*, ulong*, int>)Function(CreateDeviceAddress))(physicalDevice, createInfo, allocator, device);

    /// <summary>Native <c>vkDestroyDevice</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="allocator">The allocation callbacks, or null.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void DestroyDevice(ulong device, void* allocator) =>
        ((delegate* unmanaged<ulong, void*, void>)Function(DestroyDeviceAddress))(device, allocator);

    /// <summary>Native <c>vkGetDeviceQueue</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="queueFamily">The queue family.</param>
    /// <param name="queueIndex">The queue in the family.</param>
    /// <param name="queue">Receives the queue.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void GetDeviceQueue(ulong device, uint queueFamily, uint queueIndex, ulong* queue) =>
        ((delegate* unmanaged<ulong, uint, uint, ulong*, void>)Function(GetDeviceQueueAddress))(device, queueFamily, queueIndex, queue);

    /// <summary>Native <c>vkDeviceWaitIdle</c>.</summary>
    /// <param name="device">The device.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int DeviceWaitIdle(ulong device) =>
        ((delegate* unmanaged<ulong, int>)Function(DeviceWaitIdleAddress))(device);

    /// <summary>Native <c>vkGetPhysicalDeviceMemoryProperties</c>.</summary>
    /// <param name="physicalDevice">The GPU.</param>
    /// <param name="properties">Receives the VkPhysicalDeviceMemoryProperties, 520 bytes.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void GetPhysicalDeviceMemoryProperties(ulong physicalDevice, byte* properties) =>
        ((delegate* unmanaged<ulong, byte*, void>)Function(GetPhysicalDeviceMemoryPropertiesAddress))(physicalDevice, properties);

    /// <summary>Native <c>vkAllocateMemory</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkMemoryAllocateInfo.</param>
    /// <param name="allocator">The allocation callbacks, or null.</param>
    /// <param name="memory">Receives the memory.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int AllocateMemory(ulong device, byte* info, void* allocator, ulong* memory) =>
        ((delegate* unmanaged<ulong, byte*, void*, ulong*, int>)Function(AllocateMemoryAddress))(device, info, allocator, memory);

    /// <summary>Native <c>vkFreeMemory</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="memory">The memory.</param>
    /// <param name="allocator">The allocation callbacks, or null.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void FreeMemory(ulong device, ulong memory, void* allocator) =>
        ((delegate* unmanaged<ulong, ulong, void*, void>)Function(FreeMemoryAddress))(device, memory, allocator);

    /// <summary>Native <c>vkMapMemory</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="memory">The memory.</param>
    /// <param name="offset">The offset.</param>
    /// <param name="size">The size.</param>
    /// <param name="flags">The flags, 0.</param>
    /// <param name="data">Receives the address.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int MapMemory(ulong device, ulong memory, ulong offset, ulong size, uint flags, void** data) =>
        ((delegate* unmanaged<ulong, ulong, ulong, ulong, uint, void**, int>)Function(MapMemoryAddress))(device, memory, offset, size, flags, data);

    /// <summary>Native <c>vkUnmapMemory</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="memory">The memory.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void UnmapMemory(ulong device, ulong memory) =>
        ((delegate* unmanaged<ulong, ulong, void>)Function(UnmapMemoryAddress))(device, memory);

    /// <summary>Native <c>vkCreateBuffer</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkBufferCreateInfo.</param>
    /// <param name="allocator">The allocation callbacks, or null.</param>
    /// <param name="buffer">Receives the buffer.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int CreateBuffer(ulong device, byte* info, void* allocator, ulong* buffer) =>
        ((delegate* unmanaged<ulong, byte*, void*, ulong*, int>)Function(CreateBufferAddress))(device, info, allocator, buffer);

    /// <summary>Native <c>vkDestroyBuffer</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="buffer">The buffer.</param>
    /// <param name="allocator">The allocation callbacks, or null.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void DestroyBuffer(ulong device, ulong buffer, void* allocator) =>
        ((delegate* unmanaged<ulong, ulong, void*, void>)Function(DestroyBufferAddress))(device, buffer, allocator);

    /// <summary>Native <c>vkGetBufferMemoryRequirements</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="buffer">The buffer.</param>
    /// <param name="requirements">Receives the VkMemoryRequirements, 24 bytes.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void GetBufferMemoryRequirements(ulong device, ulong buffer, byte* requirements) =>
        ((delegate* unmanaged<ulong, ulong, byte*, void>)Function(GetBufferMemoryRequirementsAddress))(device, buffer, requirements);

    /// <summary>Native <c>vkBindBufferMemory</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="buffer">The buffer.</param>
    /// <param name="memory">The memory.</param>
    /// <param name="offset">The offset.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int BindBufferMemory(ulong device, ulong buffer, ulong memory, ulong offset) =>
        ((delegate* unmanaged<ulong, ulong, ulong, ulong, int>)Function(BindBufferMemoryAddress))(device, buffer, memory, offset);

    /// <summary>Native <c>vkCreateImage</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkImageCreateInfo.</param>
    /// <param name="allocator">The allocation callbacks, or null.</param>
    /// <param name="image">Receives the image.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int CreateImage(ulong device, byte* info, void* allocator, ulong* image) =>
        ((delegate* unmanaged<ulong, byte*, void*, ulong*, int>)Function(CreateImageAddress))(device, info, allocator, image);

    /// <summary>Native <c>vkDestroyImage</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="image">The image.</param>
    /// <param name="allocator">The allocation callbacks, or null.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void DestroyImage(ulong device, ulong image, void* allocator) =>
        ((delegate* unmanaged<ulong, ulong, void*, void>)Function(DestroyImageAddress))(device, image, allocator);

    /// <summary>Native <c>vkGetImageMemoryRequirements</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="image">The image.</param>
    /// <param name="requirements">Receives the VkMemoryRequirements, 24 bytes.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void GetImageMemoryRequirements(ulong device, ulong image, byte* requirements) =>
        ((delegate* unmanaged<ulong, ulong, byte*, void>)Function(GetImageMemoryRequirementsAddress))(device, image, requirements);

    /// <summary>Native <c>vkBindImageMemory</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="image">The image.</param>
    /// <param name="memory">The memory.</param>
    /// <param name="offset">The offset.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int BindImageMemory(ulong device, ulong image, ulong memory, ulong offset) =>
        ((delegate* unmanaged<ulong, ulong, ulong, ulong, int>)Function(BindImageMemoryAddress))(device, image, memory, offset);

    /// <summary>Native <c>vkCreateImageView</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkImageViewCreateInfo.</param>
    /// <param name="allocator">The allocation callbacks, or null.</param>
    /// <param name="view">Receives the view.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int CreateImageView(ulong device, byte* info, void* allocator, ulong* view) =>
        ((delegate* unmanaged<ulong, byte*, void*, ulong*, int>)Function(CreateImageViewAddress))(device, info, allocator, view);

    /// <summary>Native <c>vkDestroyImageView</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="view">The view.</param>
    /// <param name="allocator">The allocation callbacks, or null.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void DestroyImageView(ulong device, ulong view, void* allocator) =>
        ((delegate* unmanaged<ulong, ulong, void*, void>)Function(DestroyImageViewAddress))(device, view, allocator);

    /// <summary>Native <c>vkCreateSampler</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkSamplerCreateInfo.</param>
    /// <param name="allocator">The allocation callbacks, or null.</param>
    /// <param name="sampler">Receives the sampler.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int CreateSampler(ulong device, byte* info, void* allocator, ulong* sampler) =>
        ((delegate* unmanaged<ulong, byte*, void*, ulong*, int>)Function(CreateSamplerAddress))(device, info, allocator, sampler);

    /// <summary>Native <c>vkDestroySampler</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="sampler">The sampler.</param>
    /// <param name="allocator">The allocation callbacks, or null.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void DestroySampler(ulong device, ulong sampler, void* allocator) =>
        ((delegate* unmanaged<ulong, ulong, void*, void>)Function(DestroySamplerAddress))(device, sampler, allocator);

    /// <summary>Native <c>vkCreateRenderPass</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkRenderPassCreateInfo.</param>
    /// <param name="allocator">The allocation callbacks, or null.</param>
    /// <param name="renderPass">Receives the render pass.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int CreateRenderPass(ulong device, byte* info, void* allocator, ulong* renderPass) =>
        ((delegate* unmanaged<ulong, byte*, void*, ulong*, int>)Function(CreateRenderPassAddress))(device, info, allocator, renderPass);

    /// <summary>Native <c>vkDestroyRenderPass</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="renderPass">The render pass.</param>
    /// <param name="allocator">The allocation callbacks, or null.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void DestroyRenderPass(ulong device, ulong renderPass, void* allocator) =>
        ((delegate* unmanaged<ulong, ulong, void*, void>)Function(DestroyRenderPassAddress))(device, renderPass, allocator);

    /// <summary>Native <c>vkCreateFramebuffer</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkFramebufferCreateInfo.</param>
    /// <param name="allocator">The allocation callbacks, or null.</param>
    /// <param name="framebuffer">Receives the framebuffer.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int CreateFramebuffer(ulong device, byte* info, void* allocator, ulong* framebuffer) =>
        ((delegate* unmanaged<ulong, byte*, void*, ulong*, int>)Function(CreateFramebufferAddress))(device, info, allocator, framebuffer);

    /// <summary>Native <c>vkDestroyFramebuffer</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="framebuffer">The framebuffer.</param>
    /// <param name="allocator">The allocation callbacks, or null.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void DestroyFramebuffer(ulong device, ulong framebuffer, void* allocator) =>
        ((delegate* unmanaged<ulong, ulong, void*, void>)Function(DestroyFramebufferAddress))(device, framebuffer, allocator);

    /// <summary>Native <c>vkCreateShaderModule</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkShaderModuleCreateInfo.</param>
    /// <param name="allocator">The allocation callbacks, or null.</param>
    /// <param name="module">Receives the module.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int CreateShaderModule(ulong device, byte* info, void* allocator, ulong* module) =>
        ((delegate* unmanaged<ulong, byte*, void*, ulong*, int>)Function(CreateShaderModuleAddress))(device, info, allocator, module);

    /// <summary>Native <c>vkDestroyShaderModule</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="module">The module.</param>
    /// <param name="allocator">The allocation callbacks, or null.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void DestroyShaderModule(ulong device, ulong module, void* allocator) =>
        ((delegate* unmanaged<ulong, ulong, void*, void>)Function(DestroyShaderModuleAddress))(device, module, allocator);

    /// <summary>Native <c>vkCreateDescriptorSetLayout</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkDescriptorSetLayoutCreateInfo.</param>
    /// <param name="allocator">The allocation callbacks, or null.</param>
    /// <param name="layout">Receives the layout.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int CreateDescriptorSetLayout(ulong device, byte* info, void* allocator, ulong* layout) =>
        ((delegate* unmanaged<ulong, byte*, void*, ulong*, int>)Function(CreateDescriptorSetLayoutAddress))(device, info, allocator, layout);

    /// <summary>Native <c>vkDestroyDescriptorSetLayout</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="layout">The layout.</param>
    /// <param name="allocator">The allocation callbacks, or null.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void DestroyDescriptorSetLayout(ulong device, ulong layout, void* allocator) =>
        ((delegate* unmanaged<ulong, ulong, void*, void>)Function(DestroyDescriptorSetLayoutAddress))(device, layout, allocator);

    /// <summary>Native <c>vkCreatePipelineLayout</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkPipelineLayoutCreateInfo.</param>
    /// <param name="allocator">The allocation callbacks, or null.</param>
    /// <param name="layout">Receives the layout.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int CreatePipelineLayout(ulong device, byte* info, void* allocator, ulong* layout) =>
        ((delegate* unmanaged<ulong, byte*, void*, ulong*, int>)Function(CreatePipelineLayoutAddress))(device, info, allocator, layout);

    /// <summary>Native <c>vkDestroyPipelineLayout</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="layout">The layout.</param>
    /// <param name="allocator">The allocation callbacks, or null.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void DestroyPipelineLayout(ulong device, ulong layout, void* allocator) =>
        ((delegate* unmanaged<ulong, ulong, void*, void>)Function(DestroyPipelineLayoutAddress))(device, layout, allocator);

    /// <summary>Native <c>vkCreateDescriptorPool</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkDescriptorPoolCreateInfo.</param>
    /// <param name="allocator">The allocation callbacks, or null.</param>
    /// <param name="pool">Receives the pool.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int CreateDescriptorPool(ulong device, byte* info, void* allocator, ulong* pool) =>
        ((delegate* unmanaged<ulong, byte*, void*, ulong*, int>)Function(CreateDescriptorPoolAddress))(device, info, allocator, pool);

    /// <summary>Native <c>vkDestroyDescriptorPool</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="pool">The pool.</param>
    /// <param name="allocator">The allocation callbacks, or null.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void DestroyDescriptorPool(ulong device, ulong pool, void* allocator) =>
        ((delegate* unmanaged<ulong, ulong, void*, void>)Function(DestroyDescriptorPoolAddress))(device, pool, allocator);

    /// <summary>Native <c>vkAllocateDescriptorSets</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkDescriptorSetAllocateInfo.</param>
    /// <param name="sets">Receives the sets.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int AllocateDescriptorSets(ulong device, byte* info, ulong* sets) =>
        ((delegate* unmanaged<ulong, byte*, ulong*, int>)Function(AllocateDescriptorSetsAddress))(device, info, sets);

    /// <summary>Native <c>vkFreeDescriptorSets</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="pool">The pool.</param>
    /// <param name="count">The number of sets.</param>
    /// <param name="sets">The sets.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int FreeDescriptorSets(ulong device, ulong pool, uint count, ulong* sets) =>
        ((delegate* unmanaged<ulong, ulong, uint, ulong*, int>)Function(FreeDescriptorSetsAddress))(device, pool, count, sets);

    /// <summary>Native <c>vkUpdateDescriptorSets</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="writeCount">The number of writes.</param>
    /// <param name="writes">The VkWriteDescriptorSet array.</param>
    /// <param name="copyCount">The number of copies, 0.</param>
    /// <param name="copies">The copies, null.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void UpdateDescriptorSets(ulong device, uint writeCount, byte* writes, uint copyCount, byte* copies) =>
        ((delegate* unmanaged<ulong, uint, byte*, uint, byte*, void>)Function(UpdateDescriptorSetsAddress))(device, writeCount, writes, copyCount, copies);

    /// <summary>Native <c>vkCreateGraphicsPipelines</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="cache">The pipeline cache, or zero.</param>
    /// <param name="count">The number of pipelines.</param>
    /// <param name="infos">The VkGraphicsPipelineCreateInfo array.</param>
    /// <param name="allocator">The allocation callbacks, or null.</param>
    /// <param name="pipelines">Receives the pipelines.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int CreateGraphicsPipelines(ulong device, ulong cache, uint count, byte* infos, void* allocator, ulong* pipelines) =>
        ((delegate* unmanaged<ulong, ulong, uint, byte*, void*, ulong*, int>)Function(CreateGraphicsPipelinesAddress))(device, cache, count, infos, allocator, pipelines);

    /// <summary>Native <c>vkDestroyPipeline</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="pipeline">The pipeline.</param>
    /// <param name="allocator">The allocation callbacks, or null.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void DestroyPipeline(ulong device, ulong pipeline, void* allocator) =>
        ((delegate* unmanaged<ulong, ulong, void*, void>)Function(DestroyPipelineAddress))(device, pipeline, allocator);

    /// <summary>Native <c>vkCreateCommandPool</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkCommandPoolCreateInfo.</param>
    /// <param name="allocator">The allocation callbacks, or null.</param>
    /// <param name="pool">Receives the pool.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int CreateCommandPool(ulong device, byte* info, void* allocator, ulong* pool) =>
        ((delegate* unmanaged<ulong, byte*, void*, ulong*, int>)Function(CreateCommandPoolAddress))(device, info, allocator, pool);

    /// <summary>Native <c>vkDestroyCommandPool</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="pool">The pool.</param>
    /// <param name="allocator">The allocation callbacks, or null.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void DestroyCommandPool(ulong device, ulong pool, void* allocator) =>
        ((delegate* unmanaged<ulong, ulong, void*, void>)Function(DestroyCommandPoolAddress))(device, pool, allocator);

    /// <summary>Native <c>vkAllocateCommandBuffers</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkCommandBufferAllocateInfo.</param>
    /// <param name="buffers">Receives the command buffers.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int AllocateCommandBuffers(ulong device, byte* info, ulong* buffers) =>
        ((delegate* unmanaged<ulong, byte*, ulong*, int>)Function(AllocateCommandBuffersAddress))(device, info, buffers);

    /// <summary>Native <c>vkResetCommandPool</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="pool">The pool.</param>
    /// <param name="flags">The flags, 0.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int ResetCommandPool(ulong device, ulong pool, uint flags) =>
        ((delegate* unmanaged<ulong, ulong, uint, int>)Function(ResetCommandPoolAddress))(device, pool, flags);

    /// <summary>Native <c>vkBeginCommandBuffer</c>.</summary>
    /// <param name="commandBuffer">The command buffer.</param>
    /// <param name="info">The VkCommandBufferBeginInfo.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int BeginCommandBuffer(ulong commandBuffer, byte* info) =>
        ((delegate* unmanaged<ulong, byte*, int>)Function(BeginCommandBufferAddress))(commandBuffer, info);

    /// <summary>Native <c>vkEndCommandBuffer</c>.</summary>
    /// <param name="commandBuffer">The command buffer.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int EndCommandBuffer(ulong commandBuffer) =>
        ((delegate* unmanaged<ulong, int>)Function(EndCommandBufferAddress))(commandBuffer);

    /// <summary>Native <c>vkCmdCopyBufferToImage</c>.</summary>
    /// <param name="commandBuffer">The command buffer.</param>
    /// <param name="buffer">The source buffer.</param>
    /// <param name="image">The destination image.</param>
    /// <param name="imageLayout">The image layout.</param>
    /// <param name="regionCount">The number of regions.</param>
    /// <param name="regions">The VkBufferImageCopy array.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void CmdCopyBufferToImage(ulong commandBuffer, ulong buffer, ulong image, uint imageLayout, uint regionCount, byte* regions) =>
        ((delegate* unmanaged<ulong, ulong, ulong, uint, uint, byte*, void>)Function(CmdCopyBufferToImageAddress))(commandBuffer, buffer, image, imageLayout, regionCount, regions);

    /// <summary>Native <c>vkCmdCopyImageToBuffer</c>.</summary>
    /// <param name="commandBuffer">The command buffer.</param>
    /// <param name="image">The source image.</param>
    /// <param name="imageLayout">The image layout.</param>
    /// <param name="buffer">The destination buffer.</param>
    /// <param name="regionCount">The number of regions.</param>
    /// <param name="regions">The VkBufferImageCopy array.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void CmdCopyImageToBuffer(ulong commandBuffer, ulong image, uint imageLayout, ulong buffer, uint regionCount, byte* regions) =>
        ((delegate* unmanaged<ulong, ulong, uint, ulong, uint, byte*, void>)Function(CmdCopyImageToBufferAddress))(commandBuffer, image, imageLayout, buffer, regionCount, regions);

    /// <summary>Native <c>vkCmdBeginRenderPass</c>.</summary>
    /// <param name="commandBuffer">The command buffer.</param>
    /// <param name="info">The VkRenderPassBeginInfo.</param>
    /// <param name="contents">The subpass contents, 0 for inline.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void CmdBeginRenderPass(ulong commandBuffer, byte* info, uint contents) =>
        ((delegate* unmanaged<ulong, byte*, uint, void>)Function(CmdBeginRenderPassAddress))(commandBuffer, info, contents);

    /// <summary>Native <c>vkCmdEndRenderPass</c>.</summary>
    /// <param name="commandBuffer">The command buffer.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void CmdEndRenderPass(ulong commandBuffer) =>
        ((delegate* unmanaged<ulong, void>)Function(CmdEndRenderPassAddress))(commandBuffer);

    /// <summary>Native <c>vkCmdBindPipeline</c>.</summary>
    /// <param name="commandBuffer">The command buffer.</param>
    /// <param name="bindPoint">The bind point, 0 for graphics.</param>
    /// <param name="pipeline">The pipeline.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void CmdBindPipeline(ulong commandBuffer, uint bindPoint, ulong pipeline) =>
        ((delegate* unmanaged<ulong, uint, ulong, void>)Function(CmdBindPipelineAddress))(commandBuffer, bindPoint, pipeline);

    /// <summary>Native <c>vkCmdPushConstants</c>.</summary>
    /// <param name="commandBuffer">The command buffer.</param>
    /// <param name="layout">The pipeline layout.</param>
    /// <param name="stages">The stages that read the constants.</param>
    /// <param name="offset">The offset.</param>
    /// <param name="size">The size.</param>
    /// <param name="values">The values.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void CmdPushConstants(ulong commandBuffer, ulong layout, uint stages, uint offset, uint size, byte* values) =>
        ((delegate* unmanaged<ulong, ulong, uint, uint, uint, byte*, void>)Function(CmdPushConstantsAddress))(commandBuffer, layout, stages, offset, size, values);

    /// <summary>Native <c>vkCmdSetViewport</c>.</summary>
    /// <param name="commandBuffer">The command buffer.</param>
    /// <param name="first">The first viewport.</param>
    /// <param name="count">The number of viewports.</param>
    /// <param name="viewports">The VkViewport array.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void CmdSetViewport(ulong commandBuffer, uint first, uint count, byte* viewports) =>
        ((delegate* unmanaged<ulong, uint, uint, byte*, void>)Function(CmdSetViewportAddress))(commandBuffer, first, count, viewports);

    /// <summary>Native <c>vkCmdSetScissor</c>.</summary>
    /// <param name="commandBuffer">The command buffer.</param>
    /// <param name="first">The first scissor.</param>
    /// <param name="count">The number of scissors.</param>
    /// <param name="scissors">The VkRect2D array.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void CmdSetScissor(ulong commandBuffer, uint first, uint count, byte* scissors) =>
        ((delegate* unmanaged<ulong, uint, uint, byte*, void>)Function(CmdSetScissorAddress))(commandBuffer, first, count, scissors);

    /// <summary>Native <c>vkCmdDraw</c>.</summary>
    /// <param name="commandBuffer">The command buffer.</param>
    /// <param name="vertexCount">The vertex count.</param>
    /// <param name="instanceCount">The instance count.</param>
    /// <param name="firstVertex">The first vertex.</param>
    /// <param name="firstInstance">The first instance.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void CmdDraw(ulong commandBuffer, uint vertexCount, uint instanceCount, uint firstVertex, uint firstInstance) =>
        ((delegate* unmanaged<ulong, uint, uint, uint, uint, void>)Function(CmdDrawAddress))(commandBuffer, vertexCount, instanceCount, firstVertex, firstInstance);

    /// <summary>Native <c>vkCmdClearAttachments</c>.</summary>
    /// <param name="commandBuffer">The command buffer.</param>
    /// <param name="attachmentCount">The number of attachments.</param>
    /// <param name="attachments">The VkClearAttachment array.</param>
    /// <param name="rectCount">The number of rectangles.</param>
    /// <param name="rects">The VkClearRect array.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void CmdClearAttachments(ulong commandBuffer, uint attachmentCount, byte* attachments, uint rectCount, byte* rects) =>
        ((delegate* unmanaged<ulong, uint, byte*, uint, byte*, void>)Function(CmdClearAttachmentsAddress))(commandBuffer, attachmentCount, attachments, rectCount, rects);

    /// <summary>Native <c>vkQueueSubmit</c>.</summary>
    /// <param name="queue">The queue.</param>
    /// <param name="count">The number of submits.</param>
    /// <param name="submits">The VkSubmitInfo array.</param>
    /// <param name="fence">The fence signalled when the work finishes.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int QueueSubmit(ulong queue, uint count, byte* submits, ulong fence) =>
        ((delegate* unmanaged<ulong, uint, byte*, ulong, int>)Function(QueueSubmitAddress))(queue, count, submits, fence);

    /// <summary>Native <c>vkCreateFence</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkFenceCreateInfo.</param>
    /// <param name="allocator">The allocation callbacks, or null.</param>
    /// <param name="fence">Receives the fence.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int CreateFence(ulong device, byte* info, void* allocator, ulong* fence) =>
        ((delegate* unmanaged<ulong, byte*, void*, ulong*, int>)Function(CreateFenceAddress))(device, info, allocator, fence);

    /// <summary>Native <c>vkDestroyFence</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="fence">The fence.</param>
    /// <param name="allocator">The allocation callbacks, or null.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void DestroyFence(ulong device, ulong fence, void* allocator) =>
        ((delegate* unmanaged<ulong, ulong, void*, void>)Function(DestroyFenceAddress))(device, fence, allocator);

    /// <summary>Native <c>vkWaitForFences</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="count">The number of fences.</param>
    /// <param name="fences">The fences.</param>
    /// <param name="waitAll">1 to wait for all of them.</param>
    /// <param name="timeout">The timeout in nanoseconds.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int WaitForFences(ulong device, uint count, ulong* fences, uint waitAll, ulong timeout) =>
        ((delegate* unmanaged<ulong, uint, ulong*, uint, ulong, int>)Function(WaitForFencesAddress))(device, count, fences, waitAll, timeout);

    /// <summary>Native <c>vkResetFences</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="count">The number of fences.</param>
    /// <param name="fences">The fences.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int ResetFences(ulong device, uint count, ulong* fences) =>
        ((delegate* unmanaged<ulong, uint, ulong*, int>)Function(ResetFencesAddress))(device, count, fences);

    /// <summary>Native <c>vkCreateWin32SurfaceKHR</c>.</summary>
    /// <param name="instance">The instance.</param>
    /// <param name="info">The VkWin32SurfaceCreateInfoKHR.</param>
    /// <param name="allocator">The allocation callbacks, or null.</param>
    /// <param name="surface">Receives the surface.</param>
    /// <returns>The result.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int CreateWin32Surface(ulong instance, byte* info, void* allocator, ulong* surface) =>
        ((delegate* unmanaged<ulong, byte*, void*, ulong*, int>)Function(CreateWin32SurfaceAddress))(instance, info, allocator, surface);

    /// <summary>Native <c>vkCreateXlibSurfaceKHR</c>.</summary>
    /// <param name="instance">The instance.</param>
    /// <param name="info">The VkXlibSurfaceCreateInfoKHR.</param>
    /// <param name="allocator">The allocation callbacks, or null.</param>
    /// <param name="surface">Receives the surface.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int CreateXlibSurface(ulong instance, byte* info, void* allocator, ulong* surface) =>
        ((delegate* unmanaged<ulong, byte*, void*, ulong*, int>)Function(CreateXlibSurfaceAddress))(instance, info, allocator, surface);

    /// <summary>Native <c>vkDestroySurfaceKHR</c>.</summary>
    /// <param name="instance">The instance.</param>
    /// <param name="surface">The surface.</param>
    /// <param name="allocator">The allocation callbacks, or null.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void DestroySurface(ulong instance, ulong surface, void* allocator) =>
        ((delegate* unmanaged<ulong, ulong, void*, void>)Function(DestroySurfaceAddress))(instance, surface, allocator);

    /// <summary>Native <c>vkGetPhysicalDeviceSurfaceSupportKHR</c>.</summary>
    /// <param name="physicalDevice">The GPU.</param>
    /// <param name="queueFamily">The queue family.</param>
    /// <param name="surface">The surface.</param>
    /// <param name="supported">Receives nonzero when the queue family can present to the surface.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int GetSurfaceSupport(ulong physicalDevice, uint queueFamily, ulong surface, uint* supported) =>
        ((delegate* unmanaged<ulong, uint, ulong, uint*, int>)Function(GetSurfaceSupportAddress))(physicalDevice, queueFamily, surface, supported);

    /// <summary>Native <c>vkGetPhysicalDeviceSurfaceCapabilitiesKHR</c>.</summary>
    /// <param name="physicalDevice">The GPU.</param>
    /// <param name="surface">The surface.</param>
    /// <param name="capabilities">Receives the VkSurfaceCapabilitiesKHR, 52 bytes.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int GetSurfaceCapabilities(ulong physicalDevice, ulong surface, byte* capabilities) =>
        ((delegate* unmanaged<ulong, ulong, byte*, int>)Function(GetSurfaceCapabilitiesAddress))(physicalDevice, surface, capabilities);

    /// <summary>Native <c>vkGetPhysicalDeviceSurfaceFormatsKHR</c>.</summary>
    /// <param name="physicalDevice">The GPU.</param>
    /// <param name="surface">The surface.</param>
    /// <param name="count">The room in formats on entry and the number written on return.</param>
    /// <param name="formats">Receives VkSurfaceFormatKHR values, 8 bytes each.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int GetSurfaceFormats(ulong physicalDevice, ulong surface, uint* count, byte* formats) =>
        ((delegate* unmanaged<ulong, ulong, uint*, byte*, int>)Function(GetSurfaceFormatsAddress))(physicalDevice, surface, count, formats);

    /// <summary>Native <c>vkCreateSwapchainKHR</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="info">The VkSwapchainCreateInfoKHR.</param>
    /// <param name="allocator">The allocation callbacks, or null.</param>
    /// <param name="swapchain">Receives the swapchain.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int CreateSwapchain(ulong device, byte* info, void* allocator, ulong* swapchain) =>
        ((delegate* unmanaged<ulong, byte*, void*, ulong*, int>)Function(CreateSwapchainAddress))(device, info, allocator, swapchain);

    /// <summary>Native <c>vkDestroySwapchainKHR</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="swapchain">The swapchain.</param>
    /// <param name="allocator">The allocation callbacks, or null.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void DestroySwapchain(ulong device, ulong swapchain, void* allocator) =>
        ((delegate* unmanaged<ulong, ulong, void*, void>)Function(DestroySwapchainAddress))(device, swapchain, allocator);

    /// <summary>Native <c>vkGetSwapchainImagesKHR</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="swapchain">The swapchain.</param>
    /// <param name="count">The room in images on entry and the number written on return.</param>
    /// <param name="images">Receives the image handles.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int GetSwapchainImages(ulong device, ulong swapchain, uint* count, ulong* images) =>
        ((delegate* unmanaged<ulong, ulong, uint*, ulong*, int>)Function(GetSwapchainImagesAddress))(device, swapchain, count, images);

    /// <summary>Native <c>vkAcquireNextImageKHR</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="swapchain">The swapchain.</param>
    /// <param name="timeout">The longest wait in nanoseconds.</param>
    /// <param name="semaphore">A semaphore to signal, or 0.</param>
    /// <param name="fence">A fence to signal, or 0.</param>
    /// <param name="index">Receives the index of the image.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int AcquireNextImage(ulong device, ulong swapchain, ulong timeout, ulong semaphore, ulong fence, uint* index) =>
        ((delegate* unmanaged<ulong, ulong, ulong, ulong, ulong, uint*, int>)Function(AcquireNextImageAddress))(device, swapchain, timeout, semaphore, fence, index);

    /// <summary>Native <c>vkQueuePresentKHR</c>.</summary>
    /// <param name="queue">The queue.</param>
    /// <param name="info">The VkPresentInfoKHR.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int QueuePresent(ulong queue, byte* info) =>
        ((delegate* unmanaged<ulong, byte*, int>)Function(QueuePresentAddress))(queue, info);

    /// <summary>Native <c>vkCmdCopyImage</c>.</summary>
    /// <param name="commandBuffer">The command buffer.</param>
    /// <param name="source">The source image.</param>
    /// <param name="sourceLayout">The layout of the source image.</param>
    /// <param name="destination">The destination image.</param>
    /// <param name="destinationLayout">The layout of the destination image.</param>
    /// <param name="regionCount">The number of regions.</param>
    /// <param name="regions">The VkImageCopy regions.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void CmdCopyImage(ulong commandBuffer, ulong source, uint sourceLayout, ulong destination, uint destinationLayout, uint regionCount, byte* regions) =>
        ((delegate* unmanaged<ulong, ulong, uint, ulong, uint, uint, byte*, void>)Function(CmdCopyImageAddress))(
            commandBuffer,
            source,
            sourceLayout,
            destination,
            destinationLayout,
            regionCount,
            regions);

    /// <summary>Native <c>vkGetImageSubresourceLayout</c>.</summary>
    /// <param name="device">The device.</param>
    /// <param name="image">The image, made with linear tiling.</param>
    /// <param name="subresource">The VkImageSubresource.</param>
    /// <param name="layout">Receives the VkSubresourceLayout, 40 bytes.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void GetImageSubresourceLayout(ulong device, ulong image, byte* subresource, byte* layout) =>
        ((delegate* unmanaged<ulong, ulong, byte*, byte*, void>)Function(GetImageSubresourceLayoutAddress))(device, image, subresource, layout);

    /// <summary>Native <c>vkGetDeviceProcAddr</c>, for the functions of device extensions the loader does not export by name.</summary>
    /// <param name="device">The device.</param>
    /// <param name="name">The UTF-8 function name, ending in a zero byte.</param>
    /// <returns>The function, or 0 when the device does not have it.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static nint GetDeviceProcAddr(ulong device, byte* name) =>
        ((delegate* unmanaged<ulong, byte*, nint>)Function(GetDeviceProcAddrAddress))(device, name);

    /// <summary>Gives a function to call, failing as an import of a missing library or function would.</summary>
    /// <param name="address">The function's exported address, or 0.</param>
    /// <param name="loader">The loader's handle, or 0 when no loader is installed.</param>
    /// <returns>The address.</returns>
    /// <exception cref="DllNotFoundException">No Vulkan loader is installed.</exception>
    /// <exception cref="EntryPointNotFoundException">The loader does not export the function.</exception>
    internal static nint Require(nint address, nint loader) => address switch
    {
        0 when loader == 0 => throw new DllNotFoundException("No Vulkan loader is installed."),
        0 => throw new EntryPointNotFoundException("The Vulkan loader does not export this function."),
        _ => address,
    };

    /// <summary>Loads the first of the loader's names that can be.</summary>
    /// <param name="names">The names, most specific first.</param>
    /// <returns>The handle, or 0 when none loads.</returns>
    private static nint Load(string[] names)
    {
        // A failed load leaves the handle 0.
        _ = NativeLibraries.TryLoad(names, out var handle);
        return handle;
    }

    /// <summary>Finds a function the loader exports.</summary>
    /// <param name="name">The function's name.</param>
    /// <returns>Its address, or 0 when there is no loader or it does not export the function.</returns>
    private static nint Export(string name) => Loader != 0 && NativeLibrary.TryGetExport(Loader, name, out var address) ? address : 0;

    /// <summary>Gets a function to call, failing as an import of a missing library or function would.</summary>
    /// <param name="address">The function's exported address, or 0.</param>
    /// <returns>The address.</returns>
    /// <exception cref="DllNotFoundException">No Vulkan loader is installed.</exception>
    /// <exception cref="EntryPointNotFoundException">The loader does not export the function.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static nint Function(nint address) => Require(address, Loader);
}
