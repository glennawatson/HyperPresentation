// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace HyperPresentation.Controls.Theming;

/// <summary>The sizes one density gives controls, at a display scale of one and the default text.</summary>
/// <param name="Control">The height of a button, field, combo box and tab.</param>
/// <param name="Row">The height of a menu or list row.</param>
/// <param name="Radius">The corner radius of frames.</param>
/// <param name="SmallRadius">The corner radius of check boxes and menu highlights.</param>
/// <param name="Padding">The space between a control's edge and its text.</param>
/// <param name="Spacing">The space between controls.</param>
/// <param name="Margin">The space between a window's edge and its controls.</param>
/// <param name="Check">The side of a check box.</param>
/// <param name="Button">The narrowest a text button gets.</param>
/// <param name="Groove">The thickness of a groove.</param>
/// <param name="Handle">The side of a slider handle.</param>
/// <param name="Scroll">The width of a scroll bar.</param>
/// <param name="Shadow">The reach of a popup's shadow.</param>
/// <param name="Mark">The thickness of the chosen tab's mark.</param>
[DebuggerDisplay("DensityUnits: controls {Control}, rows {Row}, radius {Radius}")]
internal readonly record struct DensityUnits(
    double Control,
    double Row,
    double Radius,
    double SmallRadius,
    double Padding,
    double Spacing,
    double Margin,
    double Check,
    double Button,
    double Groove,
    double Handle,
    double Scroll,
    double Shadow,
    double Mark)
{
    /// <summary>The compact sizes: nothing pressed is under the 24 units WCAG 2.2 asks of a target.</summary>
    private static readonly DensityUnits Compact = new(
        Control: 28,
        Row: 26,
        Radius: 3,
        SmallRadius: 2,
        Padding: 8,
        Spacing: 6,
        Margin: 10,
        Check: 16,
        Button: 72,
        Groove: 4,
        Handle: 16,
        Scroll: 12,
        Shadow: 8,
        Mark: 2);

    /// <summary>The comfortable sizes.</summary>
    private static readonly DensityUnits Comfortable = new(
        Control: 34,
        Row: 32,
        Radius: 4,
        SmallRadius: 3,
        Padding: 12,
        Spacing: 8,
        Margin: 14,
        Check: 18,
        Button: 80,
        Groove: 5,
        Handle: 18,
        Scroll: 14,
        Shadow: 10,
        Mark: 3);

    /// <summary>Gets the sizes of a density.</summary>
    /// <param name="density">The density.</param>
    /// <returns>The sizes; the compact ones for a value that names none.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static DensityUnits Of(ControlDensity density) => density == ControlDensity.Comfortable ? Comfortable : Compact;
}
