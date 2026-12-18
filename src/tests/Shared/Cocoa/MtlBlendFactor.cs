// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Testing.Cocoa;

/// <summary>Metal's blend factors. The values are Apple's, from the SDK's headers.</summary>
internal enum MtlBlendFactor : long
{
    /// <summary><c>Zero</c>.</summary>
    Zero = 0,

    /// <summary><c>One</c>.</summary>
    One = 1,

    /// <summary><c>OneMinusSourceAlpha</c>.</summary>
    OneMinusSourceAlpha = 5,
}
