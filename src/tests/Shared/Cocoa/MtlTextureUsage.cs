// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;

namespace HyperPresentation.Testing.Cocoa;

/// <summary>What a texture is used for. The values are Apple's, from the SDK's headers.</summary>
[Flags]
internal enum MtlTextureUsage : long
{
    /// <summary><c>Unknown</c>.</summary>
    Unknown = 0,

    /// <summary><c>ShaderRead</c>.</summary>
    ShaderRead = 1 << 0,

    /// <summary><c>RenderTarget</c>.</summary>
    RenderTarget = 1 << 2,
}
