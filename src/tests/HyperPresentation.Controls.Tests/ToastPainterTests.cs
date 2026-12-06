// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that a toast's mark takes its kind's colour.</summary>
public sealed class ToastPainterTests
{
    /// <summary>The frame's width.</summary>
    private const int FrameWidth = 320;

    /// <summary>The frame's height.</summary>
    private const int FrameHeight = 120;

    /// <summary>The toast's text.</summary>
    private const string Text = "Saved";

    /// <summary>The bits that make a colour opaque.</summary>
    private const uint Opaque = 0xFF000000U;

    /// <summary>Verifies each kind draws its mark in the palette colour for that kind, with information in the accent.</summary>
    /// <param name="kind">The toast's kind.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(InfoKind.Information)]
    [Arguments(InfoKind.Success)]
    [Arguments(InfoKind.Warning)]
    [Arguments(InfoKind.Error)]
    public async Task Draw_MarksEachKindInItsColour(InfoKind kind)
    {
        using var frame = new CpuFrame(FrameWidth, FrameHeight);
        var look = TestLook.For(frame.Shapes);
        var bounds = ToastPainter.Bounds(look, new(0, 0, FrameWidth, FrameHeight), Text);
        using (var pass = frame.Backend.BeginFrame())
        {
            ToastPainter.Draw(pass, look, bounds, Text, (int)kind);
        }

        var metrics = look.Metrics;
        var markX = (int)(bounds.X + metrics.Padding + (metrics.IconSize >> 1));
        var markY = (int)(bounds.Y + (bounds.Height / (1 + 1)));
        var window = look.Palette.Window;
        var expected = kind switch
        {
            InfoKind.Success => window.PositiveForeground,
            InfoKind.Warning => window.NeutralForeground,
            InfoKind.Error => window.NegativeForeground,
            _ => look.Palette.Accent,
        };

        await Assert.That(frame.Pixel(markX, markY)).IsEqualTo(expected | Opaque);
    }
}
