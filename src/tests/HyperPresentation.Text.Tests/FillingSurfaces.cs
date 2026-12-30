// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Rendering;

namespace HyperPresentation.Text.Tests;

/// <summary>A surface factory that also fills outlines, as the factory of a backend in a browser page does.</summary>
/// <param name="inner">The factory that makes the surfaces.</param>
/// <param name="filler">The filler outlines are passed to.</param>
internal sealed class FillingSurfaces(IRenderSurfaceFactory inner, CountingFiller filler) : IRenderSurfaceFactory, ICoverageFiller
{
    /// <inheritdoc/>
    public IRenderSurface Create(int width, int height) => inner.Create(width, height);

    /// <inheritdoc/>
    public bool TryFill(ReadOnlySpan<float> edges, float shiftX, float shiftY, int width, int height, Span<byte> coverage) =>
        filler.TryFill(edges, shiftX, shiftY, width, height, coverage);
}
