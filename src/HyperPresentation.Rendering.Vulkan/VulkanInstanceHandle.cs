// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Rendering.Vulkan.Interop;
using Microsoft.Win32.SafeHandles;

namespace HyperPresentation.Rendering.Vulkan;

/// <summary>Owns a VkInstance, which is destroyed when the last reference to it is released, even if nobody called Dispose.</summary>
[DebuggerDisplay("VulkanInstanceHandle: {handle}")]
public sealed class VulkanInstanceHandle : SafeHandleZeroOrMinusOneIsInvalid
{
    /// <summary>Initializes a new instance of the <see cref="VulkanInstanceHandle"/> class.</summary>
    /// <param name="instance">The VkInstance, which the new handle owns.</param>
    public VulkanInstanceHandle(nint instance)
        : base(true)
    {
        SetHandle(instance);
        Value = instance;
    }

    /// <summary>Gets the VkInstance. It stays valid while the handle, or a device made from the instance, is not released. Internal: a raw native pointer.</summary>
    internal nint Value { get; }

    /// <inheritdoc/>
    protected override bool ReleaseHandle()
    {
        NativeMethods.DestroyInstance(handle);
        return true;
    }
}
