// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Rendering;

namespace HyperPresentation.Rendering.Cpu;

/// <summary>
/// A surface of a GPU backend, which keeps its pixels in memory. The CPU backend draws from them, so that a surface factory an
/// app kept still works after its window falls back to the CPU.
/// </summary>
public interface IPixelBackedSurface : IRenderSurface
{
    /// <summary>Gets the surface's pixels.</summary>
    CpuPixelSurface PixelStore { get; }
}
