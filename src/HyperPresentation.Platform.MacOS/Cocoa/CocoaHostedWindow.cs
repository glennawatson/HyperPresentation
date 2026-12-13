// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.Versioning;
using AppKit;
using CoreGraphics;
using Foundation;

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>
/// The native window of a <see cref="CocoaWindow"/>, which knows the window that made it. Every window of the app reads the one
/// application event queue, so an event that belongs to another of the app's windows is handed to that window through this.
/// </summary>
[Register("HyperPresentationHostedWindow")]
[DebuggerDisplay("CocoaHostedWindow: owned {Owner is not null}")]
[SupportedOSPlatform("macos15.0")]
public sealed class CocoaHostedWindow : NSWindow
{
    /// <summary>Initializes a new instance of the <see cref="CocoaHostedWindow"/> class.</summary>
    /// <param name="contentRect">Where the content goes, in screen points.</param>
    /// <param name="style">The window's frame and buttons.</param>
    /// <param name="backing">How the window is buffered.</param>
    /// <param name="defer">Whether making the device window waits until the window is shown.</param>
    public CocoaHostedWindow(CGRect contentRect, NSWindowStyle style, NSBackingStore backing, bool defer)
        : base(contentRect, style, backing, defer)
    {
    }

    /// <summary>Gets or sets the window that reports this native window's events, or <see langword="null"/> once it is disposed.</summary>
    public CocoaWindow? Owner { get; set; }
}
