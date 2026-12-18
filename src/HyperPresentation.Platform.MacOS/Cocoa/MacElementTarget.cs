// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.Versioning;

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>The node an accessibility element stands for, and the bridge that serves it.</summary>
/// <param name="Bridge">The bridge.</param>
/// <param name="Id">The node's number.</param>
[DebuggerDisplay("MacElementTarget: {Id}")]
[SupportedOSPlatform("macos26.0")]
internal sealed record MacElementTarget(MacAccessibilityBridge Bridge, int Id);
