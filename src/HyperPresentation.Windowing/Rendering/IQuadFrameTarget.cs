// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Rendering;

namespace HyperPresentation.Windowing.Rendering;

/// <summary>A backend that draws a frame as batches of quads.</summary>
/// <typeparam name="TTile">The backend's picture on the GPU.</typeparam>
public interface IQuadFrameTarget<TTile>
    where TTile : class, IRenderSurface
{
    /// <summary>Gets the frame's size in pixels.</summary>
    SurfaceSize Size { get; }

    /// <summary>Gets the quads of the frame being drawn.</summary>
    QuadBatcher<TTile> Quads { get; }

    /// <summary>Runs the frame's quads on the GPU and shows it.</summary>
    void Present();
}
