// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Theming;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the theme a host asks its window to be drawn in, and when it tells the window.</summary>
public sealed class ElementHostThemeTests
{
    /// <summary>The side of the window.</summary>
    private const int Side = 8;

    /// <summary>Verifies that each new theme is signalled once, that setting the same theme again signals nothing, and that going back to no theme signals nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Theme_ChangedSameAndCleared_SignalsOnlyEachNewTheme()
    {
        using var column = new Column();
        using var driver = new ElementDriver(column, Side, Side);
        var heard = new List<ThemeKind>();
        using var subscription = driver.Host.ThemeChanged.SubscribeSafe(heard.Add);

        driver.Host.Theme = ThemeKind.Dark;
        driver.Host.Theme = ThemeKind.Dark;
        driver.Host.Theme = null;
        var cleared = driver.Host.Theme;
        driver.Host.Theme = ThemeKind.HighContrast;

        using (Assert.Multiple())
        {
            await Assert.That(heard).IsEquivalentTo([ThemeKind.Dark, ThemeKind.HighContrast]);
            await Assert.That(cleared).IsNull();
        }
    }
}
