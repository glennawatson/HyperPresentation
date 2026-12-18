// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;

namespace HyperPresentation.Testing.Cocoa;

/// <summary>The modifier keys of an event. The values are Apple's, from the SDK's headers.</summary>
[Flags]
internal enum NSEventModifierMask : long
{
    /// <summary><c>None</c>.</summary>
    None = 0,

    /// <summary><c>CommandKeyMask</c>.</summary>
    CommandKeyMask = 1 << 20,
}
