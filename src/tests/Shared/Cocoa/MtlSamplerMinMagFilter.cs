// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Testing.Cocoa;

/// <summary>How a texture is sampled. The values are Apple's, from the SDK's headers.</summary>
internal enum MtlSamplerMinMagFilter : long
{
    /// <summary><c>Nearest</c>.</summary>
    Nearest = 0,

    /// <summary><c>Linear</c>.</summary>
    Linear = 1,
}
