// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Testing.Cocoa;

/// <summary>Metal's pixel formats. The values are Apple's, from the SDK's headers.</summary>
internal enum MtlPixelFormat : long
{
    /// <summary><c>Invalid</c>.</summary>
    Invalid = 0,

    /// <summary><c>BGRA8Unorm</c>.</summary>
    BGRA8Unorm = 80,
}
