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
[FuzzedElsewhere(typeof(CocoaHostedWindow), $"{OpensWindows}; every CocoaWindow is one, so CocoaWindowTests and CocoaWindowRun drive it.")]
[FuzzedElsewhere(typeof(MacAccessibilityBridge), "Answers VoiceOver through AppKit; MacAccessibilityBridgeTests and CocoaWindowRun drive it.")]
[FuzzedElsewhere(typeof(MacOSPlatform), $"{OpensWindows}; CocoaWindowTests opens them through CocoaWindowRun.")]
[FuzzedElsewhere(typeof(MetalRenderBackend), "Renders through a Metal device; MetalRenderBackendTests checks its draws against the CPU backend.")]
[FuzzedElsewhere(typeof(MetalFramePass), $"{OnTheGpu}; MetalRenderBackendTests draws every kind of frame through the pass the backend hands out.")]
[FuzzedElsewhere(typeof(MetalDevice), $"{OnTheGpu}; MetalDeviceTests makes, resizes, draws and reads back devices, and checks a missing GPU is refused.")]
[FuzzedElsewhere(typeof(MetalShaderSource), $"{OnTheGpu}; MetalDeviceTests compiles the source into a pipeline and MetalTileSurfaceTests checks its function names.")]
[FuzzedElsewhere(typeof(MetalSurfaceFactory), $"{OnTheGpu}; MetalTileSurfaceTests makes tiles of any size through the factory.")]
[FuzzedElsewhere(typeof(MetalTileSurface), $"{OnTheGpu}; MetalTileSurfaceTests writes, uploads and disposes tiles and checks their textures are retired.")]
[FuzzedElsewhere(typeof(CocoaAlert), $"{OnTheMac}; CocoaAlertTests checks every style, button set and answer, and CocoaWindowRun shows a real alert.")]
[FuzzedElsewhere(typeof(CocoaFilePanel), $"{OnTheMac}; CocoaFilePanelTests checks the paths and extensions it reads, and CocoaWindowRun opens a real panel.")]
[FuzzedElsewhere(typeof(CocoaInput), $"{OnTheMac}; CocoaInputTests checks every key code and modifier flag.")]
[FuzzedElsewhere(typeof(CocoaMenuActions), $"{OnTheMac}; CocoaMenuBarTests drives the actions through the menu bar that makes them.")]
[FuzzedElsewhere(typeof(CocoaMenuBar), $"{OnTheMac}; CocoaMenuBarTests shows, fills, chooses from and quits real menus.")]
[FuzzedElsewhere(typeof(CocoaMenuTarget), $"{OnTheMac}; CocoaMenuBarTests and CocoaWindowRun send it AppKit's delegate calls and item actions.")]
[FuzzedElsewhere(typeof(CocoaPointerChange), $"{OnTheMac}; CocoaWindowTests checks the change of every pointer event type and button.")]
[FuzzedElsewhere(typeof(CocoaShortcut), $"{OnTheMac}; CocoaShortcutTests reads every gesture, empty and unknown ones included.")]
[FuzzedElsewhere(typeof(CocoaText), $"{OnTheMac}; CocoaTextTests reports the text of every kind of character, function keys included.")]
[FuzzedElsewhere(typeof(ScreenFrame), $"{OnTheMac}; ScreenFrameTests turns bounds of any size and scale into Cocoa rectangles, and CocoaWindowRun reads a real window's frame.")]
[FuzzedElsewhere(typeof(MacRoles), $"{OnTheMac}; MacRolesTests checks the AppKit role and subrole of every accessible role.")]
internal static partial class MacLedger
{
    /// <summary>Why a type that opens windows is not fuzzed.</summary>
    private const string OpensWindows = "Opens AppKit windows on the Mac running the tests";

    /// <summary>Why a type that takes AppKit objects or answers AppKit is not fuzzed here.</summary>
    private const string OnTheMac = "Takes or answers AppKit objects, which exist only on a Mac";

    /// <summary>Why a type that draws through Metal is not fuzzed here.</summary>
    private const string OnTheGpu = "Draws through Metal, which needs a Mac's GPU";
}
