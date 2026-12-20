// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperCodecs.Imaging;

namespace HyperPresentation.Controls.Theming;

/// <summary>Puts a control's own style over the look.</summary>
internal static class StyleLooks
{
    /// <summary>The contrast text on the accent keeps, the 4.5 to 1 that WCAG asks of text.</summary>
    private const double ReadableRatio = 4.5;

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
