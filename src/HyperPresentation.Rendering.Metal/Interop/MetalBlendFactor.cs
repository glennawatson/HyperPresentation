// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Rendering.Metal.Interop;

/// <summary>Metal's <c>MTLBlendFactor</c> values this backend uses. The values are Apple's, checked by the macOS tests against the SDK's header values.</summary>
public enum MetalBlendFactor
{
    /// <summary>Scales the value to nothing.</summary>
    Zero = 0,

    /// <summary>Takes the value as it is.</summary>
    One = 1,

    /// <summary>Scales by one minus the source alpha, which blends premultiplied colour.</summary>
    OneMinusSourceAlpha = 5,
}
