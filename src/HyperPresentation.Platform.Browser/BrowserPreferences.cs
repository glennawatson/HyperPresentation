// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Platform.Browser;

/// <summary>Turns the page's media queries into the preferences the controls follow.</summary>
public static class BrowserPreferences
{
    /// <summary>Makes the preferences from what the page reports.</summary>
    /// <param name="dark">Whether the person prefers dark colours.</param>
    /// <param name="contrast">Whether the person asks for more contrast.</param>
    /// <param name="reducedMotion">Whether the person asks for less motion.</param>
    /// <param name="locale">The page's language, such as <c>en-AU</c>.</param>
    /// <returns>The preferences. A browser scales text itself through the display scale, and tells a page nothing of power saving.</returns>
    public static SystemPreferences From(bool dark, bool contrast, bool reducedMotion, string locale) =>
        new(dark ? SystemTheme.Dark : SystemTheme.Light, contrast, reducedMotion, 1, locale, false);
}
