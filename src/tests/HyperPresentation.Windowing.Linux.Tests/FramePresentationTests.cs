// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Platform.Linux;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Decides whether a Linux window hands a drawn frame to the display server.</summary>
public sealed class FramePresentationTests
{
    /// <summary>The width of a frame with a size.</summary>
    private const int Width = 640;

    /// <summary>The height of every frame.</summary>
    private const int Height = 480;

    /// <summary>Verifies a frame is shown only by a window that is open, on a connection that takes requests, and with a size.</summary>
    /// <param name="disposed">Whether the window is disposed.</param>
    /// <param name="canSend">Whether the connection takes requests.</param>
    /// <param name="width">The width of the frame.</param>
    /// <param name="expected">Whether the frame can be shown.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false, true, Width, true)]
    [Arguments(true, true, Width, false)]
    [Arguments(false, false, Width, false)]
    [Arguments(false, true, 0, false)]
    public async Task CanPresent_NeedsAnOpenWindowAConnectionAndASize(bool disposed, bool canSend, int width, bool expected) =>
        await Assert.That(FramePresentation.CanPresent(disposed, canSend, new(width, Height))).IsEqualTo(expected);
}
