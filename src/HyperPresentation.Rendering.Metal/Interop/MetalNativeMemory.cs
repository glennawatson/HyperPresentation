// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;

namespace HyperPresentation.Rendering.Metal.Interop;

/// <summary>Views Metal's GPU-shared memory as spans.</summary>
/// <remarks>
/// Part of the native layer: it is internal because it turns an address Metal gave into a span, which outside code given any other
/// address would use to corrupt memory. <c>MetalDevice</c> is the public type above it. It stays unsafe because no safe API views
/// memory at a native address without a pointer; copies to and from textures take spans directly through the imports.
/// </remarks>
internal static unsafe class MetalNativeMemory
{
    /// <summary>Views the contents of a buffer as spans.</summary>
    /// <typeparam name="T">The element type.</typeparam>
    /// <param name="contents">The address of the buffer's contents.</param>
    /// <param name="length">The number of elements.</param>
    /// <returns>The elements, valid while the buffer lives.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static Span<T> Contents<T>(nint contents, int length)
        where T : unmanaged => new((void*)contents, length);
}
