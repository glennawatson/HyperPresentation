// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Rendering;

namespace HyperPresentation.Controls.Tests;

/// <summary>A surface factory that makes what the test says and keeps every surface it made.</summary>
/// <param name="make">Makes a surface of a size.</param>
internal sealed class FakeSurfaceFactory(Func<int, int, IRenderSurface> make) : IRenderSurfaceFactory
{
    /// <summary>The surfaces made.</summary>
    private readonly List<IRenderSurface> _made = [];

    /// <summary>Gets the surfaces made so far.</summary>
    internal IRenderSurface[] Made
    {
        get
        {
            lock (_made)
            {
                return [.. _made];
            }
        }
    }

    /// <inheritdoc/>
    public IRenderSurface Create(int width, int height)
    {
        var surface = make(width, height);
        lock (_made)
        {
            _made.Add(surface);
        }

        return surface;
    }
}
