// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Elements;

/// <summary>Measures, draws and names the feedback elements: <see cref="ProgressRing"/>, <see cref="Meter"/>, <see cref="Badge"/> and <see cref="EmptyState"/>.</summary>
public static class ElementFeedback
{
    /// <summary>Measures a feedback element.</summary>
    /// <param name="look">The look.</param>
    /// <param name="element">The element.</param>
    /// <returns>The size, or <see langword="null"/> for another kind.</returns>
    public static ControlSize? Measure(ControlLook look, IElement element) => element switch
    {
        ProgressRing => FeedbackPainter.MeasureRing(look),
        Meter => FeedbackPainter.MeasureMeter(look),
        Badge badge => FeedbackPainter.MeasureBadge(look, badge.Text),
        EmptyState empty => FeedbackPainter.MeasureEmpty(look, empty.Title, empty.Message),
        Icon icon => new ControlSize(SideOf(look, icon), SideOf(look, icon)),
        _ => null,
    };

    /// <summary>Draws a feedback element.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="element">The element.</param>
    /// <param name="state">Its state.</param>
    /// <returns><see langword="true"/> when it was one.</returns>
    public static bool Draw(IFramePass pass, ControlLook look, IElement element, ControlState state)
    {
        var bounds = element.Bounds;
        switch (element)
        {
            case ProgressRing ring:
            {
                FeedbackPainter.Ring(pass, look, bounds, ring.Value, state);
                return true;
            }

            case Meter meter:
            {
                FeedbackPainter.Meter(pass, look, bounds, meter.Fraction, (int)LevelOf(meter), state);
                return true;
            }

            case Badge badge:
            {
                FeedbackPainter.Badge(pass, look, bounds, badge.Text, (int)badge.Kind);
                return true;
            }

            case EmptyState empty:
            {
                FeedbackPainter.Empty(pass, look, bounds, ButtonFace.Of(look, empty.IconName, empty.Glyph), empty.Title, empty.Message);
                return true;
            }

            case Icon icon:
            {
                DrawIcon(pass, look, icon, state);
                return true;
            }

            default:
            {
                return false;
            }
        }
    }

    /// <summary>Gets the role a reader takes a feedback element to have.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The role, or <see langword="null"/>.</returns>
    public static AccessibleRole? RoleOf(IElement element) => element switch
    {
        ProgressRing or Meter => AccessibleRole.ProgressBar,
        Badge or EmptyState => AccessibleRole.Label,
        Icon => AccessibleRole.Image,
        _ => null,
    };

    /// <summary>Gets the name a reader speaks for a feedback element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The name, or <see langword="null"/>.</returns>
    public static string? NameOf(IElement element) => element switch
    {
        ProgressRing ring => ring.Text,
        Meter meter => meter.Text,
        Badge badge => badge.Text,
        Icon icon => icon.Description,
        EmptyState empty => string.IsNullOrEmpty(empty.Message) ? empty.Title : $"{empty.Title}. {empty.Message}",
        _ => null,
    };

    /// <summary>Gets the value a reader follows for a feedback element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The value, or <see langword="null"/>.</returns>
    public static object? ValueOf(IElement element) => element switch
    {
        ProgressRing ring => ring.Value,
        Meter meter => meter.Fraction,
        _ => null,
    };

    /// <summary>Gets the kind of a meter's level: success below the warning, then warning, then error from the critical level.</summary>
    /// <param name="meter">The meter.</param>
    /// <returns>The kind.</returns>
    public static InfoKind LevelOf(Meter meter)
    {
        if (meter.Value >= meter.Critical)
        {
            return InfoKind.Error;
        }

        return meter.Value >= meter.Warning ? InfoKind.Warning : InfoKind.Success;
    }

    /// <summary>Gets an icon's side: the interface's icon size, or twice it.</summary>
    /// <param name="look">The look.</param>
    /// <param name="icon">The icon.</param>
    /// <returns>The side.</returns>
    private static int SideOf(ControlLook look, Icon icon) => icon.IsLarge ? look.Metrics.IconSize << 1 : look.Metrics.IconSize;

    /// <summary>Draws an icon's glyph centred in its box, in the text's colour.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="icon">The icon.</param>
    /// <param name="state">Its state.</param>
    private static void DrawIcon(IFramePass pass, ControlLook look, Icon icon, ControlState state)
    {
        var face = ButtonFace.Of(look, icon.IconName, icon.Glyph);
        if (face.IsEmpty)
        {
            return;
        }

        var side = SideOf(look, icon);
        var bounds = icon.Bounds;
        var window = look.Palette.Window;
        var square = new Core.Layout.LayoutRect(Math.Round(bounds.X + ((bounds.Width - side) * Ink.Half)), Math.Round(bounds.Y + ((bounds.Height - side) * Ink.Half)), side, side);
        var ink = Shades.Has(state, ControlState.Disabled) ? window.InactiveForeground : window.Foreground;
        if (!Icons.IconPainter.Draw(pass, look, face.Image, square, ink))
        {
            Shapes.ShapePainter.Glyph(pass, look.Shapes, face.Glyph, square, ink);
        }
    }
}
