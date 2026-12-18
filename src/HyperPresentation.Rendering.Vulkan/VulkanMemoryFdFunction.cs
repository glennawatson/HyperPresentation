// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Rendering.Vulkan.Interop;

namespace HyperPresentation.Rendering.Vulkan;

/// <summary>
/// A device's <c>vkGetMemoryFdKHR</c>. It is a command of the <c>VK_KHR_external_memory_fd</c> extension, which the loader does not export,
/// so a device gives its address by name (Vulkan specification, vkGetDeviceProcAddr), and the call goes through that address.
/// </summary>
[DebuggerDisplay("VulkanMemoryFdFunction {IsAvailable}")]
public readonly record struct VulkanMemoryFdFunction
{
    /// <summary>Initializes a new instance of the <see cref="VulkanMemoryFdFunction"/> struct. Internal: the address is a raw native pointer.</summary>
    /// <param name="address">The address the driver gave, or 0.</param>
    internal VulkanMemoryFdFunction(nint address) => Address = address;

    /// <summary>Gets a value indicating whether the driver has the function.</summary>
    public bool IsAvailable => Address != 0;

    /// <summary>Gets the function's address. Internal: a raw native pointer, which outside code could call with the wrong arguments.</summary>
    internal nint Address { get; }

    /// <summary>Finds a device's function.</summary>
    /// <param name="context">The Vulkan context, whose device was made with the external memory extensions when the GPU has them.</param>
    /// <returns>The function, which is not available when the device lacks the extension, or on a system other than Linux.</returns>
    public static VulkanMemoryFdFunction Find(VulkanContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        return FindForSurface(context.SurfaceKind, context.Device);
    }

    /// <summary>Calls <c>vkGetMemoryFdKHR</c>.</summary>
    /// <param name="device">The device the function was found for.</param>
    /// <param name="info">The VkMemoryGetFdInfoKHR.</param>
    /// <param name="descriptor">Receives the file descriptor, or -1 when the call fails.</param>
    /// <returns>The VkResult.</returns>
    /// <exception cref="PlatformNotSupportedException">The function is not available.</exception>
    public int Call(VkDevice device, ReadOnlySpan<byte> info, out int descriptor)
    {
        if (!IsAvailable)
        {
            throw new PlatformNotSupportedException("The Vulkan driver has no vkGetMemoryFdKHR.");
        }

        return DeviceExtensionCalls.GetMemoryFd(Address, device.Value, info, out descriptor);
    }

    /// <summary>Finds a device's function for a window system.</summary>
    /// <param name="surface">The window system the context presents to.</param>
    /// <param name="device">The device, made with the external memory extensions when the GPU has them.</param>
    /// <returns>The function, which is not available on Windows.</returns>
    /// <remarks>Internal: it takes a raw native pointer.</remarks>
    internal static VulkanMemoryFdFunction FindForSurface(VulkanSurfaceKind surface, nint device)
    {
        // A dmabuf descriptor is a Linux file descriptor. A Windows driver can offer the extension and hand one back, as a
        // translation layer over a Linux driver does, and closing that number here would close an unrelated Windows handle.
        return surface == VulkanSurfaceKind.Win32
            ? default
            : new(NativeMethods.GetDeviceProcAddr(device, "vkGetMemoryFdKHR\0"u8));
    }
}
