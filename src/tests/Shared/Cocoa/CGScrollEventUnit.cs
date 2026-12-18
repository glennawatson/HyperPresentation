// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Testing.Cocoa;

/// <summary>The units of a scroll. The values are Apple's, from the SDK's headers.</summary>
internal enum CGScrollEventUnit : long
{
    /// <summary><c>Pixel</c>.</summary>
    Pixel = 0,

    /// <summary><c>Line</c>.</summary>
    Line = 1,
}
