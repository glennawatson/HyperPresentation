// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Windowing.Windows;

/// <summary>What a person has asked of the whole system. What a system does not tell stays at the value of <see cref="Unknown"/>.</summary>
/// <param name="Theme">Light or dark surfaces.</param>
/// <param name="HighContrast">Whether more contrast was asked for.</param>
/// <param name="ReducedMotion">Whether less movement was asked for.</param>
/// <param name="TextScale">How much larger text is to be drawn, where 1 is the usual size. This is apart from the display's scale.</param>
/// <param name="Locale">The language and region, such as <c>en-AU</c>, or empty when unknown.</param>
/// <param name="PowerSaving">Whether the system is saving power, so work that can wait should.</param>
[DebuggerDisplay("SystemPreferences: {Theme}, {Locale}")]
public sealed record SystemPreferences(
    SystemTheme Theme,
    bool HighContrast,
    bool ReducedMotion,
    double TextScale,
    string Locale,
    bool PowerSaving)
{
    /// <summary>Gets the preferences of a system that tells nothing.</summary>
    public static SystemPreferences Unknown { get; } = new(SystemTheme.Unknown, false, false, 1, string.Empty, false);
}
