// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Theming;

namespace HyperPresentation.Controls.Painting;

/// <summary>
/// Derives the colours of a control in a state from a KDE palette, the way Breeze does: outlines mixed from a set's text into
/// its background, the hover decoration on the control under the pointer, the focus decoration on the one the keyboard is on and
/// in a pressed or checked fill. A disabled control fades towards its background and keeps its shape, so the layout never jumps.
/// </summary>
public static class Shades
{
    /// <summary>How much text is mixed into a background for an outline.</summary>
    internal const double OutlineMix = 0.16;

    /// <summary>How much text is mixed into a background for a frame or separator line.</summary>
    internal const double FrameMix = 0.12;

    /// <summary>How much of the hover decoration washes a control under the pointer.</summary>
    internal const double HoverMix = 0.08;

    /// <summary>How much of the focus decoration fills a pressed control.</summary>
    internal const double PressMix = 0.2;

    /// <summary>How much of the focus decoration tints the default button.</summary>
    internal const double DefaultMix = 0.1;

    /// <summary>How much text is mixed into a background for a groove.</summary>
    internal const double GrooveMix = 0.12;

    /// <summary>How much a disabled control fades towards its background.</summary>
    internal const double DisabledMix = 0.55;

    /// <summary>The alpha of the highlight behind a menu row or list row under the pointer.</summary>
    internal const double RowHighlightAlpha = 0.16;

    /// <summary>The alpha of the wash over the window behind a dialog.</summary>
    internal const double ScrimAlpha = 0.18;

    /// <summary>The alpha of the shadow under a menu or tool tip at its darkest.</summary>
    internal const double ShadowAlpha = 0.16;

    /// <summary>Gets the colours of a push button, combo box or slider handle.</summary>
    /// <param name="look">The look.</param>
    /// <param name="state">The state.</param>
    /// <returns>The colours.</returns>
    public static FrameColors Button(ControlLook look, ControlState state)
    {
        ArgumentNullException.ThrowIfNull(look);
        var set = look.Palette.Button;
        var metrics = look.Metrics;
        var fill = set.Background;
        var outline = ColorMath.Mix(set.Background, set.Foreground, OutlineMix);
        var line = metrics.Line;
        if (Has(state, ControlState.Disabled))
        {
            return Faded(new(fill, outline, line, set.InactiveForeground), look.Palette.Window.Background);
        }

        if (Has(state, ControlState.Default))
        {
            fill = ColorMath.Mix(fill, set.FocusDecoration, DefaultMix);
            outline = ColorMath.Mix(outline, set.FocusDecoration, Ink.Half);
        }

        if (Has(state, ControlState.Pressed) || Has(state, ControlState.Checked))
        {
            fill = ColorMath.Mix(set.Background, set.FocusDecoration, PressMix);
            outline = set.FocusDecoration;
        }
        else if (Has(state, ControlState.Hovered))
        {
            // Pointing lights the outline only part way, so moving the pointer over a window never flashes.
            fill = ColorMath.Mix(fill, set.HoverDecoration, HoverMix);
            outline = ColorMath.Mix(outline, set.HoverDecoration, Ink.Half);
        }

        return Focused(new(fill, outline, line, set.Foreground), state, set.FocusDecoration, metrics.FocusLine);
    }

    /// <summary>Gets the colours of a flat tool button, which shows a frame only when pointed at, pressed or checked.</summary>
    /// <param name="look">The look.</param>
    /// <param name="state">The state.</param>
    /// <returns>The colours; the fill and outline are clear at rest.</returns>
    public static FrameColors ToolButton(ControlLook look, ControlState state)
    {
        ArgumentNullException.ThrowIfNull(look);
        var set = look.Palette.Button;
        if (Has(state, ControlState.Disabled))
        {
            return new(0, 0, 0, Fade(set.InactiveForeground, look.Palette.Header.Background));
        }

        var active = Has(state, ControlState.Pressed) || Has(state, ControlState.Checked) || Has(state, ControlState.Hovered);
        return active || Has(state, ControlState.Focused) ? Button(look, state) : new(0, 0, 0, set.Foreground);
    }

    /// <summary>Gets the colours of a text field, list or other view.</summary>
    /// <param name="look">The look.</param>
    /// <param name="state">The state.</param>
    /// <returns>The colours.</returns>
    public static FrameColors View(ControlLook look, ControlState state)
    {
        ArgumentNullException.ThrowIfNull(look);
        var set = look.Palette.View;
        var outline = ColorMath.Mix(set.Background, set.Foreground, OutlineMix);
        if (Has(state, ControlState.Disabled))
        {
            return Faded(new(set.Background, outline, look.Metrics.Line, set.InactiveForeground), look.Palette.Window.Background);
        }

        if (Has(state, ControlState.Hovered))
        {
            outline = ColorMath.Mix(outline, set.HoverDecoration, Ink.Half);
        }

        // An invalid field keeps its warning outline while focused, so the problem stays in sight.
        var fill = Has(state, ControlState.ReadOnly) ? look.Palette.Window.Background : set.Background;
        return Has(state, ControlState.Invalid)
            ? new(fill, set.NegativeForeground, look.Metrics.FocusLine, set.Foreground)
            : Focused(new(fill, outline, look.Metrics.Line, set.Foreground), state, set.FocusDecoration, look.Metrics.FocusLine);
    }

    /// <summary>Gets the colours of the box of a check box or the circle of a radio button.</summary>
    /// <param name="look">The look.</param>
    /// <param name="state">The state.</param>
    /// <returns>The colours; the text is the colour of the mark inside.</returns>
    public static FrameColors Check(ControlLook look, ControlState state)
    {
        ArgumentNullException.ThrowIfNull(look);
        var on = Has(state, ControlState.Checked) || Has(state, ControlState.Mixed);
        var selection = look.Palette.Selection;
        var view = View(look, state & ~ControlState.Focused);
        var colors = on ? view with { Fill = selection.Background, Outline = selection.Background, Text = selection.Foreground } : view;
        if (Has(state, ControlState.Disabled))
        {
            return on ? Faded(colors, look.Palette.Window.Background) : colors;
        }

        if (on && Has(state, ControlState.Hovered))
        {
            colors = colors with { Outline = look.Palette.View.HoverDecoration };
        }

        return Focused(colors, state, look.Palette.View.FocusDecoration, look.Metrics.FocusLine);
    }

    /// <summary>Gets the colour of a thin line that separates or frames, on a colour set's background.</summary>
    /// <param name="set">The set.</param>
    /// <returns>The colour.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static uint Separator(in ColorSet set) => ColorMath.Mix(set.Background, set.Foreground, FrameMix);

    /// <summary>Gets the colour of a groove: a slider's track, a progress bar's empty part, a scroll bar's track.</summary>
    /// <param name="set">The set the groove stands on.</param>
    /// <returns>The colour.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static uint Groove(in ColorSet set) => ColorMath.Mix(set.Background, set.Foreground, GrooveMix);

    /// <summary>Gets the colour of a soft shadow for a palette: darker on a dark desktop, so it still shows.</summary>
    /// <param name="palette">The palette.</param>
    /// <returns>The shadow at its darkest.</returns>
    public static uint Shadow(ControlPalette palette)
    {
        ArgumentNullException.ThrowIfNull(palette);
        return ColorMath.WithAlpha(ColorMath.Opaque, palette.IsDark ? ShadowAlpha + ShadowAlpha : ShadowAlpha);
    }

    /// <summary>Gets the wash over the window behind a dialog: enough to set the dialog apart, light enough that the window still reads.</summary>
    /// <param name="palette">The palette.</param>
    /// <returns>The wash.</returns>
    public static uint Scrim(ControlPalette palette)
    {
        ArgumentNullException.ThrowIfNull(palette);
        return ColorMath.WithAlpha(ColorMath.Opaque, palette.IsDark ? ScrimAlpha + ScrimAlpha : ScrimAlpha);
    }

    /// <summary>Gets whether a state holds a flag.</summary>
    /// <param name="state">The state.</param>
    /// <param name="flag">The flag.</param>
    /// <returns><see langword="true"/> when the flag is set.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool Has(ControlState state, ControlState flag) => (state & flag) != 0;

    /// <summary>Fades a colour towards a background for a disabled control.</summary>
    /// <param name="argb">The colour.</param>
    /// <param name="background">The background.</param>
    /// <returns>The faded colour.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static uint Fade(uint argb, uint background) => ColorMath.Mix(argb, background, DisabledMix);

    /// <summary>Fades every colour of a frame, the text less, so it stays legible.</summary>
    /// <param name="colors">The colours.</param>
    /// <param name="background">The background.</param>
    /// <returns>The faded colours.</returns>
    private static FrameColors Faded(in FrameColors colors, uint background) =>
        new(Fade(colors.Fill, background), Fade(colors.Outline, background), colors.Line, colors.Text);

    /// <summary>Puts the focus ring on a frame the keyboard is on: the outline in the focus colour at the focus thickness.</summary>
    /// <param name="colors">The colours at rest.</param>
    /// <param name="state">The state.</param>
    /// <param name="focus">The focus colour.</param>
    /// <param name="line">The focus thickness.</param>
    /// <returns>The colours.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static FrameColors Focused(in FrameColors colors, ControlState state, uint focus, int line) =>
        Has(state, ControlState.Focused) ? colors with { Outline = focus, Line = Math.Max(colors.Line, line) } : colors;
}
