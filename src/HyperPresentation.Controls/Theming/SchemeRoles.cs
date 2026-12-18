// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Theming;

/// <summary>The keys of a KDE colour set, in the order of <see cref="ColorSet"/>, and each role's place in that order.</summary>
public static class SchemeRoles
{
    /// <summary>The place of the normal background.</summary>
    public static readonly int Background;

    /// <summary>The place of the alternate background.</summary>
    public static readonly int AlternateBackground = 1;

    /// <summary>The place of the normal text.</summary>
    public static readonly int Foreground = 2;

    /// <summary>The place of the inactive text.</summary>
    public static readonly int InactiveForeground = 3;

    /// <summary>The place of the active text.</summary>
    public static readonly int ActiveForeground = 4;

    /// <summary>The place of the link text.</summary>
    public static readonly int LinkForeground = 5;

    /// <summary>The place of the negative text.</summary>
    public static readonly int NegativeForeground = 6;

    /// <summary>The place of the neutral text.</summary>
    public static readonly int NeutralForeground = 7;

    /// <summary>The place of the positive text.</summary>
    public static readonly int PositiveForeground = 8;

    /// <summary>The place of the focus decoration.</summary>
    public static readonly int FocusDecoration = 9;

    /// <summary>The place of the hover decoration.</summary>
    public static readonly int HoverDecoration = 10;

    /// <summary>Gets the keys as a KDE file spells them, made once.</summary>
    public static byte[][] Keys { get; } =
    [
        "BackgroundNormal"u8.ToArray(),
        "BackgroundAlternate"u8.ToArray(),
        "ForegroundNormal"u8.ToArray(),
        "ForegroundInactive"u8.ToArray(),
        "ForegroundActive"u8.ToArray(),
        "ForegroundLink"u8.ToArray(),
        "ForegroundNegative"u8.ToArray(),
        "ForegroundNeutral"u8.ToArray(),
        "ForegroundPositive"u8.ToArray(),
        "DecorationFocus"u8.ToArray(),
        "DecorationHover"u8.ToArray(),
    ];
}
