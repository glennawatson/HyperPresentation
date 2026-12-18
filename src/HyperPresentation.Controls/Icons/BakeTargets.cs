// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Icons;

/// <summary>Finds the graphics framework a program runs its icons on.</summary>
public static class BakeTargets
{
    /// <summary>Finds the baked target of a render backend.</summary>
    /// <param name="kind">The backend's kind.</param>
    /// <returns>The framework the backend draws with.</returns>
    public static BakeTarget ForBackend(RenderBackendKind kind) => kind switch
    {
        RenderBackendKind.Direct3D11 => BakeTarget.Direct3D11,
        RenderBackendKind.Direct3D12 => BakeTarget.Direct3D12,
        RenderBackendKind.Metal => BakeTarget.Metal,
        RenderBackendKind.Vulkan => BakeTarget.Vulkan,
        _ => BakeTarget.Cpu,
    };
}
