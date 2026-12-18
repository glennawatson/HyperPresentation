// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Icons;
using HyperPresentation.Rendering.Direct3D;
using HyperPresentation.Rendering.Direct3D12;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Benchmarks;

/// <summary>The backends the first draw benchmarks of this project measure.</summary>
internal static class FirstDrawBackends
{
    /// <summary>Gets the backends.</summary>
    /// <returns>The backends.</returns>
    internal static IEnumerable<BakeTarget> All() => [BakeTarget.Direct3D11, BakeTarget.Direct3D12];

    /// <summary>Makes a backend.</summary>
    /// <param name="target">Which.</param>
    /// <returns>The backend.</returns>
    internal static IRenderBackend Create(BakeTarget target) =>
        target == BakeTarget.Direct3D11 ? new Direct3DRenderBackend() : new Direct3D12RenderBackend();
}
