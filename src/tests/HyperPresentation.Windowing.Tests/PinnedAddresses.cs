// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Finds addresses the way the marshaller does, as the independent answer for code that finds them with references.</summary>
internal static class PinnedAddresses
{
    /// <summary>Gives the address of the first byte of an array that cannot move.</summary>
    /// <param name="pinned">An array made with <see cref="GC.AllocateArray{T}(int, bool)"/> pinned, so its address stays the same.</param>
    /// <returns>The address.</returns>
    internal static nint OfFirstByte(byte[] pinned) => Marshal.UnsafeAddrOfPinnedArrayElement(pinned, 0);
}
