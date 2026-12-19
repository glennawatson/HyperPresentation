// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using HyperPresentation.Rendering.Vulkan.Interop;

namespace HyperPresentation.Rendering.Vulkan;

/// <summary>Makes the Vulkan instance and picks the GPU that draws.</summary>
internal static class VulkanDevices
{
    /// <summary>The most GPUs the context looks at.</summary>
    private const int MaxDevices = 16;

    /// <summary>The most queue families the context looks at on one GPU.</summary>
    private const int MaxQueueFamilies = 32;

    /// <summary>The most extensions the context reads from one GPU.</summary>
    private const int MaxExtensions = 512;

    /// <summary>The queue priority of the one graphics queue.</summary>
    private const float QueuePriority = 1F;

    /// <summary>The most device extensions the context enables: two for dmabufs, two for their image layouts, one for the swapchain and one for handing images to another driver.</summary>
    private const int MaxDeviceExtensions = 6;

    /// <summary>A size that holds any structure built here.</summary>
    private const int StructSize = 96;

    /// <summary>
    /// An instance that is never destroyed, made with the first. The loader unloads the drivers when the last instance goes and loads
    /// them again for the next, and a driver that takes a thread key as it loads and never gives it back, as Mesa's gfxstream driver
    /// does, then runs the process out of the keys its libraries need, OpenSSL among them.
    /// </summary>
    private static readonly Lazy<nint> DriverHold = new(static () => CreateInstanceWith(VkConstants.ApiVersion10, ReadOnlySpan<nint>.Empty));

    /// <summary>Tells whether a context can present: the swapchain extension needs the surface extensions, which only a window instance has.</summary>
    /// <param name="selection">The chosen GPU.</param>
    /// <param name="request">What the context is made for.</param>
    /// <returns><see langword="true"/> when the device gets the swapchain extension.</returns>
    internal static bool Presents(in GpuSelection selection, ContextRequest request) =>
        request.Surface != VulkanSurfaceKind.None && selection.HasSwapchain;

    /// <summary>Creates an instance, asking for Vulkan 1.1 and settling for 1.0.</summary>
    /// <returns>The instance and its version.</returns>
    /// <exception cref="PlatformNotSupportedException">No driver accepted an instance.</exception>
    internal static VulkanInstance CreateInstance() =>
        TryCreateInstance(ReadOnlySpan<nint>.Empty) ?? throw new PlatformNotSupportedException("No Vulkan driver accepted an instance.");

    /// <summary>Creates an instance that can make window surfaces, asking for Vulkan 1.1 and settling for 1.0.</summary>
    /// <param name="surface">The window system.</param>
    /// <returns>The instance and its version, or <see langword="null"/> when the driver has no window surfaces.</returns>
    internal static VulkanInstance? CreateWindowInstance(VulkanSurfaceKind surface)
    {
        // The names are literals in the assembly's image, so their addresses never change.
        ReadOnlySpan<nint> names = [VkWriter.AddressOf(VulkanContext.SurfaceExtension), VkWriter.AddressOf(VulkanContext.WindowSurfaceExtension(surface))];
        return TryCreateInstance(names);
    }

    /// <summary>Creates an instance for one API version.</summary>
    /// <param name="version">The API version.</param>
    /// <param name="extensionNames">The addresses of the instance extension names.</param>
    /// <returns>The instance handle, or 0 when the driver refused.</returns>
    internal static nint CreateInstanceWith(uint version, ReadOnlySpan<nint> extensionNames)
    {
        Span<byte> application = stackalloc byte[StructSize];
        var applicationWriter = new VkWriter(application);
        applicationWriter.U32(VkConstants.ApplicationInfoType);
        applicationWriter.Pointer(0);
        applicationWriter.Pointer(0);
        applicationWriter.U32(0);
        applicationWriter.Pointer(0);
        applicationWriter.U32(0);
        applicationWriter.U32(version);
        Span<byte> info = stackalloc byte[StructSize];
        var writer = new VkWriter(info);
        writer.U32(VkConstants.InstanceCreateInfoType);
        writer.Pointer(0);
        writer.U32(0);
        writer.Pointer(VkWriter.AddressOf(application));
        writer.U32(0);
        writer.Pointer(0);
        writer.U32((uint)extensionNames.Length);
        writer.Pointer(VkWriter.AddressOf(extensionNames));
        return VkResults.MadeOrNone(NativeMethods.CreateInstance(info, out var instance), instance);
    }

    /// <summary>Reads every GPU the instance sees and picks the best.</summary>
    /// <param name="instance">The instance.</param>
    /// <param name="instanceVersion">The Vulkan version the instance was made for.</param>
    /// <returns>The chosen GPU.</returns>
    /// <exception cref="PlatformNotSupportedException">No GPU has a graphics queue.</exception>
    internal static GpuSelection SelectGpu(nint instance, uint instanceVersion)
    {
        var count = (uint)MaxDevices;
        Span<nint> devices = stackalloc nint[MaxDevices];
        _ = NativeMethods.EnumeratePhysicalDevices(instance, ref count, devices);
        var candidates = new GpuSelection?[count];
        for (var i = 0; i < candidates.Length; i++)
        {
            candidates[i] = Inspect(devices[i], instanceVersion);
        }

        return VulkanContext.Best(candidates);
    }

    /// <summary>Reads the highest Vulkan version a GPU supports.</summary>
    /// <param name="physicalDevice">The GPU.</param>
    /// <returns>The version.</returns>
    internal static uint ReadApiVersion(nint physicalDevice)
    {
        Span<byte> properties = stackalloc byte[VkConstants.PhysicalDevicePropertiesSize];
        NativeMethods.GetPhysicalDeviceProperties(physicalDevice, properties);
        return MemoryMarshal.Read<uint>(properties[VkConstants.ApiVersionOffset..]);
    }

    /// <summary>Creates the logical device with one graphics queue, and the dmabuf export, swapchain and foreign queue extensions when the GPU has them.</summary>
    /// <param name="selection">The chosen GPU.</param>
    /// <param name="presents">Whether to turn the swapchain extension on.</param>
    /// <returns>The device handle.</returns>
    /// <exception cref="PlatformNotSupportedException">The GPU refused to create a device.</exception>
    internal static nint CreateDevice(in GpuSelection selection, bool presents)
    {
        var priority = QueuePriority;
        Span<byte> queue = stackalloc byte[StructSize];
        var queueWriter = new VkWriter(queue);
        queueWriter.U32(VkConstants.DeviceQueueCreateInfoType);
        queueWriter.Pointer(0);
        queueWriter.U32(0);
        queueWriter.U32(selection.QueueFamily);
        queueWriter.U32(1);
        queueWriter.Pointer(VkWriter.AddressOf(new ReadOnlySpan<float>(in priority)));
        Span<nint> names = stackalloc nint[MaxDeviceExtensions];
        var extensions = new GpuExtensions(selection.CanExportDmabuf, presents, selection.HasForeignQueue);
        var count = VulkanContext.DeviceExtensionNames(
            extensions,
            names,
            VkWriter.AddressOf(VulkanContext.ExternalMemoryFd),
            VkWriter.AddressOf(VulkanContext.ExternalMemoryDmaBuf),
            VkWriter.AddressOf(VulkanContext.SwapchainExtension),
            VkWriter.AddressOf(VulkanContext.QueueFamilyForeign));
        count = VulkanContext.DrmModifierExtensionNames(
            selection,
            names,
            count,
            VkWriter.AddressOf(VulkanContext.ImageFormatListExtension),
            VkWriter.AddressOf(VulkanContext.DrmFormatModifierExtension));

        // Vulkan ignores the name list when the count is zero, so the list can always be passed.
        Span<byte> info = stackalloc byte[StructSize];
        var writer = new VkWriter(info);
        writer.U32(VkConstants.DeviceCreateInfoType);
        writer.Pointer(0);
        writer.U32(0);
        writer.U32(1);
        writer.Pointer(VkWriter.AddressOf(queue));
        writer.U32(0);
        writer.Pointer(0);
        writer.U32(count);
        writer.Pointer(VkWriter.AddressOf(names));
        writer.Pointer(0);
        return VkResults.MadeOrUnsupported(NativeMethods.CreateDevice(selection.PhysicalDevice, info, out var device), device, "The GPU refused to create a Vulkan device.");
    }

    /// <summary>Creates an instance with some extensions, asking for Vulkan 1.1 and settling for 1.0.</summary>
    /// <param name="extensionNames">The addresses of the instance extension names.</param>
    /// <returns>The instance and its version, or <see langword="null"/> when the driver refused both.</returns>
    private static VulkanInstance? TryCreateInstance(ReadOnlySpan<nint> extensionNames)
    {
        foreach (var version in (ReadOnlySpan<uint>)[VkConstants.ApiVersion11, VkConstants.ApiVersion10])
        {
            var instance = CreateInstanceWith(version, extensionNames);
            if (instance == 0)
            {
                continue;
            }

            _ = DriverHold.Value;
            return new(new(instance), version);
        }

        return null;
    }

    /// <summary>Reads what a GPU offers.</summary>
    /// <param name="physicalDevice">The GPU.</param>
    /// <param name="instanceVersion">The Vulkan version the instance was made for.</param>
    /// <returns>The description, or <see langword="null"/> when the GPU has no graphics queue.</returns>
    private static GpuSelection? Inspect(nint physicalDevice, uint instanceVersion)
    {
        var familyCount = (uint)MaxQueueFamilies;
        Span<byte> families = stackalloc byte[MaxQueueFamilies * VkConstants.QueueFamilyPropertiesSize];
        NativeMethods.GetPhysicalDeviceQueueFamilyProperties(physicalDevice, ref familyCount, families);
        Span<byte> properties = stackalloc byte[VkConstants.PhysicalDevicePropertiesSize];
        NativeMethods.GetPhysicalDeviceProperties(physicalDevice, properties);
        var extensionCount = (uint)MaxExtensions;
        Span<byte> extensions = stackalloc byte[MaxExtensions * VkConstants.ExtensionPropertiesSize];
        _ = NativeMethods.EnumerateDeviceExtensionProperties(physicalDevice, ref extensionCount, extensions);
        return VulkanContext.Describe(
            physicalDevice,
            instanceVersion,
            families[..((int)familyCount * VkConstants.QueueFamilyPropertiesSize)],
            properties,
            extensions[..((int)extensionCount * VkConstants.ExtensionPropertiesSize)]);
    }
}
