// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace HyperPresentation.Rendering.Vulkan.Interop;

/// <summary>
/// The only calls of this library that go through a function pointer: device extension commands, which the loader does not export, so a
/// device gives their addresses by name with <c>vkGetDeviceProcAddr</c>. Everything else is a source generated import in <see cref="NativeMethods"/>.
/// Internal and unsafe: calling an address needs a function pointer, and a wrong address or signature corrupts the process.
/// </summary>
internal static unsafe class DeviceExtensionCalls
{
    /// <summary>Calls a device's <c>vkGetMemoryFdKHR</c>.</summary>
    /// <param name="address">The address the device gave for <c>vkGetMemoryFdKHR</c>, which is not 0.</param>
    /// <param name="device">The device the address came from.</param>
    /// <param name="info">The VkMemoryGetFdInfoKHR.</param>
    /// <param name="descriptor">Receives the descriptor, or -1 when the call fails.</param>
    /// <returns>A VkResult.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [ExcludeFromCodeCoverage(Justification = "Needs a GPU driver that exports memory as a dmabuf, which CI machines do not have.")]
    internal static int GetMemoryFd(nint address, nint device, ReadOnlySpan<byte> info, out int descriptor)
    {
        // The driver leaves the descriptor alone when the call fails, so it starts at the value that means none.
        var made = -1;
        var result = ((delegate* unmanaged<nint, in byte, ref int, int>)address)(device, in MemoryMarshal.GetReference(info), ref made);
        descriptor = made;
        return result;
    }
}
