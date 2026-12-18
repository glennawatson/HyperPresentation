// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Rendering.Vulkan.Interop;

namespace HyperPresentation.Rendering.Vulkan;

/// <summary>A buffer and its memory, destroyed when what is made next fails. Internal, as it only guards a constructor.</summary>
/// <param name="Context">The Vulkan context.</param>
/// <param name="Handle">The buffer, or zero.</param>
/// <param name="Memory">The memory, or zero.</param>
[DebuggerDisplay("OwnedBuffer {Handle}")]
internal readonly record struct OwnedBuffer(VulkanContext Context, ulong Handle, ulong Memory) : IDisposable
{
    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose()
    {
        // Vulkan takes a zero handle and does nothing.
        NativeMethods.DestroyBuffer(Context.Device, Handle);
        NativeMethods.FreeMemory(Context.Device, Memory);
    }
}
