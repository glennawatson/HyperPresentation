// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Rendering.Metal.Interop;

/// <summary>Metal's <c>MTLPixelFormat</c> values this backend uses. The values are Apple's, checked by the macOS tests against the SDK's header values.</summary>
public enum MetalPixelFormat
{
    /// <summary>No format.</summary>
    Invalid = 0,

    /// <summary>Four 8 bit channels in blue, green, red, alpha order, normalized to 0 to 1.</summary>
    Bgra8Unorm = 80,
}
