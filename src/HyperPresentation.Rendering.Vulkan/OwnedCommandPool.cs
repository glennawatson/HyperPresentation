// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Rendering.Vulkan.Interop;

namespace HyperPresentation.Rendering.Vulkan;

/// <summary>A command pool, destroyed when what is made next fails. Internal, as it only guards a constructor.</summary>
/// <param name="Context">The Vulkan context.</param>
/// <param name="Handle">The pool, or zero.</param>
[DebuggerDisplay("OwnedCommandPool {Handle}")]
internal readonly record struct OwnedCommandPool(VulkanContext Context, ulong Handle) : IDisposable
{
    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => NativeMethods.DestroyCommandPool(Context.Device, Handle);
}
