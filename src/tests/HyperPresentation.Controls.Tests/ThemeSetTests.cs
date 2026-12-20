// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperCodecs.Imaging;
using HyperPresentation.Controls.Theming;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks an app's changes to the built-in themes: what is changed, what is kept, and that text stays readable.</summary>
public sealed class ThemeSetTests
{
    /// <summary>The least contrast text has, as WCAG AA asks.</summary>
    private const double LeastContrast = 4.5;

    /// <summary>A pale accent, which white text does not read on.</summary>
    private const uint Pale = 0xFFF0E0A0;

    /// <summary>A background.</summary>
    private const uint Slate = 0xFF203040;

    /// <summary>A text colour.</summary>
    private const uint Cream = 0xFFFFF8E0;

    /// <summary>The name used for a tone and a style.</summary>
    private const string Name = "save";

    /// <summary>The largest corner radius tried.</summary>
    private const int Round = 9;

    /// <summary>Gets changes to a theme.</summary>
    private static ThemeColors Changes { get; } = new()
    {
        Accent = Pale,
        Header = new(Slate, Cream),
        Tones = IconTones.Of([new(Name, Slate)]),
        Styles = ControlStyles.Of([new(Name, new() { Foreground = Cream })]),
    };

    /// <summary>Verifies the built-in set gives the built-in palettes, and a changed set leaves it alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BuiltIn_ChangesNothing()
    {
        _ = ThemeSet.BuiltIn.With(ThemeKind.Light, Changes);

        await Assert.That(ThemeSet.BuiltIn.For(ThemeKind.Light)).IsSameReferenceAs(SoftPalettes.Light);
        await Assert.That(ThemeSet.BuiltIn.For(ThemeKind.Dark)).IsSameReferenceAs(SoftPalettes.Dark);
    }

    /// <summary>Verifies a changed theme has the app's colours, tones and styles, keeps the rest, and leaves the other themes as they are.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ChangedTheme_TakesOnlyWhatTheAppGives()
    {
        var set = ThemeSet.BuiltIn.With(ThemeKind.Light, Changes);

        var palette = set.For(ThemeKind.Light);

        await Assert.That(palette.Accent).IsEqualTo(Pale);
        await Assert.That(palette.Header.Background).IsEqualTo(Slate);
        await Assert.That(palette.Header.Foreground).IsEqualTo(Cream);
        await Assert.That(palette.Window.Background).IsEqualTo(SoftPalettes.Light.Window.Background);
        await Assert.That(palette.Tones.TryFind(Name, out var tone)).IsTrue();
        await Assert.That(tone).IsEqualTo(Slate);
        await Assert.That(palette.Styles.Find(Name)).IsNotNull();
        await Assert.That(set.For(ThemeKind.Dark)).IsSameReferenceAs(SoftPalettes.Dark);
    }

    /// <summary>Verifies text on an accent it would not read on is darkened until it does.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Accent_KeepsTheTextOnItReadable()
    {
        var palette = ThemeSet.BuiltIn.With(ThemeKind.Light, Changes).For(ThemeKind.Light);

        await Assert.That(ColorMath.Contrast(palette.Selection.Foreground, palette.Selection.Background)).IsGreaterThanOrEqualTo(LeastContrast);
    }

    /// <summary>Verifies a palette read from the desktop keeps its colours and takes the app's tones and styles for light or dark.</summary>
    /// <param name="dark">Whether the desktop is dark.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DesktopPalette_KeepsItsColours(bool dark)
    {
        var desktop = dark ? BreezePalettes.Dark : BreezePalettes.Light;
        var set = ThemeSet.BuiltIn.With(dark ? ThemeKind.Dark : ThemeKind.Light, Changes);

        var palette = set.Adapt(ThemeKind.System, desktop);

        await Assert.That(palette.Accent).IsEqualTo(desktop.Accent);
        await Assert.That(palette.Header).IsEqualTo(desktop.Header);
        await Assert.That(palette.Tones.Count).IsEqualTo(1);
        await Assert.That(palette.Styles.Count).IsEqualTo(1);
        await Assert.That(ThemeSet.BuiltIn.Adapt(ThemeKind.System, desktop)).IsSameReferenceAs(desktop);
    }

    /// <summary>Verifies a style's radius follows the display scale and is never negative, and no radius keeps the theme's.</summary>
    /// <param name="scale">The display scale.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(1)]
    [Arguments(2)]
    public async Task StyleRadius_FollowsTheScale(int scale)
    {
        var metrics = ControlMetrics.For(scale);

        await Assert.That(new ControlStyle { Radius = Round }.ApplyTo(metrics).Radius).IsEqualTo(Round * scale);
        await Assert.That(new ControlStyle { Radius = 0 }.ApplyTo(metrics).SmallRadius).IsEqualTo(0);
        await Assert.That(new ControlStyle { Radius = -1 }.ApplyTo(metrics).Radius).IsEqualTo(0);
        await Assert.That(new ControlStyle().ApplyTo(metrics)).IsEqualTo(metrics);
    }

    /// <summary>Verifies nothing given is refused rather than failing later.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Nothing_IsRefused()
    {
        await Assert.That(static () => ThemeSet.BuiltIn.With(ThemeKind.Light, null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => ControlStyles.Of(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => SoftPalettes.Light with { Styles = null! }).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies the comfortable density gives every control more room than the compact one, and neither gives a target under 24 units.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Comfortable_GivesMoreRoom()
    {
        const double Points = 10;
        const int LeastTarget = 24;
        var compact = ControlMetrics.For(1, Points, ControlDensity.Compact);
        var comfortable = ControlMetrics.For(1, Points, ControlDensity.Comfortable);

        await Assert.That(compact).IsEqualTo(ControlMetrics.Default);
        await Assert.That(comfortable.ControlHeight).IsGreaterThan(compact.ControlHeight);
        await Assert.That(comfortable.RowHeight).IsGreaterThan(compact.RowHeight);
        await Assert.That(comfortable.Spacing).IsGreaterThan(compact.Spacing);
        await Assert.That(Math.Min(compact.ControlHeight, compact.RowHeight)).IsGreaterThanOrEqualTo(LeastTarget);
    }
}
