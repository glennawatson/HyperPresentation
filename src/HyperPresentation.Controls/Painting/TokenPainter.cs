// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Text;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Core.Layout;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Painting;

/// <summary>Draws the small stand-ins: a tag, an avatar of a person and the still shapes of content that is loading.</summary>
public static class TokenPainter
{
    /// <summary>The icon sizes an avatar is across.</summary>
    private const int AvatarIcons = 2;

    /// <summary>How much of the window's background an avatar's colour takes, so it sits calmly in either theme.</summary>
    private const double AvatarTint = 0.2;

    /// <summary>The contrast an avatar's initials keep against its colour.</summary>
    private const double InitialsContrast = 4.5;

    /// <summary>How much of the text colour the cross of a tag under the pointer takes behind it.</summary>
    private const double RemoveHoverMix = 0.15;

    /// <summary>The button widths a text skeleton is across.</summary>
    private const int TextWidths = 3;

    /// <summary>The rows a block skeleton is high.</summary>
    private const int BlockRows = 3;

    /// <summary>The share of a row a skeleton's line is high.</summary>
    private const double LineShare = 0.55;

    /// <summary>The share of the width the last line of a text skeleton takes, so it reads as the end of a paragraph.</summary>
    private const double LastLineShare = 0.6;

    /// <summary>The FNV-1a offset basis.</summary>
    private const uint HashBasis = 2_166_136_261;

    /// <summary>The FNV-1a prime.</summary>
    private const uint HashPrime = 16_777_619;

    /// <summary>Gets the colours an avatar picks from by its name: calm hues that differ in both hue and lightness.</summary>
    private static uint[] AvatarHues { get; } = [0xFF3F7CAC, 0xFF2E8B57, 0xFFB5651D, 0xFF8E5CB5, 0xFFC0485A, 0xFF2A9D8F, 0xFF5F6B7A, 0xFF9C7A00];

    /// <summary>Measures a tag.</summary>
    /// <param name="look">The look.</param>
    /// <param name="text">The word.</param>
    /// <param name="removable">Whether it shows a cross.</param>
    /// <returns>The size.</returns>
    public static ControlSize MeasureTag(ControlLook look, string text, bool removable)
    {
        ArgumentNullException.ThrowIfNull(look);
        var metrics = look.Metrics;
        var cross = removable ? metrics.IconSize + metrics.Spacing : 0;
        return new(Math.Ceiling(Labels.Width(look, text, look.Body) + metrics.Padding + metrics.Padding + cross), metrics.ControlHeight);
    }

    /// <summary>Gets the cross of a removable tag, at its trailing end.</summary>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The tag.</param>
    /// <returns>The cross's box.</returns>
    public static LayoutRect RemoveBounds(ControlLook look, in LayoutRect bounds)
    {
        ArgumentNullException.ThrowIfNull(look);
        var side = look.Metrics.IconSize;
        return new(bounds.Right - look.Metrics.Padding - side, Math.Round(bounds.Y + ((bounds.Height - side) * Ink.Half)), side, side);
    }

    /// <summary>Draws a tag: a pill holding the word, in the selection's colours when on, with a cross when removable.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The tag.</param>
    /// <param name="text">The word.</param>
    /// <param name="removable">Whether it shows a cross.</param>
    /// <param name="hoverRemove">Whether the pointer is over the cross.</param>
    /// <param name="state">The state; <see cref="ControlState.Checked"/> fills it.</param>
    public static void Tag(IFramePass pass, ControlLook look, in LayoutRect bounds, string text, bool removable, bool hoverRemove, ControlState state)
    {
        ArgumentNullException.ThrowIfNull(look);
        var metrics = look.Metrics;
        var window = look.Palette.Window;
        var on = Shades.Has(state, ControlState.Checked);
        var fill = on ? look.Palette.Selection.Background : Shades.Groove(window);
        var ink = on ? look.Palette.Selection.Foreground : window.Foreground;
        if (Shades.Has(state, ControlState.Disabled))
        {
            fill = Shades.Fade(fill, window.Background);
            ink = Shades.Fade(ink, window.Background);
        }

        var round = (int)bounds.Height >> 1;
        ShapePainter.Fill(pass, look.Shapes, bounds, round, fill);
        var cross = removable ? RemoveBounds(look, bounds) : default;
        var right = removable ? cross.X - metrics.Spacing : bounds.Right - metrics.Padding;
        var area = new LayoutRect(bounds.X + metrics.Padding, bounds.Y, Math.Max(0, right - bounds.X - metrics.Padding), bounds.Height);
        Labels.Leading(pass, look, area, text, ink, look.Body);
        if (removable)
        {
            if (hoverRemove)
            {
                ShapePainter.Fill(pass, look.Shapes, cross, (int)cross.Height >> 1, ColorMath.Mix(fill, ink, RemoveHoverMix));
            }

            ShapePainter.Glyph(pass, look.Shapes, GlyphKind.Close, cross, ink);
        }

        if (Shades.Has(state, ControlState.Focused))
        {
            ShapePainter.Outline(pass, look.Shapes, bounds, round, look.Palette.Accent, metrics.FocusLine);
        }
    }

    /// <summary>Measures an avatar.</summary>
    /// <param name="look">The look.</param>
    /// <returns>The size.</returns>
    public static ControlSize MeasureAvatar(ControlLook look)
    {
        ArgumentNullException.ThrowIfNull(look);
        var side = look.Metrics.IconSize * AvatarIcons;
        return new(side, side);
    }

    /// <summary>Gets the initials of a name: the first letters of its first and last words, in upper case.</summary>
    /// <param name="name">The name.</param>
    /// <returns>The initials, or an empty string for a name with no letters.</returns>
    public static string Initials(string? name)
    {
        var words = (name ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (words.Length == 0)
        {
            return string.Empty;
        }

        var first = FirstLetter(words[0]);
        var last = words.Length > 1 ? FirstLetter(words[^1]) : default;
        return $"{first}{last}".ToUpper(CultureInfo.CurrentCulture);
    }

    /// <summary>Gets the colour of an avatar without a picture, the same for the same name every time and in every run.</summary>
    /// <param name="look">The look.</param>
    /// <param name="name">The name.</param>
    /// <returns>The colour.</returns>
    public static uint AvatarColor(ControlLook look, string? name)
    {
        ArgumentNullException.ThrowIfNull(look);
        var hash = HashBasis;
        foreach (var character in name ?? string.Empty)
        {
            hash = (hash ^ character) * HashPrime;
        }

        return ColorMath.Mix(AvatarHues[(int)(hash % (uint)AvatarHues.Length)], look.Palette.Window.Background, AvatarTint);
    }

    /// <summary>
    /// Draws an avatar as a circle: the picture when there is one, its corners covered in the colour behind the avatar, or the
    /// initials on the avatar's colour.
    /// </summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The avatar; the circle is as big as its shorter side.</param>
    /// <param name="initials">The initials.</param>
    /// <param name="fill">The avatar's colour.</param>
    /// <param name="picture">The picture's surface, or <see langword="null"/>.</param>
    /// <param name="backdrop">The colour behind the avatar.</param>
    public static void Avatar(IFramePass pass, ControlLook look, in LayoutRect bounds, string initials, uint fill, IRenderSurface? picture, uint backdrop)
    {
        ArgumentNullException.ThrowIfNull(pass);
        ArgumentNullException.ThrowIfNull(look);
        var side = Math.Floor(Math.Min(bounds.Width, bounds.Height));
        if (side <= 0)
        {
            return;
        }

        var circle = new LayoutRect(Math.Round(bounds.X + ((bounds.Width - side) * Ink.Half)), Math.Round(bounds.Y + ((bounds.Height - side) * Ink.Half)), side, side);
        ShapePainter.Fill(pass, look.Shapes, circle, (int)side >> 1, fill);
        if (picture is null || picture.Width <= 0 || picture.Height <= 0)
        {
            Labels.Centered(pass, look, circle, initials, ColorMath.Readable(look.Palette.Window.Background, fill, InitialsContrast), look.Strong);
            return;
        }

        var scale = side / Math.Max(picture.Width, picture.Height);
        var width = Math.Round(picture.Width * scale);
        var height = Math.Round(picture.Height * scale);
        var place = new LayoutRect(Math.Round(circle.X + ((side - width) * Ink.Half)), Math.Round(circle.Y + ((side - height) * Ink.Half)), width, height);
        pass.DrawSurface(picture, place, true);
        ShapePainter.Glyph(pass, look.Shapes, GlyphKind.CircleMask, circle, backdrop);
    }

    /// <summary>Measures a skeleton.</summary>
    /// <param name="look">The look.</param>
    /// <param name="shape">The shape it stands in for.</param>
    /// <param name="lines">The lines of a text skeleton.</param>
    /// <returns>The size.</returns>
    public static ControlSize MeasureSkeleton(ControlLook look, SkeletonShape shape, int lines)
    {
        ArgumentNullException.ThrowIfNull(look);
        var metrics = look.Metrics;
        return shape switch
        {
            SkeletonShape.Circle => MeasureAvatar(look),
            SkeletonShape.Block => new(metrics.ButtonMinWidth * TextWidths, metrics.RowHeight * BlockRows),
            _ => new(metrics.ButtonMinWidth * TextWidths, metrics.RowHeight * Math.Clamp(lines, 1, Elements.Skeleton.MostLines)),
        };
    }

    /// <summary>Draws a skeleton: still shapes in the groove colour, with no shimmer.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The skeleton.</param>
    /// <param name="shape">The shape it stands in for.</param>
    /// <param name="lines">The lines of a text skeleton.</param>
    public static void Skeleton(IFramePass pass, ControlLook look, in LayoutRect bounds, SkeletonShape shape, int lines)
    {
        ArgumentNullException.ThrowIfNull(look);
        var metrics = look.Metrics;
        var color = Shades.Groove(look.Palette.Window);
        if (shape == SkeletonShape.Circle)
        {
            var side = Math.Floor(Math.Min(bounds.Width, bounds.Height));
            ShapePainter.Fill(pass, look.Shapes, new(bounds.X, bounds.Y, side, side), (int)side >> 1, color);
            return;
        }

        if (shape == SkeletonShape.Block)
        {
            ShapePainter.Fill(pass, look.Shapes, bounds, metrics.Radius, color);
            return;
        }

        var count = Math.Clamp(lines, 1, Elements.Skeleton.MostLines);
        var row = bounds.Height / count;
        var high = Math.Round(Math.Min(row, metrics.RowHeight) * LineShare);
        for (var i = 0; i < count; i++)
        {
            var width = i == count - 1 && count > 1 ? Math.Round(bounds.Width * LastLineShare) : bounds.Width;
            var y = Math.Round(bounds.Y + (row * i) + ((row - high) * Ink.Half));
            ShapePainter.Fill(pass, look.Shapes, new(bounds.X, y, width, high), metrics.SmallRadius, color);
        }
    }

    /// <summary>Gets the first letter or digit of a word as text, a pair of surrogates where it needs one.</summary>
    /// <param name="word">The word.</param>
    /// <returns>The letter, or an empty string.</returns>
    private static string FirstLetter(string word)
    {
        foreach (var rune in word.EnumerateRunes())
        {
            if (Rune.IsLetterOrDigit(rune))
            {
                return rune.ToString();
            }
        }

        return string.Empty;
    }
}
