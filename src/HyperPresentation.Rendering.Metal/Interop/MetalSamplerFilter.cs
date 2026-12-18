// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Rendering.Metal.Interop;

/// <summary>Metal's <c>MTLSamplerMinMagFilter</c>. The values are Apple's, checked by the macOS tests against the SDK's header values.</summary>
public enum MetalSamplerFilter
{
    /// <summary>Picks the nearest texel.</summary>
    Nearest = 0,

    /// <summary>Blends the four nearest texels.</summary>
    Linear = 1,
}
