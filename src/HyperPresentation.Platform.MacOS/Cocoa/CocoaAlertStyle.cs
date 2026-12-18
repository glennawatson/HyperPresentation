// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>AppKit's <c>NSAlertStyle</c>. The values are Apple's, checked by the macOS tests against the SDK's header values.</summary>
[SupportedOSPlatform("macos26.0")]
public enum CocoaAlertStyle
{
    /// <summary>A warning, shown with the app icon.</summary>
    Warning = 0,

    /// <summary>Information, shown with the app icon.</summary>
    Informational = 1,

    /// <summary>A serious problem, shown with a caution sign.</summary>
    Critical = 2,
}
