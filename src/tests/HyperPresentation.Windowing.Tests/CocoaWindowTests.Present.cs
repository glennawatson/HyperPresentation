// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using HyperPresentation.Platform.MacOS.Cocoa;

namespace HyperPresentation.Windowing.Tests;

/// <summary>When a Cocoa window shows a CPU frame. The rule asks nothing of AppKit, so these run on every operating system.</summary>
[SupportedOSPlatform("macos")]
public sealed partial class CocoaWindowTests
{
    /// <summary>A layer as a window holds one.</summary>
    private const ulong Layer = 0x40;

    /// <summary>A frame is shown only by an open window with a layer, and only when it has pixels.</summary>
    /// <param name="disposed">Not 0 once the window is disposed.</param>
    /// <param name="width">The frame width.</param>
    /// <param name="layer">The window's layer.</param>
    /// <param name="expected">Whether the frame is shown.</param>
    /// <returns>A task.</returns>
    [Test]
    [Arguments(0, 8, Layer, true)]
    [Arguments(1, 8, Layer, false)]
    [Arguments(0, 0, Layer, false)]
    [Arguments(0, 8, 0UL, false)]
    public async Task FramesShowOnlyWhenTheWindowCanShowThem(int disposed, int width, ulong layer, bool expected) =>
        await Assert.That(CocoaWindow.CanPresent(disposed, new(width, width), layer)).IsEqualTo(expected);
}
