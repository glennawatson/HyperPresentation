// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Platform.Linux;

/// <summary>What the desktop portals say, kept apart because more than one key speaks of movement.</summary>
/// <param name="Theme">Light or dark surfaces.</param>
/// <param name="HighContrast">Whether more contrast was asked for.</param>
/// <param name="ReducedMotion">Whether the appearance settings ask for less movement.</param>
/// <param name="AnimationsOff">Whether GNOME's animations are switched off.</param>
/// <param name="TextScale">How much larger text is to be drawn.</param>
/// <param name="PowerSaving">Whether the power saver is on.</param>
[DebuggerDisplay("LinuxSettings: {Theme}")]
public sealed record LinuxSettings(
    SystemTheme Theme,
    bool HighContrast,
    bool ReducedMotion,
    bool AnimationsOff,
    double TextScale,
    bool PowerSaving)
{
    /// <summary>Gets the settings of a desktop that tells nothing.</summary>
    public static LinuxSettings Unknown { get; } = new(SystemTheme.Unknown, false, false, false, 1, false);

    /// <summary>Turns the settings into the preferences an app reads.</summary>
    /// <param name="locale">The language and region, which Linux fixes when the app starts.</param>
    /// <returns>The preferences.</returns>
    public SystemPreferences ToPreferences(string locale)
    {
        ArgumentNullException.ThrowIfNull(locale);
        return new(Theme, HighContrast, ReducedMotion || AnimationsOff, TextScale, locale, PowerSaving);
    }
}
