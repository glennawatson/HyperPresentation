// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Elements;

/// <summary>How a <see cref="ColorEditor"/> splits a colour into the three things its square, wheel and bar move.</summary>
public enum ColorModel
{
    /// <summary>Hue, saturation and value, also called brightness (HSV or HSB): the pure hue is at full brightness, and less brightness is darker.</summary>
    Hsv = 0,

    /// <summary>Hue, saturation and lightness (HSL): the pure hue is at half lightness, with white above it and black below.</summary>
    Hsl = 1,

    /// <summary>Red, green and blue: the area sets red across and green up, and the bar sets blue. It has no wheel, so a wheel area shows a square.</summary>
    Rgb = 2,
}
