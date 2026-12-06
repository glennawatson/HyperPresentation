// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Sheets;
using HyperPresentation.Core.Rendering;

namespace HyperPresentation.Controls.Tests;

/// <summary>A surface that prepares a request itself, as a GPU surface does, and answers as the test says.</summary>
/// <param name="prepared">What preparing a request reports.</param>
internal sealed class PreparingSurface(Func<RenderRequest, CancellationToken, bool> prepared) : IRenderPreparationSurface
{
    /// <summary>1 once disposed.</summary>
    private int _disposed;

    /// <inheritdoc/>
    public int Width => 1;

    /// <inheritdoc/>
    public int Height => 1;

    /// <inheritdoc/>
    public long ByteSize => 1;

    /// <summary>Gets a value indicating whether the surface was disposed.</summary>
    internal bool IsDisposed => Volatile.Read(ref _disposed) != 0;

    /// <inheritdoc/>
    public bool Prepare(in RenderRequest request, CancellationToken cancellationToken) => prepared(request, cancellationToken);

    /// <inheritdoc/>
    public bool Write<TState>(in TState state, SurfaceWriter<TState> writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        return false;
    }

    /// <inheritdoc/>
    public void Dispose() => _ = Interlocked.Exchange(ref _disposed, 1);
}
