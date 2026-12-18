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

    /// <summary>Where the narrow toast starts across and down.</summary>
    private const int NarrowX = 10;

    /// <summary>The width of a toast too narrow for its action.</summary>
    private const int NarrowWidth = 20;

    /// <summary>The height of a toast too narrow for its action.</summary>
    private const int NarrowHeight = 40;

    /// <summary>The characters of an action label too wide for any toast here.</summary>
    private const int WideLabel = 50;

    /// <summary>The label of the toast's action.</summary>
    private const string Action = "Undo";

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

    /// <summary>Verifies a toast with an action is wider than the same toast without one, and still fits in the window.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Bounds_WithAnAction_AreWider()
    {
        using var frame = new CpuFrame(FrameWidth, FrameHeight);
        var look = TestLook.For(frame.Shapes);
        var window = new LayoutRect(0, 0, FrameWidth, FrameHeight);

        var plain = ToastPainter.Bounds(look, in window, Text);
        var withAction = ToastPainter.Bounds(look, in window, Text, Action);

        await Assert.That(withAction.Width).IsGreaterThan(plain.Width);
        await Assert.That(withAction.Right).IsLessThanOrEqualTo(FrameWidth);
        await Assert.That(ToastPainter.Bounds(look, in window, Text, string.Empty)).IsEqualTo(plain);
    }

    /// <summary>Verifies the action's box is at the right end of the toast, inside it and centred across its height.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ActionBounds_SitAtTheRightEndInsideTheToast()
    {
        using var frame = new CpuFrame(FrameWidth, FrameHeight);
        var look = TestLook.For(frame.Shapes);
        var bounds = ToastPainter.Bounds(look, new(0, 0, FrameWidth, FrameHeight), Text, Action);

        var action = ToastPainter.ActionBounds(look, in bounds, Action);

        await Assert.That(action.Right).IsEqualTo(bounds.Right - look.Metrics.Padding);
        await Assert.That(action.X).IsGreaterThan(bounds.X);
        await Assert.That(action.Y).IsGreaterThanOrEqualTo(bounds.Y);
        await Assert.That(action.Bottom).IsLessThanOrEqualTo(bounds.Bottom);
    }

    /// <summary>Verifies an action wider than its toast is cut to fit inside it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ActionBounds_TooWide_AreCutToTheToast()
    {
        using var frame = new CpuFrame(FrameWidth, FrameHeight);
        var look = TestLook.For(frame.Shapes);
        LayoutRect bounds = new(NarrowX, NarrowX, NarrowWidth, NarrowHeight);

        var action = ToastPainter.ActionBounds(look, in bounds, new('W', WideLabel));

        await Assert.That(action.X).IsGreaterThanOrEqualTo(bounds.X);
        await Assert.That(action.Width).IsLessThanOrEqualTo(bounds.Width);
    }

    /// <summary>Verifies the action is drawn in the palette's link colour, and in the active colour while pressed.</summary>
    /// <param name="pressed">Whether the action is pressed.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Draw_WithAnAction_UsesTheLinkColours(bool pressed)
    {
        using var frame = new CpuFrame(FrameWidth, FrameHeight);
        var look = TestLook.For(frame.Shapes);
        var bounds = ToastPainter.Bounds(look, new(0, 0, FrameWidth, FrameHeight), Text, Action);
        var state = pressed ? ControlState.Pressed : ControlState.None;
        using (var pass = frame.Backend.BeginFrame())
        {
            ToastPainter.Draw(pass, look, in bounds, Text, (int)InfoKind.Success, Action, state);
        }

        var area = ToastPainter.ActionBounds(look, in bounds, Action);
        var ink = pressed ? look.Palette.Window.ActiveForeground : look.Palette.Window.LinkForeground;
        var found = false;
        for (var y = (int)area.Y; y < (int)area.Bottom && !found; y++)
        {
            for (var x = (int)area.X; x < (int)area.Right && !found; x++)
            {
                found = frame.Pixel(x, y) == (ink | Opaque);
            }
        }

        await Assert.That(found).IsTrue();
    }

    /// <summary>Verifies a toast with no action draws no link colour.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Draw_WithoutAnAction_DrawsNoLink()
    {
        using var frame = new CpuFrame(FrameWidth, FrameHeight);
        var look = TestLook.For(frame.Shapes);
        var bounds = ToastPainter.Bounds(look, new(0, 0, FrameWidth, FrameHeight), Text);
        using (var pass = frame.Backend.BeginFrame())
        {
            ToastPainter.Draw(pass, look, in bounds, Text, (int)InfoKind.Success);
        }

        var found = false;
        for (var y = (int)bounds.Y; y < (int)bounds.Bottom && !found; y++)
        {
            for (var x = (int)bounds.X; x < (int)bounds.Right && !found; x++)
            {
                found = frame.Pixel(x, y) == (look.Palette.Window.LinkForeground | Opaque);
            }
        }

        await Assert.That(found).IsFalse();
    }
}
