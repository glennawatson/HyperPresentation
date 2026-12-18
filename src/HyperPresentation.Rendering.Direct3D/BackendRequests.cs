// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Rendering.Direct3D;

/// <summary>Checks what a caller asks of a Direct3D backend, the same way for Direct3D 11 and 12.</summary>
public static class BackendRequests
{
    /// <summary>Takes a new frame size.</summary>
    /// <param name="asked">The size asked for.</param>
    /// <param name="current">The size the backend has.</param>
    /// <param name="taken">Receives the size to keep, which is the default one when either side is empty.</param>
    /// <returns><see langword="true"/> when the backend has to resize.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool Resizes(in SurfaceSize asked, in SurfaceSize current, out SurfaceSize taken)
    {
        taken = asked.IsEmpty ? default : asked;
        return asked != current;
    }

    /// <summary>Refuses a read of a frame from a backend that has none to give, or into too little room.</summary>
    /// <param name="length">The bytes of room.</param>
    /// <param name="size">The frame size.</param>
    /// <param name="alive">Whether the backend can still be read.</param>
    /// <param name="backend">The backend, named in the refusal.</param>
    /// <exception cref="ObjectDisposedException">The backend is disposed or its device is lost.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The room is smaller than the frame.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void CheckRead(int length, in SurfaceSize size, bool alive, object backend)
    {
        ObjectDisposedException.ThrowIf(!alive, backend);
        ArgumentOutOfRangeException.ThrowIfLessThan(length, (long)size.Width * size.Height * sizeof(uint), "destination.Length");
    }
}
