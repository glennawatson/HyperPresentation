// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperCodecs.Imaging;

namespace HyperPresentation.Controls.Theming;

/// <summary>The colours an app gives one kind of surface in place of a theme's own.</summary>
/// <param name="Background">The background as 0xAARRGGBB, or <see langword="null"/> for the theme's.</param>
/// <param name="Foreground">The text as 0xAARRGGBB, or <see langword="null"/> for the theme's.</param>
[DebuggerDisplay("SurfaceColors: background {Background}, text {Foreground}")]
public readonly record struct SurfaceColors(uint? Background, uint? Foreground)
{
    /// <summary>How far secondary text fades from the text towards the background.</summary>
    private const double QuietMix = 0.3;

    /// <summary>How far every other row moves from the background towards the text.</summary>
    private const double AlternateMix = 0.04;

    /// <summary>Makes a colour set with these colours, and the quieter colours that follow from them.</summary>
    /// <param name="set">The set to start from.</param>
    /// <returns>The set.</returns>
    public ColorSet ApplyTo(in ColorSet set)
    {
        if (Background is null && Foreground is null)
        {
            return set;
        }

        var background = Background ?? set.Background;
        var foreground = Foreground ?? set.Foreground;
        return set with
        {
            Background = background,
            AlternateBackground = Background is null ? set.AlternateBackground : ColorMath.Mix(background, foreground, AlternateMix),
            Foreground = foreground,
            ActiveForeground = foreground,
            InactiveForeground = ColorMath.Mix(foreground, background, QuietMix),
        };
    }
}
