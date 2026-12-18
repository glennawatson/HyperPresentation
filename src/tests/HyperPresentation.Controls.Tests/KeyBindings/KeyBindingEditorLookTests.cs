// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Core.Input;
using static HyperPresentation.Controls.Tests.KeyBindings.EditorRig;

namespace HyperPresentation.Controls.Tests.KeyBindings;

/// <summary>
/// Checks the key binding editor fits its window and keeps its buttons large enough to hit in every theme at normal and double text
/// size, with a clash showing and a category open. Set HYPERPRESENTATION_SHOTS to a folder to also save each view as a PNG to look at.
/// </summary>
public sealed class KeyBindingEditorLookTests
{
    /// <summary>The window's width.</summary>
    private const int WindowWidth = 1000;

    /// <summary>The window's height.</summary>
    private const int WindowHeight = 900;

    /// <summary>How many percent a text scale of one is.</summary>
    private const double Percent = 100;

    /// <summary>The usual text size in points.</summary>
    private const double TextPoints = 10;

    /// <summary>The smallest side of anything a person must press, in pixels, as the WCAG target size rule asks.</summary>
    private const double SmallestTarget = 24;

    /// <summary>Verifies the editor fits the window and its buttons are large enough in every theme and text size, in both views.</summary>
    /// <param name="theme">The theme.</param>
    /// <param name="textScale">How many times larger than usual the text is.</param>
    /// <param name="open">Whether a category is open and a clash is showing.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(ThemeKind.Light, 1.0, false)]
    [Arguments(ThemeKind.Light, 1.0, true)]
    [Arguments(ThemeKind.Light, 2.0, false)]
    [Arguments(ThemeKind.Light, 2.0, true)]
    [Arguments(ThemeKind.Dark, 1.0, false)]
    [Arguments(ThemeKind.Dark, 1.0, true)]
    [Arguments(ThemeKind.Dark, 2.0, false)]
    [Arguments(ThemeKind.Dark, 2.0, true)]
    [Arguments(ThemeKind.HighContrast, 1.0, false)]
    [Arguments(ThemeKind.HighContrast, 1.0, true)]
    [Arguments(ThemeKind.HighContrast, 2.0, false)]
    [Arguments(ThemeKind.HighContrast, 2.0, true)]
    [Arguments(ThemeKind.HighContrastDark, 1.0, false)]
    [Arguments(ThemeKind.HighContrastDark, 1.0, true)]
    [Arguments(ThemeKind.HighContrastDark, 2.0, false)]
    [Arguments(ThemeKind.HighContrastDark, 2.0, true)]
    public async Task Editor_FitsAndHasLargeTargets(ThemeKind theme, double textScale, bool open)
    {
        using var rig = new EditorRig(WindowWidth, WindowHeight);
        using var resources = BackendResources.Create(rig.Driver.Frame.Backend);
        var palette = Themes.For(theme);
        rig.Driver.Host.Look = new(palette, ControlMetrics.For(1, TextPoints * textScale), resources.Shapes, resources.Text);
        if (open)
        {
            ShowAnOpenGroupAndAClash(rig);
        }

        rig.Driver.Paint(palette.Window.Background);
        var outside = Collect<IElement>(rig.Editor).FindAll(static e => e is Button or TextField or ShortcutField or Expander && e.IsVisible && !IsInside(e));
        var small = Collect<Button>(rig.Editor).FindAll(static b => b.IsVisible && b.Bounds.Width > 0 && b.Bounds.Height < SmallestTarget);
        if (Environment.GetEnvironmentVariable("HYPERPRESENTATION_SHOTS") is { Length: > 0 } folder)
        {
            _ = Directory.CreateDirectory(folder);
            await rig.Driver.Frame.SaveAsync(Path.Combine(folder, $"{theme}-{textScale * Percent:0}-{(open ? "open" : "collapsed")}.png"), CancellationToken.None);
        }

        await Assert.That(outside).IsEmpty();
        await Assert.That(small).IsEmpty();
    }

    /// <summary>Opens the File and view groups and shows the clash panel for Save.</summary>
    /// <param name="rig">The rig.</param>
    private static void ShowAnOpenGroupAndAClash(EditorRig rig)
    {
        foreach (var expander in Collect<Expander>(rig.Editor).FindAll(static e => e.Header.StartsWith("File", StringComparison.Ordinal) || e.Header.StartsWith("Moving", StringComparison.Ordinal)))
        {
            expander.Expand(true);
        }

        Find<Button>(rig.Editor, static b => b.Text == "Change Save")!.Click();
        _ = rig.Driver.Key(Key.O, KeyModifiers.Control);
    }

    /// <summary>Gets whether an element lies across the window's width.</summary>
    /// <param name="element">The element.</param>
    /// <returns><see langword="true"/> when its sides are inside the window.</returns>
    private static bool IsInside(IElement element) => element.Bounds.X >= 0 && element.Bounds.X + element.Bounds.Width <= WindowWidth;
}
