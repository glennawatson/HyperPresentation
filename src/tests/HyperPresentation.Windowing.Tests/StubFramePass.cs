// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Layout;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Windowing.Tests;

/// <summary>A pass that implements only what the interface requires, so the interface's default members can be called.</summary>
internal sealed class StubFramePass : IFramePass
{
    /// <summary>The names of the required members called, in order.</summary>
    private readonly List<string> _calls = [];

    /// <inheritdoc/>
    public SurfaceSize Size => default;

    /// <summary>Gets the number of members called that the interface requires.</summary>
    internal int RequiredCalls => _calls.Count;

    /// <inheritdoc/>
    public void Clear(uint argb) => _calls.Add(nameof(Clear));

    /// <inheritdoc/>
    public void FillRect(in LayoutRect area, uint argb) => _calls.Add(nameof(FillRect));

    /// <inheritdoc/>
    public void DrawSurface(IRenderSurface surface, in LayoutRect destination, bool smooth) => _calls.Add(nameof(DrawSurface));

    /// <inheritdoc/>
    public void Dispose() => _calls.Add(nameof(Dispose));
}
