// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;

namespace HyperPresentation.Testing.Cocoa;

/// <summary>The parts of a window. The values are Apple's, from the SDK's headers.</summary>
[Flags]
internal enum NSWindowStyle : long
{
    /// <summary><c>Borderless</c>.</summary>
    Borderless = 0,

    /// <summary><c>Titled</c>.</summary>
    Titled = 1 << 0,

    /// <summary><c>Closable</c>.</summary>
    Closable = 1 << 1,

    /// <summary><c>Miniaturizable</c>.</summary>
    Miniaturizable = 1 << 2,

    /// <summary><c>Resizable</c>.</summary>
    Resizable = 1 << 3,
}
