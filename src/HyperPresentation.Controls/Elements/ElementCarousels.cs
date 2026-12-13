// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Elements;

/// <summary>Measures, places, draws, drives and names a <see cref="Carousel"/>.</summary>
internal static class ElementCarousels
{
    /// <summary>Measures a carousel: its largest child, so it keeps its size from child to child, over its strip.</summary>
    /// <param name="look">The look.</param>
    /// <param name="carousel">The carousel.</param>
    /// <returns>The size.</returns>
    internal static ControlSize Measure(ControlLook look, Carousel carousel)
    {
        var width = 0.0;
        var height = 0.0;
        var children = carousel.Children;
        for (var i = 0; i < children.Count; i++)
        {
            var size = ElementLayout.Measure(look, children[i]);
            width = Math.Max(width, size.Width);
            height = Math.Max(height, size.Height);
        }

        var edge = ElementLayout.PaddingOf(look, carousel);
        var strip = CarouselPainter.StripHeight(look) + ElementLayout.SpacingOf(look, carousel);
        return new(Math.Max(width, CarouselPainter.StripWidth(look, children.Count)) + edge + edge, height + strip + edge + edge);
    }

    /// <summary>Places every child in the room above the strip; only the one chosen shows, so moving needs no new layout.</summary>
    /// <param name="look">The look.</param>
    /// <param name="carousel">The carousel.</param>
    /// <param name="bounds">The carousel's box.</param>
    internal static void Arrange(ControlLook look, Carousel carousel, in LayoutRect bounds)
    {
        var content = ElementLayout.ContentOf(look, carousel, bounds);
        var strip = CarouselPainter.StripBounds(look, content);
        var room = content with { Height = Math.Max(0, strip.Y - ElementLayout.SpacingOf(look, carousel) - content.Y) };
        var children = carousel.Children;
        for (var i = 0; i < children.Count; i++)
        {
            ElementLayout.Arrange(look, children[i], room);
        }
    }

    /// <summary>Gets a carousel's strip, which takes the pointer itself.</summary>
    /// <param name="look">The look.</param>
    /// <param name="carousel">The carousel.</param>
    /// <returns>The strip's box.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    internal static LayoutRect StripOf(ControlLook look, Carousel carousel) =>
        CarouselPainter.StripBounds(look, ElementLayout.ContentOf(look, carousel, carousel.Bounds));

    /// <summary>Draws a carousel's strip.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="carousel">The carousel.</param>
    /// <param name="state">Its state.</param>
    internal static void DrawStrip(IFramePass pass, ControlLook look, Carousel carousel, ControlState state)
    {
        var content = new CarouselContent(carousel.Children.Count, carousel.SelectedIndex, carousel.HoverPart, carousel.IsLooping, carousel.PositionTexts);
        CarouselPainter.Draw(pass, look, StripOf(look, carousel), content, state);
    }

    /// <summary>Moves a carousel for a click on its strip: an arrow moves one child, a dot to its child.</summary>
    /// <param name="look">The look.</param>
    /// <param name="element">The element.</param>
    /// <param name="x">The click's x.</param>
    /// <param name="y">The click's y.</param>
    /// <returns><see langword="true"/> when it was a carousel.</returns>
    internal static bool Click(ControlLook look, IElement element, double x, double y)
    {
        if (element is not Carousel carousel)
        {
            return false;
        }

        var strip = StripOf(look, carousel);
        var part = strip.Contains(x, y) ? CarouselPainter.PartAt(look, strip, carousel.Children.Count, x) : CarouselPainter.None;
        switch (part)
        {
            case CarouselPainter.Previous:
            {
                carousel.Previous();
                break;
            }

            case CarouselPainter.Next:
            {
                carousel.Next();
                break;
            }

            case >= 0:
            {
                carousel.GoTo(part);
                break;
            }

            default:
            {
                // Between the dots, or off the strip, a click does nothing.
                break;
            }
        }

        return true;
    }

    /// <summary>Lights the part of the strip under the pointer.</summary>
    /// <param name="look">The look.</param>
    /// <param name="element">The element.</param>
    /// <param name="x">The pointer's x.</param>
    /// <param name="y">The pointer's y.</param>
    /// <returns><see langword="true"/> when the lit part changed.</returns>
    internal static bool Hover(ControlLook look, IElement element, double x, double y)
    {
        if (element is not Carousel carousel)
        {
            return false;
        }

        var strip = StripOf(look, carousel);
        var part = strip.Contains(x, y) ? CarouselPainter.PartAt(look, strip, carousel.Children.Count, x) : CarouselPainter.None;
        if (part == carousel.HoverPart)
        {
            return false;
        }

        carousel.HoverPart = part;
        carousel.Invalidate(false);
        return true;
    }

    /// <summary>Puts out the lit part once the pointer leaves.</summary>
    /// <param name="element">The element.</param>
    internal static void Leave(IElement element)
    {
        if (element is Carousel carousel)
        {
            carousel.HoverPart = CarouselPainter.None;
        }
    }

    /// <summary>Lets a carousel use a key: Left and Right move one child, Home and End to the first and last.</summary>
    /// <param name="carousel">The carousel.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    internal static bool Key(Carousel carousel, Key key)
    {
        int? to = key switch
        {
            Core.Input.Key.Left => carousel.SelectedIndex - 1,
            Core.Input.Key.Right => carousel.SelectedIndex + 1,
            Core.Input.Key.Home => 0,
            Core.Input.Key.End => carousel.Children.Count - 1,
            _ => null,
        };

        if (to is not { } index)
        {
            return false;
        }

        carousel.GoTo(index);
        return true;
    }

    /// <summary>Gets the role of a carousel: a group of the children it shows in turn.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The role, or <see langword="null"/> for another kind.</returns>
    internal static AccessibleRole? RoleOf(IElement element) => element is Carousel ? AccessibleRole.Group : null;

    /// <summary>Gets the value a reader follows: the child shown, counted from 1.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The value, or <see langword="null"/> for another kind.</returns>
    internal static object? ValueOf(IElement element) => element is Carousel carousel ? carousel.SelectedIndex + 1 : null;
}
