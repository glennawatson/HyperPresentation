// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Testing.Cocoa;

/// <summary>The styles of an alert. The values are Apple's, from the SDK's headers.</summary>
internal enum NSAlertStyle : long
{
    /// <summary><c>Warning</c>.</summary>
    Warning = 0,

    /// <summary><c>Informational</c>.</summary>
    Informational = 1,

    /// <summary><c>Critical</c>.</summary>
    Critical = 2,
}
