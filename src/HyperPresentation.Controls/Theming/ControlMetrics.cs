// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace HyperPresentation.Controls.Theming;

/// <summary>
/// The sizes of controls in device pixels for one display scale and text size, with generous rounding and room: frames of eight units,
/// eight units between controls, check boxes of eighteen and slim grooves, so a window feels open rather than crowded. Sizes that hold text grow with the text,
/// so a larger interface text keeps every control readable and as easy to press.
/// </summary>
/// <param name="TextSize">The height of interface text.</param>
/// <param name="ControlHeight">The height of a button, field, combo box and tab.</param>
/// <param name="Radius">The corner radius of frames, buttons and fields.</param>
/// <param name="SmallRadius">The corner radius of check boxes and menu highlights.</param>
/// <param name="Line">The thickness of an outline.</param>
/// <param name="FocusLine">The thickness of the focus ring.</param>
/// <param name="Padding">The space between a control's edge and its text.</param>
/// <param name="Spacing">The space between controls, and between a mark and its label.</param>
/// <param name="Margin">The space between a window's edge and its controls.</param>
/// <param name="CheckSize">The side of a check box and of a radio button.</param>
/// <param name="ButtonMinWidth">The narrowest a text button gets.</param>
/// <param name="GrooveThickness">The thickness of a slider groove and of a progress bar.</param>
/// <param name="HandleSize">The side of a slider handle.</param>
/// <param name="ScrollBarWidth">The width of a scroll bar.</param>
/// <param name="RowHeight">The height of a menu or list row.</param>
/// <param name="IconSize">The side of an icon beside text.</param>
/// <param name="ShadowSize">How far the shadow of a menu or tool tip reaches.</param>
/// <param name="MarkLine">The thickness of the line that marks the chosen tab.</param>
[DebuggerDisplay("ControlMetrics: text {TextSize} px, controls {ControlHeight} px")]
public readonly record struct ControlMetrics(
    int TextSize,
    int ControlHeight,
    int Radius,
    int SmallRadius,
    int Line,
    int FocusLine,
    int Padding,
    int Spacing,
    int Margin,
    int CheckSize,
    int ButtonMinWidth,
    int GrooveThickness,
    int HandleSize,
    int ScrollBarWidth,
    int RowHeight,
    int IconSize,
    int ShadowSize,
    int MarkLine)
{
    /// <summary>The text size in points at a scale of one: 10 points, as Plasma's default interface font.</summary>
    private const double DefaultPoints = 10;

    /// <summary>The smallest text size in points.</summary>
    private const double MinPoints = 8;

    /// <summary>The largest text size in points.</summary>
    private const double MaxPoints = 28;

    /// <summary>The pixels of a point at a scale of one: 96 over 72.</summary>
    private const double PixelsPerPoint = 96.0 / 72.0;

    /// <summary>The control height at a scale of one.</summary>
    private const double ControlUnits = 34;

    /// <summary>The frame radius at a scale of one.</summary>
    private const double RadiusUnits = 8;

    /// <summary>The small radius at a scale of one.</summary>
    private const double SmallRadiusUnits = 5;

    /// <summary>The focus ring at a scale of one: two lines, so the keyboard's place is plain to low vision.</summary>
    private const double FocusUnits = 2;

    /// <summary>The padding at a scale of one.</summary>
    private const double PaddingUnits = 12;

    /// <summary>The spacing at a scale of one.</summary>
    private const double SpacingUnits = 8;

    /// <summary>The window margin at a scale of one.</summary>
    private const double MarginUnits = 14;

    /// <summary>The check box side at a scale of one.</summary>
    private const double CheckUnits = 18;

    /// <summary>The narrowest text button at a scale of one.</summary>
    private const double ButtonUnits = 80;

    /// <summary>The groove thickness at a scale of one.</summary>
    private const double GrooveUnits = 5;

    /// <summary>The slider handle at a scale of one.</summary>
    private const double HandleUnits = 18;

    /// <summary>The scroll bar width at a scale of one.</summary>
    private const double ScrollUnits = 14;

    /// <summary>The row height at a scale of one.</summary>
    private const double RowUnits = 32;

    /// <summary>The icon side at a scale of one.</summary>
    private const double IconUnits = 16;

    /// <summary>The shadow reach at a scale of one.</summary>
    private const double ShadowUnits = 16;

    /// <summary>The chosen tab mark at a scale of one.</summary>
    private const double MarkUnits = 3;

    /// <summary>Gets the default sizes: a scale of one and the default text.</summary>
    public static ControlMetrics Default { get; } = For(1);

    /// <summary>Gets the device pixels of one unit, as the display scales them, which content measured in points is drawn at.</summary>
    public double DisplayScale { get; init; } = 1;

    /// <summary>Makes the sizes for a display scale with the default text size.</summary>
    /// <param name="scale">The device pixels of one unit.</param>
    /// <returns>The sizes.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ControlMetrics For(double scale) => For(scale, DefaultPoints);

    /// <summary>Makes the sizes for a display scale and an interface text size.</summary>
    /// <param name="scale">The device pixels of one unit.</param>
    /// <param name="textPoints">The interface text size in points, kept between 8 and 28.</param>
    /// <returns>The sizes.</returns>
    public static ControlMetrics For(double scale, double textPoints)
    {
        var points = Math.Clamp(double.IsFinite(textPoints) ? textPoints : DefaultPoints, MinPoints, MaxPoints);
        var grow = Math.Max(1, points / DefaultPoints);
        var text = scale * grow;
        return new(
            Scaled(points * PixelsPerPoint, scale),
            Scaled(ControlUnits, text),
            Scaled(RadiusUnits, scale),
            Scaled(SmallRadiusUnits, scale),
            Scaled(1, scale),
            Scaled(FocusUnits, scale),
            Scaled(PaddingUnits, text),
            Scaled(SpacingUnits, text),
            Scaled(MarginUnits, text),
            Scaled(CheckUnits, text),
            Scaled(ButtonUnits, text),
            Scaled(GrooveUnits, scale),
            Scaled(HandleUnits, text),
            Scaled(ScrollUnits, scale),
            Scaled(RowUnits, text),
            Scaled(IconUnits, text),
            Scaled(ShadowUnits, scale),
            Scaled(MarkUnits, scale)) { DisplayScale = scale > 0 && double.IsFinite(scale) ? scale : 1 };
    }

    /// <summary>Scales a size, never to less than one pixel.</summary>
    /// <param name="units">The size at a scale of one.</param>
    /// <param name="scale">The scale.</param>
    /// <returns>The size in device pixels.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int Scaled(double units, double scale) => Math.Max(1, (int)Math.Round(units * scale));
}
