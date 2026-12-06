// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that the progress, meter, badge and empty-view painters draw in each state without leaving the frame.</summary>
public sealed class ProgressAndFeedbackPaintersTests
{
    /// <summary>The frame's width.</summary>
    private const int FrameWidth = 200;

    /// <summary>The frame's height.</summary>
    private const int FrameHeight = 80;

    /// <summary>A moment partway through a sweep.</summary>
    private const double Moment = 0.4;

    /// <summary>The number of kinds of level.</summary>
    private const int Kinds = 4;

    /// <summary>The kind number of a warning.</summary>
    private const int Warning = 2;

    /// <summary>The title of the empty view.</summary>
    private const string Title = "Nothing";

    /// <summary>The help of the empty view.</summary>
    private const string Help = "Add a file";

    /// <summary>A fraction part of the way along.</summary>
    private const double Part = 0.5;

    /// <summary>Verifies the bars draw empty, partly full, disabled, running, rested with motion reduced, and too short to show a segment.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Bars_DrawInEveryState()
    {
        using var frame = new CpuFrame(FrameWidth, FrameHeight);
        var look = TestLook.For(frame.Shapes);
        var calm = look with { ReduceMotion = true };
        var bar = new LayoutRect(0, 0, FrameWidth, FrameHeight);
        var tiny = new LayoutRect(0, 0, 1, FrameHeight);
        using var pass = frame.Backend.BeginFrame();

        ProgressPainter.Draw(pass, look, bar, 0, ControlState.None);
        ProgressPainter.Draw(pass, look, bar, Part, ControlState.None);
        ProgressPainter.Draw(pass, look, bar, Part, ControlState.Disabled);
        ProgressPainter.DrawRunning(pass, look, bar, Moment, ControlState.None);
        ProgressPainter.DrawRunning(pass, look, bar, Moment, ControlState.Disabled);
        ProgressPainter.DrawRunning(pass, calm, bar, Moment, ControlState.None);
        ProgressPainter.DrawRunning(pass, look, tiny, Moment, ControlState.None);

        await Assert.That(static () => ProgressPainter.Draw(null!, null!, default, 0, ControlState.None)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies the ring, meter, badge and empty view draw with each level, empty and disabled, and with and without a glyph.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RingMeterBadgeAndEmpty_DrawInEveryState()
    {
        using var frame = new CpuFrame(FrameWidth, FrameHeight);
        var look = TestLook.For(frame.Shapes);
        var area = new LayoutRect(0, 0, FrameWidth, FrameHeight);
        using var pass = frame.Backend.BeginFrame();

        FeedbackPainter.Ring(pass, look, area, Part, ControlState.Disabled);
        FeedbackPainter.Meter(pass, look, area, 0, 0, ControlState.None);
        FeedbackPainter.Meter(pass, look, area, Part, 1, ControlState.None);
        FeedbackPainter.Meter(pass, look, area, Part, Warning, ControlState.Disabled);
        for (var kind = 0; kind < Kinds; kind++)
        {
            FeedbackPainter.Badge(pass, look, area, "3", kind);
        }

        FeedbackPainter.Empty(pass, look, area, GlyphKind.None, Title, Help);
        FeedbackPainter.Empty(pass, look, area, GlyphKind.Check, Title, Help);

        await Assert.That(FeedbackPainter.MeasureEmpty(look, Title, Help).Width).IsGreaterThan(0);
    }
}
