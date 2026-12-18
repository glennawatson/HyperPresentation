// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Rendering.Vulkan.Interop;

/// <summary>The Vulkan handle of a command pool. A non-dispatchable handle is 64 bits wide on every system. A value of 0 is the null handle.</summary>
/// <param name="Value">The handle's raw value.</param>
[DebuggerDisplay("VkCommandPool {Value}")]
public readonly record struct VkCommandPool(ulong Value)
{
    /// <summary>Gets a value indicating whether this is the null handle, which names nothing.</summary>
    public bool IsNull => Value == 0;
}
