// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace HyperPresentation.Controls.Theming;

/// <summary>
/// What a named style changes about an element and everything in it. A member left out keeps the theme's value. A style changes only how
/// controls are drawn, never their size, so setting one moves nothing.
/// </summary>
[DebuggerDisplay("ControlStyle: background {Background}, text {Foreground}, accent {Accent}")]
public sealed record ControlStyle
{
    /// <summary>The contrast text on the accent keeps, the 4.5 to 1 that WCAG asks of text.</summary>
    private const double ReadableRatio = 4.5;

    /// <summary>Gets the background of every surface, as 0xAARRGGBB, or <see langword="null"/> for the theme's.</summary>
    public uint? Background { get; init; }

    /// <summary>Gets the colour of text and of icons without a tone, as 0xAARRGGBB, or <see langword="null"/> for the theme's.</summary>
    public uint? Foreground { get; init; }

    /// <summary>Gets the accent, which checked, focused, pointed at and chosen parts take, as 0xAARRGGBB, or <see langword="null"/> for the theme's.</summary>
    public uint? Accent { get; init; }

    /// <summary>Gets the corner radius of frames in units of the display scale, or <see langword="null"/> for the theme's; 0 is square.</summary>
    public int? Radius { get; init; }

    /// <summary>Makes a palette with this style's colours.</summary>
    /// <param name="palette">The palette to start from.</param>
    /// <returns>The palette.</returns>
    public ControlPalette ApplyTo(ControlPalette palette)
    {
        ArgumentNullException.ThrowIfNull(palette);
        var surface = new SurfaceColors(Background, Foreground);
        var styled = palette with
        {
            Window = surface.ApplyTo(palette.Window),
            Button = surface.ApplyTo(palette.Button),
            View = surface.ApplyTo(palette.View),
            Header = surface.ApplyTo(palette.Header),
        };
        return Accent is { } accent ? WithAccent(styled, accent) : styled;
    }

    /// <summary>Makes sizes with this style's corner radius.</summary>
    /// <param name="metrics">The sizes to start from.</param>
    /// <returns>The sizes.</returns>
    public ControlMetrics ApplyTo(in ControlMetrics metrics)
    {
        if (Radius is not { } units)
        {
            return metrics;
        }

        var radius = (int)Math.Round(Math.Max(0, units) * metrics.DisplayScale);
        return metrics with { Radius = radius, SmallRadius = Math.Min(radius, metrics.SmallRadius) };
    }

    /// <summary>Gives a palette another accent, with text on it that stands out from it.</summary>
    /// <param name="palette">The palette whose accent changes.</param>
    /// <param name="accent">The accent.</param>
    /// <returns>The palette with the accent.</returns>
    internal static ControlPalette WithAccent(ControlPalette palette, uint accent) => palette with
    {
        Window = Decorated(palette.Window, accent),
        Button = Decorated(palette.Button, accent),
        View = Decorated(palette.View, accent),
        Header = Decorated(palette.Header, accent),
        Selection = palette.Selection with { Background = accent, Foreground = ColorMath.Readable(palette.Selection.Foreground, accent, ReadableRatio) },
    };

    /// <summary>Gives the focus ring and hover outline of a colour set another colour.</summary>
    /// <param name="set">The set whose decorations change.</param>
    /// <param name="accent">The colour.</param>
    /// <returns>The set with the decorations.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ColorSet Decorated(in ColorSet set, uint accent) => set with { FocusDecoration = accent, HoverDecoration = accent };
}
