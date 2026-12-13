// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;

namespace HyperPresentation.Platform.Linux.DBus;

/// <summary>The padding D-Bus puts before a value so it starts on a multiple of its alignment, counted from the start of the message.</summary>
internal static class DBusAlignment
{
    /// <summary>Gets the bytes of padding from a place to the next multiple of an alignment.</summary>
    /// <param name="position">The place, from the start of the message.</param>
    /// <param name="alignment">The alignment, a power of two.</param>
    /// <returns>The padding, from zero to one less than the alignment.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int Padding(int position, int alignment) => (alignment - (position & (alignment - 1))) & (alignment - 1);

    /// <summary>Gets the next multiple of an alignment at or after a place.</summary>
    /// <param name="position">The place.</param>
    /// <param name="alignment">The alignment, a power of two.</param>
    /// <returns>The aligned place.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int Align(int position, int alignment) => position + Padding(position, alignment);
}
