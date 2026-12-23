// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Windowing.Rendering;

/// <summary>The ways a platform layer can put page tiles on screen.</summary>
public enum RenderBackendKind
{
    /// <summary>Managed pixel buffers copied to the window by the operating system. Works everywhere.</summary>
    Cpu = 0,

    /// <summary>Direct3D 11 on Windows.</summary>
    Direct3D11 = 1,

    /// <summary>Metal on macOS.</summary>
    Metal = 2,

    /// <summary>Vulkan on Linux and Windows.</summary>
    Vulkan = 3,

    /// <summary>Direct3D 12 on Windows.</summary>
    Direct3D12 = 5,

    /// <summary>WebGL 2 in a browser.</summary>
    WebGl = 6,

    /// <summary>WebGPU in a browser.</summary>
    WebGpu = 7,
}
