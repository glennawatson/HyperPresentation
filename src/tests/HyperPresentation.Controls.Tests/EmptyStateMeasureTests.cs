// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Painting;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks an empty state measures wide enough for its picture.</summary>
public sealed class EmptyStateMeasureTests
{
    /// <summary>The widths of the picture, in icon sizes, an empty state draws.</summary>
    private const int PictureIcons = 3;

    /// <summary>Verifies that an empty state with no text is still as wide as its picture and both margins.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MeasureEmpty_NoText_HoldsThePictureBetweenTheMargins()
    {
        using var frame = new CpuFrame(1, 1);
        var look = TestLook.For(frame.Shapes);
        var metrics = look.Metrics;

        var size = FeedbackPainter.MeasureEmpty(look, string.Empty, string.Empty);

        await Assert.That(size.Width).IsGreaterThanOrEqualTo((metrics.IconSize * PictureIcons) + metrics.Margin + metrics.Margin);
    }
}
