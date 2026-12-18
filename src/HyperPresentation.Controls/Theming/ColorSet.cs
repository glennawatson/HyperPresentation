// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Theming;

/// <summary>
/// The colours of one KDE colour set, such as the colours of buttons or of views, as 0xAARRGGBB. The roles are the ones a KDE
/// colour scheme names in each of its <c>[Colors:...]</c> groups, so a scheme read from KDE keeps its meaning here.
/// </summary>
/// <param name="Background">The normal background.</param>
/// <param name="AlternateBackground">The background of every other row, and of a pressed control.</param>
/// <param name="Foreground">The normal text.</param>
/// <param name="InactiveForeground">Secondary and disabled text.</param>
/// <param name="ActiveForeground">Text that is being acted on.</param>
/// <param name="LinkForeground">Links.</param>
/// <param name="NegativeForeground">Errors and destructive actions.</param>
/// <param name="NeutralForeground">Warnings.</param>
/// <param name="PositiveForeground">Success.</param>
/// <param name="FocusDecoration">The ring of the control the keyboard is on, and the accent.</param>
/// <param name="HoverDecoration">The outline of the control under the pointer.</param>
[DebuggerDisplay("ColorSet: background {Background,h}, text {Foreground,h}")]
public readonly record struct ColorSet(
    uint Background,
    uint AlternateBackground,
    uint Foreground,
    uint InactiveForeground,
    uint ActiveForeground,
    uint LinkForeground,
    uint NegativeForeground,
    uint NeutralForeground,
    uint PositiveForeground,
    uint FocusDecoration,
    uint HoverDecoration)
{
    /// <summary>
    /// Gets a value indicating whether the set is of a high contrast scheme. Frames, outlines and grooves are then drawn in the full text
    /// colour instead of a soft mix of it, so every one of them keeps at least 3:1 against the background.
    /// </summary>
    public bool IsHighContrast { get; init; }
}
