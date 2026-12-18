// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace HyperPresentation.Rendering.Direct3D.Interop;

/// <summary>Turns the address of memory that Direct3D mapped into a span, after checking that Direct3D gave an address.</summary>
public static class MappedMemory
{
    /// <summary>Makes a span over mapped memory.</summary>
    /// <param name="address">The address Map returned.</param>
    /// <param name="length">The bytes of the memory that may be used.</param>
    /// <param name="action">What was being done, for the message.</param>
    /// <returns>The span, which is valid until the memory is unmapped.</returns>
    /// <exception cref="InvalidOperationException">Map succeeded but gave no address, as some translation layers do.</exception>
    public static Span<byte> AsSpan(ulong address, int length, string action)
    {
        if (address == 0)
        {
            throw new InvalidOperationException($"Direct3D could not {action}: it mapped the memory but gave no address.");
        }

        // The address is native memory that stays mapped until the caller unmaps it, which the span's users do after the copy.
        return MemoryMarshal.CreateSpan(ref Unsafe.AddByteOffset(ref Unsafe.NullRef<byte>(), (nint)address), length);
    }
}
