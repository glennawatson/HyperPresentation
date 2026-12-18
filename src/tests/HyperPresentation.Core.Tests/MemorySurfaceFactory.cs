// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Rendering;

namespace HyperPresentation.Core.Tests;

/// <summary>A factory of surfaces held in memory, which the tests of the render surface contracts run on.</summary>
internal sealed class MemorySurfaceFactory : IRenderSurfaceFactory
{
    /// <inheritdoc/>
    public IRenderSurface Create(int width, int height) => new MemorySurface(width, height);
}
