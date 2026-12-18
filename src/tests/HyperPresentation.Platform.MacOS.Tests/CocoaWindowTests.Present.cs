// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Platform.MacOS.Cocoa;
using HyperPresentation.Rendering.Metal.ObjectiveC;
using HyperPresentation.Testing.Cocoa;

namespace HyperPresentation.Platform.MacOS.Tests;

/// <summary>When a Cocoa window shows a CPU frame.</summary>
public sealed partial class CocoaWindowTests
{
    /// <summary>A frame is shown only by an open window with a layer, and only when it has pixels.</summary>
    /// <param name="disposed">Not 0 once the window is disposed.</param>
    /// <param name="width">The frame width.</param>
    /// <param name="hasLayer">Whether the window has a layer.</param>
    /// <param name="expected">Whether the frame is shown.</param>
    /// <returns>A task.</returns>
    [Test]
    [Arguments(0, 8, true, true)]
    [Arguments(1, 8, true, false)]
    [Arguments(0, 0, true, false)]
    [Arguments(0, 8, false, false)]
    public async Task FramesShowOnlyWhenTheWindowCanShowThem(int disposed, int width, bool hasLayer, bool expected)
    {
        using var layer = hasLayer ? new CALayer() : null;

        var shown = layer is null ? ObjectiveCObject.None : layer.Object;

        await Assert.That(CocoaWindow.CanPresent(disposed, new(width, width), shown)).IsEqualTo(expected);
    }
}
