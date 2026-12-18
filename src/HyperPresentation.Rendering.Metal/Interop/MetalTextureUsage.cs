// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Rendering.Metal.Interop;

/// <summary>Metal's <c>MTLTextureUsage</c> flags this backend uses. The values are Apple's, checked by the macOS tests against the SDK's header values.</summary>
[Flags]
public enum MetalTextureUsage
{
    /// <summary>No use stated, which Metal reads as unknown.</summary>
    None = 0,

    /// <summary>Shaders sample the texture.</summary>
    ShaderRead = 1 << 0,

    /// <summary>A render pass draws into the texture.</summary>
    RenderTarget = 1 << 2,
}
