// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Elements;

/// <summary>The parts of a <see cref="ColorEditor"/> that draw and take input in a canvas of their own.</summary>
public enum ColorEditorPart
{
    /// <summary>The square or wheel that sets two of the three shares of the colour.</summary>
    Square = 0,

    /// <summary>The bar that sets the third share: the hue for a square, the value or lightness for a wheel, the blue for RGB.</summary>
    Bar = 1,

    /// <summary>The bar that sets the alpha.</summary>
    AlphaBar = 2,

    /// <summary>The swatch that shows the colour chosen, over a backdrop so its alpha shows.</summary>
    Preview = 3,
}
