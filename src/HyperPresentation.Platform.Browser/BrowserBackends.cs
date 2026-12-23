// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Rendering.Web;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Platform.Browser;

/// <summary>Chooses what draws a canvas: the browser's GPU when it is wanted and there, and otherwise the managed CPU backend.</summary>
public static class BrowserBackends
{
    /// <summary>Makes the backend of a canvas.</summary>
    /// <param name="canvas">The canvas.</param>
    /// <param name="preference">What the app's settings ask for.</param>
    /// <returns>The backend, and whether the GPU was asked for but the browser had none.</returns>
    public static BackendChoice Choose(IBrowserCanvas canvas, RenderBackendPreference preference)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        if (preference == RenderBackendPreference.Cpu)
        {
            return new(new CpuRenderBackend(canvas.Present), FellBack: false);
        }

        // WebGPU is tried only when it is asked for by name: WebGL 2 is in every current browser, and WebGPU is not yet.
        if (preference == RenderBackendPreference.WebGpu && canvas.CreateGpuDevice(RenderBackendKind.WebGpu) is { } modern)
        {
            return new(new WebQuadBackend(modern), FellBack: false);
        }

        return canvas.CreateGpuDevice(RenderBackendKind.WebGl) is { } device
            ? new(new WebQuadBackend(device), FellBack: false)
            : new(new CpuRenderBackend(canvas.Present), FellBack: true);
    }
}
