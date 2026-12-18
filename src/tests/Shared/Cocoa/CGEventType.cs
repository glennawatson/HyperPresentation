// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Testing.Cocoa;

/// <summary>The kinds of Core Graphics event the tests make. The values are Apple's, from the SDK's headers.</summary>
internal enum CGEventType : long
{
    /// <summary><c>Null</c>.</summary>
    Null = 0,

    /// <summary><c>OtherMouseDown</c>.</summary>
    OtherMouseDown = 25,

    /// <summary><c>OtherMouseUp</c>.</summary>
    OtherMouseUp = 26,
}
