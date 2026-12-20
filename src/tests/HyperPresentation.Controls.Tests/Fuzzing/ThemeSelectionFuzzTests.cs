// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using CsCheck;
using HyperCodecs.Imaging;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Gives theme names, theme kinds, desktop settings and palettes generated input.</summary>
public sealed class ThemeSelectionFuzzTests
{
    /// <summary>The contrast ratio the high contrast schemes must give text, the strictest level of the web accessibility guidelines.</summary>
    private const double HighContrastText = 7;

    /// <summary>The number of colours the KDE scheme file names for a colour set.</summary>
    private const int RoleCount = 11;

    /// <summary>The most characters of a generated name.</summary>
    private const int MostName = 14;

    /// <summary>The longest list of avatar colours generated.</summary>
    private const int MostHues = 4;

    /// <summary>The theme kinds and the palettes they pick, other than the one that follows the desktop.</summary>
    private static readonly ThemePick[] Picks =
    [
        new(ThemeKind.Light, SoftPalettes.Light),
        new(ThemeKind.Dark, SoftPalettes.Dark),
        new(ThemeKind.HighContrast, HighContrastPalettes.Light),
        new(ThemeKind.HighContrastDark, HighContrastPalettes.Dark),
    ];

    /// <summary>Gets the colour sets of a palette, with a name for each.</summary>
    private static Gen<ControlPalette> Palettes => PainterInputs.Palettes;

    /// <summary>Gets what follows a theme's name: nothing most of the time, else spaces, a list or other text that makes it no theme's name.</summary>
    private static Gen<string> Decorations => Gen.Frequency(
        (FuzzCounts.Common, Gen.Const(string.Empty)),
        (FuzzCounts.Common, Gen.OneOf(" ", ",Dark", ", Light", ",1", "\0", "x", "-dark", "\U0000202E")));

    /// <summary>Verifies a theme kind gives the palette of its name, and a number that names no theme gives the light one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyThemeKind_GivesItsPalette()
    {
        var checkedCases = 0;
        Gen.Select(Gen.OneOf(Picks), Gen.Int).Sample(
            (pick, number) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var undefined = (ThemeKind)number;
                var expected = Enum.IsDefined(undefined) ? null : SoftPalettes.Light;
                return Themes.For(pick.Kind) == pick.Palette
                    && (expected is null || Themes.For(undefined) == expected)
                    && Themes.For(ThemeKind.System) is not null;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies a theme name is read in any casing, a number or anything else is refused, and a refusal says the light theme.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyName_IsReadOnlyWhenItNamesATheme()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Enum<ThemeKind>(), Gen.Bool, Decorations, Gen.Int).Sample(
            (kind, upper, decoration, number) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var name = upper ? kind.ToString().ToUpperInvariant() : kind.ToString();
                var read = Themes.TryParse(name, out var parsed);
                var decorated = $"{name}{decoration}";
                var junk = Themes.TryParse(decorated, out var junkKind);
                var numeric = Themes.TryParse(number.ToString(System.Globalization.CultureInfo.InvariantCulture), out var numericKind);
                var isName = string.IsNullOrWhiteSpace(decoration);
                var refusedNull = Themes.TryParse(null, out var none);
                return read && parsed == kind
                    && junk == isName && (junk || junkKind == ThemeKind.Light)
                    && !numeric && numericKind == ThemeKind.Light
                    && !refusedNull && none == ThemeKind.Light;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies a desktop with no readable colour scheme is dark exactly when the GTK theme name ends in dark, in any casing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyGtkTheme_IsDarkOnlyWhenItEndsInDark()
    {
        var checkedCases = 0;
        Gen.Select(FuzzValues.Text, Gen.Bool, Gen.Bool, Gen.String[Gen.Char.AlphaNumeric, 0, MostName]).Sample(
            (text, makeDark, upper, stem) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var theme = makeDark ? $"{stem}{(upper ? "DARK" : "dark")}" : text;
                var dark = theme is { Length: > 0 } && theme.EndsWith("dark", StringComparison.OrdinalIgnoreCase);
                var expected = dark ? SoftPalettes.Dark : SoftPalettes.Light;
                return Themes.FollowSystem(null, theme) == expected
                    && Themes.FollowSystem(string.Empty, theme) == expected
                    && Themes.FollowSystem(NoSuchFile(stem), theme) == expected;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies a palette's accent is its button focus colour, it is high contrast when its window set is, and its avatar colours are refused when empty or missing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyPalette_HasItsAccentContrastAndAvatarHues()
    {
        var checkedCases = 0;
        Gen.Select(Palettes, Gen.UInt.Array[0, MostHues], Gen.Bool).Sample(
            (palette, hues, missing) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var refused = false;
                try
                {
                    _ = (palette with { AvatarHues = missing ? null! : hues }).AvatarHues;
                }
                catch (ArgumentException)
                {
                    refused = true;
                }

                var accepted = !missing && hues.Length > 0;
                return palette.Accent == palette.Button.FocusDecoration
                    && palette.IsHighContrast == palette.Window.IsHighContrast
                    && palette.AvatarHues.Count > 0
                    && refused != accepted
                    && (!accepted || (palette with { AvatarHues = hues }).AvatarHues.SequenceEqual(hues));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies the high contrast schemes give text a contrast of at least seven against its own background in every colour set, and pick by brightness.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyHighContrastScheme_KeepsTextReadable()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Bool, Gen.Int[0, RoleCount - 1]).Sample(
            (dark, which) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var palette = HighContrastPalettes.For(dark);
                ColorSet[] sets = [palette.Window, palette.Button, palette.View, palette.Selection, palette.Tooltip, palette.Header, palette.Complementary];
                var set = sets[which % sets.Length];
                return palette.IsDark == dark
                    && palette.IsHighContrast
                    && ReferenceEquals(palette, dark ? HighContrastPalettes.Dark : HighContrastPalettes.Light)
                    && ColorMath.Contrast(set.Foreground, set.Background) >= HighContrastText;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies each colour role's place picks the KDE key of that role's name, and every key is spelled once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRole_HasItsKdeKey()
    {
        var checkedCases = 0;
        int[] places =
        [
            SchemeRoles.Background,
            SchemeRoles.AlternateBackground,
            SchemeRoles.Foreground,
            SchemeRoles.InactiveForeground,
            SchemeRoles.ActiveForeground,
            SchemeRoles.LinkForeground,
            SchemeRoles.NegativeForeground,
            SchemeRoles.NeutralForeground,
            SchemeRoles.PositiveForeground,
            SchemeRoles.FocusDecoration,
            SchemeRoles.HoverDecoration,
        ];
        string[] names =
        [
            "BackgroundNormal",
            "BackgroundAlternate",
            "ForegroundNormal",
            "ForegroundInactive",
            "ForegroundActive",
            "ForegroundLink",
            "ForegroundNegative",
            "ForegroundNeutral",
            "ForegroundPositive",
            "DecorationFocus",
            "DecorationHover",
        ];
        Gen.Int[0, RoleCount - 1].Sample(
            role =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return places[role] == role
                    && Encoding.UTF8.GetString(SchemeRoles.Keys[places[role]]) == names[role]
                    && SchemeRoles.Keys.Count(key => key.AsSpan().SequenceEqual(SchemeRoles.Keys[role])) == 1
                    && SchemeRoles.Keys.Length == RoleCount;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Makes the path of a colour scheme file that is not there.</summary>
    /// <param name="stem">A name the file is given.</param>
    /// <returns>The path.</returns>
    private static string NoSuchFile(string stem) => Path.Combine(Path.GetTempPath(), "no-such-folder", $"{stem}.kdeglobals");

    /// <summary>A theme kind and the palette it picks.</summary>
    /// <param name="Kind">The theme.</param>
    /// <param name="Palette">The palette.</param>
    private sealed record ThemePick(ThemeKind Kind, ControlPalette Palette);
}
