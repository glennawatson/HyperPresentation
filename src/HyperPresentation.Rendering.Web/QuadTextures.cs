// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Rendering.Web;

/// <summary>The texture numbers of an <see cref="IQuadDevice"/> that name no tile.</summary>
public static class QuadTextures
{
    /// <summary>The white texture a solid fill samples, 0. It is also what a tile with no texture yet answers.</summary>
    public static readonly int White;

    /// <summary>The layer that fades as one.</summary>
    public static readonly int Layer = -1;
}
