// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Binding;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Testing;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that a layout's theme draws the window in the theme's palette, now or once the tree is in a window.</summary>
public sealed class WindowThemesTests
{
    /// <summary>The windows' width.</summary>
    private const int Width = 320;

    /// <summary>The windows' height.</summary>
    private const int Height = 240;

    /// <summary>Verifies that each new theme restyles the window, keeps the palette in the options, and a repeated theme changes nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Follow_RestylesTheWindowForEachTheme()
    {
        using var window = new FakeWindow(Width, Height);
        using var content = new Column();
        using var ui = UiWindow.Attach(window, content, new("Show", 0, 0));
        using var themes = new Signal<ThemeKind>();
        var errors = new List<Exception>();
        using var following = WindowThemes.Follow(content, themes, errors.Add);

        themes.OnNext(ThemeKind.Dark);
        var dark = ui.Host.Look.Palette;
        themes.OnNext(ThemeKind.Dark);
        themes.OnNext(ThemeKind.HighContrast);

        await Assert.That(errors).IsEmpty();
        await Assert.That(dark).IsEqualTo(SoftPalettes.Dark);
        await Assert.That(ui.Host.Theme).IsEqualTo(ThemeKind.HighContrast);
        await Assert.That(ui.Host.Look.Palette).IsEqualTo(HighContrastPalettes.Light);
        await Assert.That(ui.Options.Palette).IsEqualTo(HighContrastPalettes.Light);
    }

    /// <summary>Verifies that a theme given before the tree is in a window waits for it, and the window opens in it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Follow_WaitsForTheWindow()
    {
        using var window = new FakeWindow(Width, Height);
        using var outer = new Column();
        var inner = new Column();
        outer.Add(inner);
        var errors = new List<Exception>();
        using var ignored = WindowThemes.Follow(inner, Signal.Return(ThemeKind.Dark), errors.Add);
        using var themes = WindowThemes.Follow(outer, Signal.Return(ThemeKind.HighContrastDark), errors.Add);
        var waiting = outer.ElementState.WaitingTheme;

        using var ui = UiWindow.Attach(window, outer, new("Show", 0, 0));

        await Assert.That(errors).IsEmpty();
        await Assert.That(inner.ElementState.WaitingTheme).IsNull();
        await Assert.That(waiting).IsEqualTo(ThemeKind.HighContrastDark);
        await Assert.That(outer.ElementState.WaitingTheme).IsNull();
        await Assert.That(ui.Host.Look.Palette).IsEqualTo(HighContrastPalettes.Dark);
        await Assert.That(ui.Options.Palette).IsEqualTo(HighContrastPalettes.Dark);
    }

    /// <summary>Verifies that a tree that asked for no theme keeps the colours the window opened with.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NoTheme_KeepsTheOptionsPalette()
    {
        using var window = new FakeWindow(Width, Height);
        using var content = new Column();
        using var ui = UiWindow.Attach(window, content, new("Show", 0, 0) { Palette = SoftPalettes.Dark });

        await Assert.That(ui.Host.Theme).IsNull();
        await Assert.That(ui.Host.Look.Palette).IsEqualTo(SoftPalettes.Dark);
    }

    /// <summary>Verifies that the follower refuses missing arguments.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Follow_RefusesMissingArguments()
    {
        using var content = new Column();
        var themes = Signal.Return(ThemeKind.Dark);

        await Assert.That(() => WindowThemes.Follow(null!, themes, static _ => { })).Throws<ArgumentNullException>();
        await Assert.That(() => WindowThemes.Follow(content, null!, static _ => { })).Throws<ArgumentNullException>();
        await Assert.That(() => WindowThemes.Follow(content, themes, null!)).Throws<ArgumentNullException>();
    }
}
