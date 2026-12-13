// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Platform.MacOS.Cocoa;
using HyperPresentation.Rendering.Metal;
using HyperPresentation.Testing;

namespace HyperPresentation.Platform.MacOS.Tests;

/// <summary>Why each public type of the macOS platform and Metal libraries is left to tests that drive AppKit and Metal.</summary>
[NativeApiLedger(typeof(MacOSPlatform))]
[NativeApiLedger(typeof(MetalRenderBackend))]
[FuzzedElsewhere(typeof(CocoaWindow), $"{OpensWindows}; CocoaWindowTests drives one through CocoaWindowRun.")]
[FuzzedElsewhere(typeof(MacAccessibilityBridge), "Answers VoiceOver through AppKit; MacAccessibilityBridgeTests and CocoaWindowRun drive it.")]
[FuzzedElsewhere(typeof(MacOSPlatform), $"{OpensWindows}; CocoaWindowTests opens them through CocoaWindowRun.")]
[FuzzedElsewhere(typeof(MetalRenderBackend), "Renders through a Metal device; MetalRenderBackendTests checks its draws against the CPU backend.")]
internal static partial class MacLedger
{
    /// <summary>Why a type that opens windows is not fuzzed.</summary>
    private const string OpensWindows = "Opens AppKit windows on the Mac running the tests";
}
