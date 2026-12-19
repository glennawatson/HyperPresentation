// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Animation;

/// <summary>The properties of every element that a storyboard can move.</summary>
/// <remarks>
/// <see cref="Opacity"/>, <see cref="OffsetX"/> and <see cref="OffsetY"/> move only the element. <see cref="Width"/>,
/// <see cref="Height"/> and <see cref="Grow"/> also move what is around it.
/// </remarks>
public static class AnimatedProperties
{
    /// <summary>Gets <see cref="IElement.Opacity"/>.</summary>
    public static AnimatedProperty Opacity { get; } = new(nameof(Opacity), static element => element.Opacity, static (element, value) => element.Opacity = value);

    /// <summary>Gets <see cref="IElement.OffsetX"/>.</summary>
    public static AnimatedProperty OffsetX { get; } = new(nameof(OffsetX), static element => element.OffsetX, static (element, value) => element.OffsetX = value);

    /// <summary>Gets <see cref="IElement.OffsetY"/>.</summary>
    public static AnimatedProperty OffsetY { get; } = new(nameof(OffsetY), static element => element.OffsetY, static (element, value) => element.OffsetY = value);

    /// <summary>Gets <see cref="IElement.Width"/>, which starts from the width on screen when none was asked for.</summary>
    public static AnimatedProperty Width { get; } = new(
        nameof(Width),
        static element => double.IsNaN(element.Width) ? element.Bounds.Width : element.Width,
        static (element, value) => element.Width = value);

    /// <summary>Gets <see cref="IElement.Height"/>, which starts from the height on screen when none was asked for.</summary>
    public static AnimatedProperty Height { get; } = new(
        nameof(Height),
        static element => double.IsNaN(element.Height) ? element.Bounds.Height : element.Height,
        static (element, value) => element.Height = value);

    /// <summary>Gets <see cref="IElement.Grow"/>.</summary>
    public static AnimatedProperty Grow { get; } = new(nameof(Grow), static element => element.Grow, static (element, value) => element.Grow = value);
}
