// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Rendering;

namespace HyperPresentation.Controls.Tests;

/// <summary>A render surface that holds no pixels, reports a chosen size in bytes and remembers when it was disposed.</summary>
internal sealed class FakeSurface : IRenderSurface
{
    /// <summary>The size the first read reports.</summary>
    private readonly long _firstSize;

    /// <summary>The size every later read reports.</summary>
    private readonly long _laterSize;

    /// <summary>The reads of the size so far.</summary>
    private int _reads;

    /// <summary>The times the surface was disposed.</summary>
    private int _disposed;

    /// <summary>Initializes a new instance of the <see cref="FakeSurface"/> class.</summary>
    /// <param name="byteSize">The size the surface reports.</param>
    internal FakeSurface(long byteSize)
        : this(byteSize, byteSize)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="FakeSurface"/> class that reports one size once and another after.</summary>
    /// <param name="firstSize">The size the first read reports.</param>
    /// <param name="laterSize">The size every later read reports.</param>
    internal FakeSurface(long firstSize, long laterSize)
    {
        _firstSize = firstSize;
        _laterSize = laterSize;
    }

    /// <inheritdoc/>
    public int Width => 1;

    /// <inheritdoc/>
    public int Height => 1;

    /// <inheritdoc/>
    public long ByteSize => Interlocked.Increment(ref _reads) == 1 ? _firstSize : _laterSize;

    /// <summary>Gets a value indicating whether the surface was disposed.</summary>
    internal bool IsDisposed => Volatile.Read(ref _disposed) != 0;

    /// <summary>Gets the times the surface was disposed, so an owner that disposes twice shows.</summary>
    internal int Disposals => Volatile.Read(ref _disposed);

    /// <inheritdoc/>
    public bool Write<TState>(in TState state, SurfaceWriter<TState> writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        return false;
    }

    /// <inheritdoc/>
    public void Dispose() => _ = Interlocked.Increment(ref _disposed);
}
