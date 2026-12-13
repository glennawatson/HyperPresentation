// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Elements;

/// <summary>Measures, draws, drives and names the small stand-ins: <see cref="Tag"/>, <see cref="Avatar"/> and <see cref="Skeleton"/>.</summary>
internal static class ElementTokens
{
    /// <summary>Gets whether an element kept here takes the keyboard: a tag the user can turn on or remove does.</summary>
    /// <param name="element">The element.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    internal static bool TakesKeyboard(IElement element) => element is Tag { IsCheckable: true } or Tag { IsRemovable: true };

    /// <summary>Measures an element kept here.</summary>
    /// <param name="look">The look.</param>
    /// <param name="element">The element.</param>
    /// <returns>The size, or <see langword="null"/> for another kind.</returns>
    internal static ControlSize? Measure(ControlLook look, IElement element) => element switch
    {
        Tag tag => TokenPainter.MeasureTag(look, tag.Text, tag.IsRemovable),
        Avatar => TokenPainter.MeasureAvatar(look),
        Skeleton skeleton => TokenPainter.MeasureSkeleton(look, skeleton.Shape, skeleton.Lines),
        _ => null,
    };

    /// <summary>Gets whether an element kept here stretches across a column: a skeleton of text or a block does.</summary>
    /// <param name="element">The element.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    internal static bool Stretches(IElement element) => element is Skeleton { Shape: not SkeletonShape.Circle };

    /// <summary>Draws an element kept here.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="element">The element.</param>
    /// <param name="state">Its state.</param>
    /// <returns><see langword="true"/> when it was one.</returns>
    internal static bool Draw(IFramePass pass, ControlLook look, IElement element, ControlState state)
    {
        switch (element)
        {
            case Tag tag:
            {
                var checkedState = tag is { IsCheckable: true, IsChecked: true } ? state | ControlState.Checked : state;
                TokenPainter.Tag(pass, look, tag.Bounds, tag.Text, tag.IsRemovable, tag.HoverRemove, checkedState);
                return true;
            }

            case Avatar avatar:
            {
                var picture = avatar.Image is { IsComplete: true } image ? PictureOf(look.Shapes.Surfaces, avatar, image) : null;
                TokenPainter.Avatar(pass, look, avatar.Bounds, avatar.Initials, TokenPainter.AvatarColor(look, avatar.Text), picture, BackdropOf(look, avatar));
                return true;
            }

            case Skeleton skeleton:
            {
                TokenPainter.Skeleton(pass, look, skeleton.Bounds, skeleton.Shape, skeleton.Lines);
                return true;
            }

            default:
            {
                return false;
            }
        }
    }

    /// <summary>Does what a click on a tag does: removes it on its cross, otherwise turns it over.</summary>
    /// <param name="look">The look.</param>
    /// <param name="element">The element.</param>
    /// <param name="x">Where the click came up, across.</param>
    /// <returns><see langword="true"/> when it was a tag.</returns>
    internal static bool Click(ControlLook look, IElement element, double x)
    {
        if (element is not Tag tag)
        {
            return false;
        }

        if (tag.IsRemovable && OnCross(look, tag, x))
        {
            tag.Remove();
        }
        else
        {
            tag.Toggle();
        }

        return true;
    }

    /// <summary>Lets a tag use a key: Space or Enter turns it over, Delete or Backspace removes it.</summary>
    /// <param name="element">The element.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    internal static bool Key(IElement element, Key key)
    {
        switch (element)
        {
            case Tag { IsCheckable: true } tag when key is Core.Input.Key.Space or Core.Input.Key.Enter:
            {
                tag.Toggle();
                return true;
            }

            case Tag { IsRemovable: true } tag when key is Core.Input.Key.Delete or Core.Input.Key.Back:
            {
                tag.Remove();
                return true;
            }

            default:
            {
                return false;
            }
        }
    }

    /// <summary>Lights a tag's cross while the pointer is over it.</summary>
    /// <param name="look">The look.</param>
    /// <param name="element">The element.</param>
    /// <param name="x">The pointer's x.</param>
    /// <returns><see langword="true"/> when the lit part changed.</returns>
    internal static bool Hover(ControlLook look, IElement element, double x)
    {
        if (element is not Tag { IsRemovable: true } tag)
        {
            return false;
        }

        var over = OnCross(look, tag, x);
        if (over == tag.HoverRemove)
        {
            return false;
        }

        tag.HoverRemove = over;
        tag.Invalidate(false);
        return true;
    }

    /// <summary>Puts out a tag's lit cross once the pointer leaves it.</summary>
    /// <param name="element">The element.</param>
    internal static void Leave(IElement element)
    {
        if (element is Tag tag)
        {
            tag.HoverRemove = false;
        }
    }

    /// <summary>Gets the role of an element kept here.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The role, or <see langword="null"/>.</returns>
    internal static AccessibleRole? RoleOf(IElement element) => element switch
    {
        Tag { IsCheckable: true } => AccessibleRole.ToggleButton,
        Tag { IsRemovable: true } => AccessibleRole.Button,
        Tag => AccessibleRole.Label,
        Avatar => AccessibleRole.Image,
        Skeleton => AccessibleRole.ProgressBar,
        _ => null,
    };

    /// <summary>Gets the name a reader speaks for an element kept here.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The name, or <see langword="null"/>.</returns>
    internal static string? NameOf(IElement element) => element switch
    {
        Tag tag => tag.Text,
        Avatar avatar => avatar.Text,
        Skeleton skeleton => skeleton.Text,
        _ => null,
    };

    /// <summary>Gets the states of an element kept here.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The states.</returns>
    internal static AccessibleStates StatesOf(IElement element) => element switch
    {
        Tag { IsCheckable: true, IsChecked: true } => AccessibleStates.Checked | AccessibleStates.Pressed,
        Skeleton => AccessibleStates.Busy,
        _ => AccessibleStates.None,
    };

    /// <summary>Gets the colour behind an element: the view's inside a card, a group's tint inside a group, or the window's.</summary>
    /// <param name="look">The look.</param>
    /// <param name="element">The element.</param>
    /// <returns>The colour.</returns>
    internal static uint BackdropOf(ControlLook look, IElement element)
    {
        for (var parent = element.Parent; parent is not null; parent = parent.Parent)
        {
            if (parent is Card)
            {
                return look.Palette.View.Background;
            }

            if (parent is Group)
            {
                return SurfacePainter.GroupFill(look);
            }
        }

        return look.Palette.Window.Background;
    }

    /// <summary>Gets whether a point across a tag is on its cross.</summary>
    /// <param name="look">The look.</param>
    /// <param name="tag">The tag.</param>
    /// <param name="x">The point's x.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    private static bool OnCross(ControlLook look, Tag tag, double x)
    {
        var cross = TokenPainter.RemoveBounds(look, tag.Bounds);
        return x >= cross.X && x < cross.Right;
    }

    /// <summary>Gets the surface holding an avatar's picture, making it when the picture or the backend is new.</summary>
    /// <param name="maker">The backend's surfaces.</param>
    /// <param name="avatar">The avatar.</param>
    /// <param name="image">The picture.</param>
    /// <returns>The surface.</returns>
    private static IRenderSurface PictureOf(IRenderSurfaceFactory maker, Avatar avatar, ImagePixels image)
    {
        if (avatar.Surface is { } kept && ReferenceEquals(avatar.SurfaceImage, image) && ReferenceEquals(avatar.SurfaceMaker, maker))
        {
            return kept;
        }

        avatar.Surface?.Dispose();
        var surface = ElementImages.Upload(maker, image);
        avatar.Surface = surface;
        avatar.SurfaceImage = image;
        avatar.SurfaceMaker = maker;
        return surface;
    }
}
