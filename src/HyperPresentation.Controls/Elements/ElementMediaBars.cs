// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Elements;

/// <summary>Measures, draws, drives and names the seek bar of a <see cref="MediaBar"/>, and gives the bar its role.</summary>
public static class ElementMediaBars
{
    /// <summary>Measures a seek bar: as a slider.</summary>
    /// <param name="look">The look.</param>
    /// <returns>The size.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ControlSize MeasureSeek(ControlLook look) => SliderPainter.Measure(look);

    /// <summary>Gets the role of a media bar: a tool bar.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The role, or <see langword="null"/> for another kind.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static AccessibleRole? RoleOf(IElement element) => element is MediaBar ? AccessibleRole.ToolBar : null;

    /// <summary>
    /// Gets what a reader watches on a seek bar to know when to speak: it changes on play and pause and on a seek the user makes, and
    /// not while the playing clock moves the position.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>The token, or <see langword="null"/> for any other element.</returns>
    public static object? ValueOf(IElement element) => element is Canvas { Parent: MediaBar bar } canvas && bar.IsSeek(canvas) ? bar.Announcement : null;

    /// <summary>Gets what a reader is told of a seek bar when it asks: the time in words, such as "1 minute 23 seconds of 4 minutes 56 seconds".</summary>
    /// <param name="element">The element.</param>
    /// <returns>The words, or <see langword="null"/> for any other element.</returns>
    public static string? DescriptionOf(IElement element) => element is Canvas { Parent: MediaBar bar } canvas && bar.IsSeek(canvas) ? bar.SpokenTime : null;

    /// <summary>Draws a seek bar as a slider: the groove filled to the position, and a handle.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="bar">The media bar.</param>
    /// <param name="frame">Where and when the seek bar is drawn.</param>
    public static void Paint(IFramePass pass, MediaBar bar, in CanvasFrame frame)
    {
        var state = ControlState.None;
        if (!ElementInput.IsUsable(bar))
        {
            state |= ControlState.Disabled;
        }
        else if (bar.IsSeeking)
        {
            state |= ControlState.Pressed;
        }

        if (frame.HasKeyboard)
        {
            state |= ControlState.Focused;
        }

        SliderPainter.Draw(pass, frame.Look, frame.Bounds, bar.Fraction, state);
    }

    /// <summary>Seeks to a press on the bar.</summary>
    /// <param name="bar">The media bar.</param>
    /// <param name="look">The look of the last frame, or <see langword="null"/> before the first.</param>
    /// <param name="pointer">The pointer.</param>
    /// <param name="bounds">The seek bar's box.</param>
    /// <returns><see langword="true"/> when the bar used the press.</returns>
    public static bool PointerDown(MediaBar bar, ControlLook? look, in PointerInput pointer, in LayoutRect bounds) =>
        (pointer.Buttons & PointerButtons.Left) != 0 && Press(bar, look, pointer.X, bounds);

    /// <summary>Follows the pointer while the bar is held.</summary>
    /// <param name="bar">The media bar.</param>
    /// <param name="look">The look of the last frame, or <see langword="null"/> before the first.</param>
    /// <param name="pointer">The pointer.</param>
    /// <param name="bounds">The seek bar's box.</param>
    /// <returns><see langword="true"/> when the bar followed the pointer.</returns>
    public static bool PointerMoved(MediaBar bar, ControlLook? look, in PointerInput pointer, in LayoutRect bounds) =>
        bar.IsSeeking && look is not null && Drag(bar, look, pointer, bounds);

    /// <summary>Lets go of the bar when the button comes up.</summary>
    /// <param name="bar">The media bar.</param>
    /// <returns><see langword="true"/> when the bar was held.</returns>
    public static bool PointerUp(MediaBar bar)
    {
        var held = bar.IsSeeking;
        bar.IsSeeking = false;
        return held;
    }

    /// <summary>Lets a media bar use a key: Space plays or pauses; Left and Right seek by the step, Home and End go to the ends.</summary>
    /// <param name="bar">The media bar.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    public static bool Key(MediaBar bar, Key key)
    {
        if (key == Core.Input.Key.Space)
        {
            bar.Toggle();
            return true;
        }

        if (!bar.CanSeek)
        {
            return false;
        }

        TimeSpan? target = key switch
        {
            Core.Input.Key.Right => MediaTimes.Moved(bar.Position, bar.Duration, bar.EffectiveStep()),
            Core.Input.Key.Left => MediaTimes.Moved(bar.Position, bar.Duration, -bar.EffectiveStep()),
            Core.Input.Key.Home => TimeSpan.Zero,
            Core.Input.Key.End => bar.Duration,
            _ => null,
        };
        if (target is not { } chosen)
        {
            return false;
        }

        bar.Seek(chosen);
        return true;
    }

    /// <summary>Starts a seek at a press on the bar.</summary>
    /// <param name="bar">The media bar.</param>
    /// <param name="look">The look of the last frame.</param>
    /// <param name="x">The press's x.</param>
    /// <param name="bounds">The seek bar's box.</param>
    /// <returns><see langword="true"/> when the press seeks: the duration is known and a frame has been drawn.</returns>
    private static bool Press(MediaBar bar, ControlLook? look, int x, in LayoutRect bounds)
    {
        if (look is null || !bar.CanSeek)
        {
            return false;
        }

        bar.IsSeeking = true;
        bar.Seek(MediaTimes.Scale(bar.Duration, SliderPainter.FractionAt(look, bounds, x)));
        return true;
    }

    /// <summary>Follows the pointer while the bar is held, and lets go when the button is no longer down.</summary>
    /// <param name="bar">The media bar.</param>
    /// <param name="look">The look of the last frame.</param>
    /// <param name="pointer">The pointer.</param>
    /// <param name="bounds">The seek bar's box.</param>
    /// <returns><see langword="true"/> when the bar followed the pointer.</returns>
    private static bool Drag(MediaBar bar, ControlLook look, in PointerInput pointer, in LayoutRect bounds)
    {
        if ((pointer.Buttons & PointerButtons.Left) == 0)
        {
            bar.IsSeeking = false;
            return false;
        }

        bar.Seek(MediaTimes.Scale(bar.Duration, SliderPainter.FractionAt(look, bounds, pointer.X)));
        return true;
    }
}
