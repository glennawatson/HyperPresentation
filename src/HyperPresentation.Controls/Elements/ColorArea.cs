// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Elements;

/// <summary>The shape of the main area of a <see cref="ColorEditor"/>.</summary>
public enum ColorArea
{
    /// <summary>A square of saturation across and brightness or lightness down, with a bar for the hue.</summary>
    Square = 0,

    /// <summary>A colour wheel, with the hue round it and the saturation out from its middle, with a bar for the brightness or lightness.</summary>
    Wheel = 1,
}
