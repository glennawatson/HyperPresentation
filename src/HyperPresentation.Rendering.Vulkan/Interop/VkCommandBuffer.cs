// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Rendering.Vulkan.Interop;

/// <summary>The Vulkan handle of a command buffer. It is a pointer in Vulkan, so outside code can only pass on a value the library gave it.</summary>
[DebuggerDisplay("VkCommandBuffer {Value}")]
public readonly record struct VkCommandBuffer
{
    /// <summary>
    /// Initializes a new instance of the <see cref="VkCommandBuffer"/> struct. Internal: the address is a raw native pointer,
    /// which outside code could misuse to corrupt native memory.
    /// </summary>
    /// <param name="value">The raw handle.</param>
    internal VkCommandBuffer(nint value) => Value = value;

    /// <summary>Gets a value indicating whether this is the null handle, which names nothing.</summary>
    public bool IsNull => Value == 0;

    /// <summary>Gets the raw handle. Internal: a raw native pointer.</summary>
    internal nint Value { get; }
}
