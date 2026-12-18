// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;

namespace HyperPresentation.Platform.Linux.X11;

/// <summary>The value of a window property, copied out of Xlib's memory.</summary>
/// <param name="Format">The bits of one element: 8, 16 or 32.</param>
/// <param name="Data">The value. Xlib hands format 32 elements back as C longs, which are as wide as a pointer.</param>
[System.Diagnostics.DebuggerDisplay("X11PropertyValue: format {Format}, {Data.Length} bytes")]
public readonly record struct X11PropertyValue(int Format, byte[] Data)
{
    /// <summary>Gets the atom of the value's type.</summary>
    public long Type { get; init; }

    /// <summary>Gets the value as C longs, for a format 32 property.</summary>
    public ReadOnlySpan<nint> Longs => MemoryMarshal.Cast<byte, nint>(Data);
}
