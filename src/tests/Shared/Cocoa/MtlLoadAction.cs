// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Testing.Cocoa;

/// <summary>What a pass does with a texture first. The values are Apple's, from the SDK's headers.</summary>
internal enum MtlLoadAction : long
{
    /// <summary><c>DontCare</c>.</summary>
    DontCare = 0,

    /// <summary><c>Load</c>.</summary>
    Load = 1,

    /// <summary><c>Clear</c>.</summary>
    Clear = 2,
}
