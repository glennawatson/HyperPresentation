// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>AppKit's <c>NSTrackingAreaOptions</c> flags the window uses. The values are Apple's, checked by the macOS tests against the SDK's header values.</summary>
[Flags]
[SupportedOSPlatform("macos26.0")]
public enum CocoaTrackingAreaOptions
{
    /// <summary>Nothing tracked.</summary>
    None = 0,

    /// <summary>Reports the pointer entering and leaving.</summary>
    MouseEnteredAndExited = 1 << 0,

    /// <summary>Reports whether or not the app is active.</summary>
    ActiveAlways = 1 << 7,

    /// <summary>Follows the view's visible area, ignoring the rectangle given.</summary>
    InVisibleRect = 1 << 9,
}
