// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>AppKit's <c>NSWindowStyleMask</c> flags the window uses. The values are Apple's, checked by the macOS tests against the SDK's header values.</summary>
[Flags]
[SupportedOSPlatform("macos26.0")]
public enum CocoaWindowStyle
{
    /// <summary>No title bar and no frame.</summary>
    None = 0,

    /// <summary>A title bar.</summary>
    Titled = 1 << 0,

    /// <summary>A close button.</summary>
    Closable = 1 << 1,

    /// <summary>A minimise button.</summary>
    Miniaturizable = 1 << 2,

    /// <summary>A frame the user can drag to resize.</summary>
    Resizable = 1 << 3,
}
