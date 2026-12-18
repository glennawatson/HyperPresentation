// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Icons;

/// <summary>Turns the address of a mapped resource into a span and back.</summary>
/// <remarks>
/// Part of the native layer: it is internal because the runtime gives a resource's memory only as a raw pointer, which outside code
/// must never touch. <see cref="BakedResources"/> is the public type above it. It stays unsafe because
/// <see cref="UnmanagedMemoryStream"/> gives the mapped image only as <see cref="UnmanagedMemoryStream.PositionPointer"/>, and no safe API turns that
/// address into a span; copying the resource to the managed heap would defeat reading it in place.
/// </remarks>
internal static unsafe class BakedResourceMemory
{
    /// <summary>Gets where a resource stream starts in the mapped image.</summary>
    /// <param name="stream">The stream, which stays valid for as long as the image is mapped.</param>
    /// <returns>The address of the first byte.</returns>
    internal static nint StartOf(UnmanagedMemoryStream stream) => (nint)stream.PositionPointer;

    /// <summary>Views a range of the mapped image.</summary>
    /// <param name="start">The address of the first byte, from <see cref="StartOf"/>.</param>
    /// <param name="length">The number of bytes.</param>
    /// <returns>The bytes, read in place.</returns>
    internal static ReadOnlySpan<byte> View(nint start, int length) => new((void*)start, length);
}
