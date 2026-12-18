// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Rendering;

namespace HyperPresentation.Text.Tests;

/// <summary>A surface factory that wraps the surfaces of another and counts the ones that are disposed.</summary>
/// <param name="inner">Makes the surfaces that are wrapped.</param>
internal sealed class DisposalTrackingSurfaces(IRenderSurfaceFactory inner) : IRenderSurfaceFactory
{
    /// <summary>The number of surfaces disposed so far.</summary>
    private int _disposed;

    /// <summary>Gets the number of surfaces disposed so far.</summary>
    internal int Disposed => Volatile.Read(ref _disposed);

    /// <inheritdoc/>
    public IRenderSurface Create(int width, int height) => new Tracked(inner.Create(width, height), this);

    /// <summary>A surface that tells its factory when it is disposed.</summary>
    /// <param name="surface">The surface wrapped.</param>
    /// <param name="owner">The factory that made it.</param>
    internal sealed class Tracked(IRenderSurface surface, DisposalTrackingSurfaces owner) : IRenderSurface
    {
        /// <summary>One once disposed.</summary>
        private int _disposed;

        /// <inheritdoc/>
        public int Width => surface.Width;

        /// <inheritdoc/>
        public int Height => surface.Height;

        /// <inheritdoc/>
        public long ByteSize => surface.ByteSize;

        /// <summary>Gets a value indicating whether the surface has been disposed.</summary>
        internal bool IsDisposed => Volatile.Read(ref _disposed) != 0;

        /// <inheritdoc/>
        public bool Write<TState>(in TState state, SurfaceWriter<TState> writer) => surface.Write(state, writer);

        /// <inheritdoc/>
        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0)
            {
                return;
            }

            _ = Interlocked.Increment(ref owner._disposed);
            surface.Dispose();
        }
    }
}
