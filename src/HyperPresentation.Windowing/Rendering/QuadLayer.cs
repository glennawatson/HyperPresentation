// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Windowing.Rendering;

/// <summary>What a run of quads does to the layer that fades as one.</summary>
public enum QuadLayer
{
    /// <summary>The run draws into whatever is being drawn: the layer when one is open, or else the frame.</summary>
    None = 0,

    /// <summary>A layer opens: the runs after it draw into a transparent target the size of the frame.</summary>
    Begin = 1,

    /// <summary>The layer closes: the run is one quad over the frame that shows the layer at its opacity.</summary>
    End = 2,
}
