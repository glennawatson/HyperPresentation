// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Rendering.Metal;

/// <summary>Keeps a buffer big enough for a frame's vertices, making the larger buffer before the smaller one is let go.</summary>
public static class GrowableBuffer
{
    /// <summary>The vertices the first buffer of a slot holds, enough for a few hundred quads.</summary>
    /// <remarks>Internal: as a public const it would be copied into callers.</remarks>
    internal const int FirstCapacity = 4096;

    /// <summary>The most vertices one buffer holds, so the size in bytes of 20 byte vertices fits in 31 bits and a doubling cannot overflow.</summary>
    /// <remarks>Internal: as a public const it would be copied into callers.</remarks>
    internal const int MaxCapacity = int.MaxValue / 32;

    /// <summary>Gets the capacity of the buffer that replaces one that is too small: at least what is needed, and double the old one.</summary>
    /// <param name="current">The capacity of the buffer in use, or 0 for none.</param>
    /// <param name="needed">The vertices the frame has.</param>
    /// <returns>The new capacity, from <see cref="FirstCapacity"/> up to <see cref="MaxCapacity"/>, or <paramref name="needed"/> when that is more.</returns>
    public static int NextCapacity(int current, int needed)
    {
        var doubled = (int)Math.Min((long)Math.Max(current, 0) + Math.Max(current, 0), MaxCapacity);
        return Math.Max(Math.Max(needed, doubled), FirstCapacity);
    }

    /// <summary>
    /// Makes the buffer hold a number of vertices. The new buffer is made first and the old one is let go only after it is in place, so
    /// a buffer the GPU refuses to make leaves the old buffer and its capacity as they were.
    /// </summary>
    /// <typeparam name="TBuffer">The type of the buffer.</typeparam>
    /// <typeparam name="TFactory">The type that makes buffers.</typeparam>
    /// <param name="buffer">The buffer, or <see langword="null"/> when none was made yet.</param>
    /// <param name="capacity">The vertices the buffer holds.</param>
    /// <param name="needed">The vertices the frame has.</param>
    /// <param name="factory">Makes a buffer.</param>
    /// <returns><see langword="true"/> when a new buffer was made.</returns>
    /// <exception cref="InvalidOperationException">The GPU made no buffer.</exception>
    public static bool Ensure<TBuffer, TFactory>(ref TBuffer? buffer, ref int capacity, int needed, in TFactory factory)
        where TBuffer : class, IDisposable
        where TFactory : struct, IBufferFactory<TBuffer>
    {
        if (buffer is not null && needed <= capacity)
        {
            return false;
        }

        var next = NextCapacity(capacity, needed);
        var made = factory.Create(next) ?? throw new InvalidOperationException($"Metal made no buffer for {next} vertices.");
        var old = buffer;
        buffer = made;
        capacity = next;
        old?.Dispose();
        return true;
    }
}
