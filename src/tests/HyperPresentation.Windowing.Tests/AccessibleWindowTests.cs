// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks the pairing of a window with its accessibility bridge, which are made and disposed together.</summary>
public sealed class AccessibleWindowTests
{
    /// <summary>Verifies that a missing window or bridge is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Constructor_RefusesMissingParts()
    {
        using var window = new StubPlatformWindow();
        using var bridge = new RecordingAccessibilityBridge();

        await Assert.That(() => new AccessibleWindow(null!, bridge)).Throws<ArgumentNullException>();
        await Assert.That(() => new AccessibleWindow(window, null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that the parts are kept, and disposing the pair disposes both.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_DisposesTheWindowAndTheBridge()
    {
        var window = new StubPlatformWindow();
        var bridge = new RecordingAccessibilityBridge();
        var pair = new AccessibleWindow(window, bridge);

        var kept = ReferenceEquals(pair.Window, window) && ReferenceEquals(pair.Accessibility, bridge);
        pair.Dispose();

        await Assert.That(kept).IsTrue();
        await Assert.That(window.Disposed).IsTrue();
        await Assert.That(bridge.Disposed).IsTrue();
    }
}
