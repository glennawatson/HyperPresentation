// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.Versioning;
using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>What the menu bar does for each call AppKit makes to its <see cref="CocoaMenuTarget"/>.</summary>
/// <param name="Fill">Fills a menu just before it opens.</param>
/// <param name="Choose">Runs the item with a tag.</param>
/// <param name="Quit">Asks the window to close.</param>
/// <param name="Fail">Keeps an exception one of the others threw, to throw it later from managed code, as it cannot leave a call AppKit made.</param>
[DebuggerDisplay("CocoaMenuActions")]
[SupportedOSPlatform("macos26.0")]
public sealed record CocoaMenuActions(Action<ObjectiveCObject> Fill, Action<nint> Choose, Action Quit, Action<Exception> Fail);
