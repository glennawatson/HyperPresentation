// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperCodecs.Imaging;
using HyperPresentation.Controls.Theming;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the built-in themes: which palette each gives, that the high contrast ones read clearly, and how the system theme is found.</summary>
public sealed class ThemesTests
{
    /// <summary>The least contrast the high contrast themes give any text, as the WCAG AAA level asks.</summary>
    private const double LeastContrast = 7;

    /// <summary>A scheme file with a name and a dark window.</summary>
    private const string DarkScheme = "[General]\nName=Night\n[Colors:Window]\nBackgroundNormal=5,5,5\n";

    /// <summary>Verifies that each theme gives its own palette, and the system theme gives a palette.</summary>
    /// <param name="kind">The theme.</param>
    /// <param name="dark">Whether the palette is dark.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(ThemeKind.Light, false)]
    [Arguments(ThemeKind.Dark, true)]
    [Arguments(ThemeKind.HighContrast, false)]
    [Arguments(ThemeKind.HighContrastDark, true)]
    [Arguments(ThemeKind.System, false)]
    public async Task For_GivesTheThemesPalette(ThemeKind kind, bool dark)
    {
        var palette = Themes.For(kind);

        await Assert.That(palette.Name).IsNotEmpty();
        if (kind != ThemeKind.System)
        {
            await Assert.That(palette.IsDark).IsEqualTo(dark);
        }
    }

    /// <summary>Verifies that the light and dark themes are the calm schemes, and the high contrast ones are the high contrast schemes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task For_UsesTheSchemesOfEachTheme()
    {
        await Assert.That(Themes.For(ThemeKind.Light)).IsEqualTo(SoftPalettes.Light);
        await Assert.That(Themes.For(ThemeKind.Dark)).IsEqualTo(SoftPalettes.Dark);
        await Assert.That(Themes.For(ThemeKind.HighContrast)).IsEqualTo(HighContrastPalettes.Light);
        await Assert.That(Themes.For(ThemeKind.HighContrastDark)).IsEqualTo(HighContrastPalettes.Dark);
        await Assert.That(HighContrastPalettes.For(true)).IsEqualTo(HighContrastPalettes.Dark);
        await Assert.That(HighContrastPalettes.For(false)).IsEqualTo(HighContrastPalettes.Light);
    }

    /// <summary>Verifies that every text colour of every high contrast set reads against both of the set's backgrounds.</summary>
    /// <param name="dark">Whether to check the dark scheme.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task HighContrast_TextReadsAtTheAaaLevel(bool dark)
    {
        var palette = HighContrastPalettes.For(dark);
        ColorSet[] sets = [palette.Window, palette.Button, palette.View, palette.Selection, palette.Tooltip, palette.Header, palette.Complementary];

        foreach (var set in sets)
        {
            uint[] texts = [set.Foreground, set.InactiveForeground, set.ActiveForeground, set.LinkForeground, set.NegativeForeground, set.NeutralForeground, set.PositiveForeground];
            foreach (var text in texts)
            {
                await Assert.That(ColorMath.Contrast(text, set.Background)).IsGreaterThanOrEqualTo(LeastContrast);
                await Assert.That(ColorMath.Contrast(text, set.AlternateBackground)).IsGreaterThanOrEqualTo(LeastContrast);
            }
        }
    }

    /// <summary>Verifies that the system theme is the KDE scheme the file holds.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FollowSystem_ReadsTheKdeScheme()
    {
        var path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        await File.WriteAllTextAsync(path, DarkScheme);
        try
        {
            var palette = Themes.FollowSystem(path, null);

            await Assert.That(palette.Name).IsEqualTo("Night");
            await Assert.That(palette.IsDark).IsTrue();
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>Verifies that without a KDE scheme the GTK theme's dark variant gives the calm dark scheme, and anything else the calm light one.</summary>
    /// <param name="globals">The path of the KDE file, or none.</param>
    /// <param name="gtk">The GTK theme setting.</param>
    /// <param name="dark">Whether the calm dark scheme is expected.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(null, null, false)]
    [Arguments("", "", false)]
    [Arguments("", "Adwaita", false)]
    [Arguments("", "Adwaita:dark", true)]
    [Arguments("", "Breeze-Dark", true)]
    [Arguments("/no/such/kdeglobals", "Adwaita:DARK", true)]
    public async Task FollowSystem_FallsBackToTheGtkTheme(string? globals, string? gtk, bool dark)
    {
        var palette = Themes.FollowSystem(globals, gtk);

        await Assert.That(palette).IsEqualTo(dark ? SoftPalettes.Dark : SoftPalettes.Light);
    }

    /// <summary>Verifies that the system theme read from the machine's own settings gives a palette.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FollowSystem_ReadsTheMachinesSettings() => await Assert.That(Themes.FollowSystem().Name).IsNotEmpty();

    /// <summary>Verifies that a theme's name is read in any casing, and anything else is refused.</summary>
    /// <param name="name">The name.</param>
    /// <param name="expected">Whether it is a theme.</param>
    /// <param name="kind">The theme expected.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("dark", true, ThemeKind.Dark)]
    [Arguments("HighContrast", true, ThemeKind.HighContrast)]
    [Arguments("highcontrastdark", true, ThemeKind.HighContrastDark)]
    [Arguments("system", true, ThemeKind.System)]
    [Arguments("purple", false, ThemeKind.Light)]
    [Arguments("light, dark", false, ThemeKind.Light)]
    [Arguments("dark,1", false, ThemeKind.Light)]
    [Arguments("1", false, ThemeKind.Light)]
    [Arguments("99", false, ThemeKind.Light)]
    [Arguments("", false, ThemeKind.Light)]
    [Arguments(null, false, ThemeKind.Light)]
    public async Task TryParse_KnowsThemeNames(string? name, bool expected, ThemeKind kind)
    {
        var parsed = Themes.TryParse(name, out var found);

        await Assert.That(parsed).IsEqualTo(expected);
        await Assert.That(found).IsEqualTo(kind);
    }
}
