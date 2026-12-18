// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Theming;

/// <summary>The built-in themes: a basic set of colours for every control, chosen by name in a layout or by the app.</summary>
public enum ThemeKind
{
    /// <summary>The calm light scheme, which is the default look.</summary>
    Light = 0,

    /// <summary>The calm dark scheme.</summary>
    Dark = 1,

    /// <summary>Black text on white with strong outlines, for people who need the most contrast.</summary>
    HighContrast = 2,

    /// <summary>White text on black with a yellow accent, for people who need the most contrast in the dark.</summary>
    HighContrastDark = 3,

    /// <summary>The scheme the desktop is set to, where it can be read; the calm light scheme otherwise.</summary>
    System = 4,
}
