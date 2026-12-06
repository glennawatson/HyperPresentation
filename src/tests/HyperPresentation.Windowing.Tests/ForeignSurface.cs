// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Rendering;

namespace HyperPresentation.Windowing.Tests;

/// <summary>A surface that no backend made, so a backend can be shown refusing it.</summary>
internal sealed class ForeignSurface : IRenderSurface
{
    /// <inheritdoc/>
    public int Width => 1;

    /// <inheritdoc/>
    public int Height => 1;

    /// <inheritdoc/>
    public long ByteSize => 0;

    /// <inheritdoc/>
    public bool Write<TState>(in TState state, SurfaceWriter<TState> writer) => false;

    /// <inheritdoc/>
    public void Dispose()
    {
        // The surface holds nothing.
    }
}
