// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperUI.Controls.Painting;
using HyperUI.Core.Accessibility;
using HyperUI.Windowing.Rendering;

namespace HyperUI.Controls.Elements;

/// <summary>Measures, draws and names the feedback elements: <see cref="ProgressRing"/>, <see cref="Meter"/>, <see cref="Badge"/> and <see cref="EmptyState"/>.</summary>
internal static class ElementFeedback
{
    /// <summary>Measures a feedback element.</summary>
    /// <param name="look">The look.</param>
    /// <param name="element">The element.</param>
    /// <returns>The size, or <see langword="null"/> for another kind.</returns>
    internal static ControlSize? Measure(ControlLook look, Element element) => element switch
    {
        ProgressRing => FeedbackPainter.MeasureRing(look),
        Meter => FeedbackPainter.MeasureMeter(look),
        Badge badge => FeedbackPainter.MeasureBadge(look, badge.Text),
        EmptyState empty => FeedbackPainter.MeasureEmpty(look, empty.Title, empty.Message),
        _ => null,
    };

    /// <summary>Draws a feedback element.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="element">The element.</param>
    /// <param name="state">Its state.</param>
    /// <returns><see langword="true"/> when it was one.</returns>
    internal static bool Draw(IFramePass pass, ControlLook look, Element element, ControlState state)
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
                FeedbackPainter.Empty(pass, look, bounds, empty.Glyph, empty.Title, empty.Message);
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
    internal static AccessibleRole? RoleOf(Element element) => element switch
    {
        ProgressRing or Meter => AccessibleRole.ProgressBar,
        Badge or EmptyState => AccessibleRole.Label,
        _ => null,
    };

    /// <summary>Gets the name a reader speaks for a feedback element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The name, or <see langword="null"/>.</returns>
    internal static string? NameOf(Element element) => element switch
    {
        ProgressRing ring => ring.Text,
        Meter meter => meter.Text,
        Badge badge => badge.Text,
        EmptyState empty => string.IsNullOrEmpty(empty.Message) ? empty.Title : $"{empty.Title}. {empty.Message}",
        _ => null,
    };

    /// <summary>Gets the value a reader follows for a feedback element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The value, or <see langword="null"/>.</returns>
    internal static object? ValueOf(Element element) => element switch
    {
        ProgressRing ring => ring.Value,
        Meter meter => meter.Fraction,
        _ => null,
    };

    /// <summary>Gets the kind of a meter's level: success below the warning, then warning, then error from the critical level.</summary>
    /// <param name="meter">The meter.</param>
    /// <returns>The kind.</returns>
    internal static InfoKind LevelOf(Meter meter)
    {
        if (meter.Value >= meter.Critical)
        {
            return InfoKind.Error;
        }

        return meter.Value >= meter.Warning ? InfoKind.Warning : InfoKind.Success;
    }
}
