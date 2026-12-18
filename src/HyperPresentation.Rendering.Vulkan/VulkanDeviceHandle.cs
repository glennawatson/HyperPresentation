// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Rendering.Vulkan.Interop;
using Microsoft.Win32.SafeHandles;

namespace HyperPresentation.Rendering.Vulkan;

/// <summary>Owns a VkDevice, which is destroyed when the last reference to it is released, and keeps its VkInstance alive until then.</summary>
[DebuggerDisplay("VulkanDeviceHandle: {handle}")]
public sealed class VulkanDeviceHandle : SafeHandleZeroOrMinusOneIsInvalid
{
    /// <summary>The instance the device came from, which must outlive it.</summary>
    private readonly VulkanInstanceHandle _instance;

    /// <summary>Initializes a new instance of the <see cref="VulkanDeviceHandle"/> class.</summary>
    /// <param name="device">The VkDevice, which the new handle owns.</param>
    /// <param name="instance">The instance the device came from.</param>
    public VulkanDeviceHandle(nint device, VulkanInstanceHandle instance)
        : base(true)
    {
        _instance = instance;
        var added = false;
        instance.DangerousAddRef(ref added);
        SetHandle(device);
        Value = device;
    }

    /// <summary>Gets the VkDevice. It stays valid until the handle is released. Internal: a raw native pointer, which a caller could misuse to corrupt native memory.</summary>
    internal nint Value { get; }

    /// <inheritdoc/>
    protected override bool ReleaseHandle()
    {
        // The GPU may still be running work that uses the device, and a device that is not idle must not be destroyed.
        _ = NativeMethods.DeviceWaitIdle(handle);
        NativeMethods.DestroyDevice(handle);
        _instance.DangerousRelease();
        return true;
    }
}
