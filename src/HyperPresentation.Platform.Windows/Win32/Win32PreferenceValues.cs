// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Platform.Windows.Win32;

/// <summary>The values Windows gives for a person's preferences, before they are read as preferences.</summary>
/// <param name="AppsUseLightTheme">The personalisation value of that name, or a negative number when it is missing.</param>
/// <param name="HighContrastFlags">The flags of SPI_GETHIGHCONTRAST.</param>
/// <param name="ClientAreaAnimation">The value of SPI_GETCLIENTAREAANIMATION.</param>
/// <param name="TextScalePercent">The accessibility text size in percent, or 0 when it is missing.</param>
/// <param name="Locale">The user's locale name.</param>
/// <param name="SystemStatusFlag">The battery saver flag of the system's power status.</param>
[DebuggerDisplay("Win32PreferenceValues: {Locale}")]
public readonly record struct Win32PreferenceValues(
    long AppsUseLightTheme,
    uint HighContrastFlags,
    bool ClientAreaAnimation,
    uint TextScalePercent,
    string Locale,
    byte SystemStatusFlag);
