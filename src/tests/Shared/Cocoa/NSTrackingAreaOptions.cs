// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;

namespace HyperPresentation.Testing.Cocoa;

/// <summary>What a tracking area reports. The values are Apple's, from the SDK's headers.</summary>
[Flags]
internal enum NSTrackingAreaOptions : long
{
    /// <summary><c>None</c>.</summary>
    None = 0,

    /// <summary><c>MouseEnteredAndExited</c>.</summary>
    MouseEnteredAndExited = 1 << 0,

    /// <summary><c>ActiveAlways</c>.</summary>
    ActiveAlways = 1 << 7,

    /// <summary><c>InVisibleRect</c>.</summary>
    InVisibleRect = 1 << 9,
}
