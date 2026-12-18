// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Platform.MacOS.Cocoa;
using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Platform.MacOS.Tests;

/// <summary>The turn from screen pixels to Cocoa screen points.</summary>
public sealed class ScreenFrameTests
{
    /// <summary>Pixels measured from the top left become points measured from the bottom left.</summary>
    /// <param name="scale">Device pixels per point.</param>
    /// <param name="screenHeight">The screen height in points.</param>
    /// <param name="bounds">The left, top, width and height in pixels.</param>
    /// <param name="expected">The left, bottom, width and height in points.</param>
    /// <returns>A task.</returns>
    [Test]
    [Arguments(2.0, 1000.0, new[] { 20, 40, 100, 60 }, new[] { 10.0, 950.0, 50.0, 30.0 })]
    [Arguments(1.0, 800.0, new[] { 0, 0, 10, 10 }, new[] { 0.0, 790.0, 10.0, 10.0 })]
    public async Task BoundsFlipAndScale(double scale, double screenHeight, int[] bounds, double[] expected)
    {
        ScreenFrame frame = new(scale, screenHeight);
        CoreGraphicsRect want = new(expected[0], expected[1], expected[2], expected[3]);

        var rect = frame.ToCocoa(new(bounds[0], bounds[1], bounds[2], bounds[3]));

        await Assert.That(rect).IsEqualTo(want);
    }

    /// <summary>A window on no screen takes the height it is given.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task NoScreenTakesTheGivenHeight()
    {
        const double givenHeight = 640;

        await Assert.That(ScreenFrame.HeightOf(ObjectiveCObject.None, givenHeight)).IsEqualTo(givenHeight);
    }

    /// <summary>The primary display has a height, which is the one every screen coordinate is flipped by.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task PrimaryDisplay_HasAHeight()
    {
        CocoaFrameworks.Load();
        var height = await MainThread.RunAsync(static () => ScreenFrame.PrimaryHeight(-1));

        await Assert.That(height).IsGreaterThan(0);
    }
}
