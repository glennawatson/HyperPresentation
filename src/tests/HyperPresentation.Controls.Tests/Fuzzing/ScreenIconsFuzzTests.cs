// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Icons;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks that the icons of the screens in a tree are held for exactly the elements that show, after any change of what shows, and let go of with the host.</summary>
public sealed class ScreenIconsFuzzTests
{
    /// <summary>The side of the frame.</summary>
    private const int Side = 16;

    /// <summary>The most panels in the tree.</summary>
    private const int MostPanels = 8;

    /// <summary>The most changes of what shows.</summary>
    private const int MostChanges = 8;

    /// <summary>The name of each screen.</summary>
    private const string ScreenName = "Screen";

    /// <summary>Gets how a panel hangs in the tree: which earlier panel holds it, whether it shows and whether it has a screen of icons.</summary>
    private static Gen<PanelSpec> Panels { get; } = Gen.Select(
        Gen.Int[0, MostPanels],
        Gen.Bool,
        Gen.Bool,
        static (parent, shown, screen) => new PanelSpec(parent, shown, screen));

    /// <summary>Verifies an element holds its icons exactly when it has a screen and it and its parents show, after any changes, and the host lets them go.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyTreeAndChanges_HoldIconsExactlyForWhatShows()
    {
        var checkedCases = 0;
        Gen.Select(Panels.Array[0, MostPanels], Gen.Int[0, MostPanels].Array[0, MostChanges]).Sample(
            (specs, changes) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var frame = new CpuFrame(Side, Side);
                using var set = new IconSet(BakeTarget.Vulkan, frame.Shapes);
                var panels = new List<Column> { Screened(true) };
                foreach (var spec in specs)
                {
                    var panel = spec.Screen ? Screened(spec.Shown) : new Column { IsVisible = spec.Shown };
                    panels[spec.Parent % panels.Count].Add(panel);
                    panels.Add(panel);
                }

                var host = ElementHost.Attach(panels[0], TestLook.For(frame.Shapes) with { Icons = set });
                var sound = Holds(panels);
                foreach (var change in changes)
                {
                    var panel = panels[change % panels.Count];
                    panel.IsVisible = !panel.IsVisible;
                    sound &= Holds(panels);
                }

                host.Dispose();
                return sound && set.Count == 0 && set.HeldBytes == 0 && panels.TrueForAll(static panel => panel.ElementState.IconLease is null);
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies missing elements or icons are refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Members_MissingElementOrIcons_AreRefused()
    {
        using var frame = new CpuFrame(Side, Side);
        using var set = new IconSet(BakeTarget.Vulkan, frame.Shapes);
        using var column = new Column();

        using (Assert.Multiple())
        {
            await Assert.That(() => ScreenIcons.Open(null!, set)).Throws<ArgumentNullException>();
            await Assert.That(() => ScreenIcons.Open(column, null!)).Throws<ArgumentNullException>();
            await Assert.That(static () => ScreenIcons.Release(null!)).Throws<ArgumentNullException>();
            await Assert.That(() => ScreenIcons.OpenAdded(null!, column)).Throws<ArgumentNullException>();
            await Assert.That(() => ScreenIcons.OpenAdded(column, null!)).Throws<ArgumentNullException>();
            await Assert.That(static () => ScreenIcons.VisibilityChanged(null!)).Throws<ArgumentNullException>();
        }
    }

    /// <summary>Makes a panel with a screen holding one icon.</summary>
    /// <param name="shown">Whether the panel shows.</param>
    /// <returns>The panel.</returns>
    private static Column Screened(bool shown)
    {
        var column = new Column { IsVisible = shown };
        column.ElementState.Screen = BakedBytes.Screen(ScreenName, BakeTarget.Vulkan, [new("mark", BakedSamples.SquareMask(BakeTarget.Vulkan))]);
        return column;
    }

    /// <summary>Checks each panel holds icons exactly when it has a screen and it and its parents show.</summary>
    /// <param name="panels">The panels, the root first.</param>
    /// <returns><see langword="true"/> when they do.</returns>
    private static bool Holds(List<Column> panels) =>
        panels.TrueForAll(static panel => (panel.ElementState.IconLease is not null) == (panel.ElementState.Screen is not null && Shows(panel)));

    /// <summary>Gets whether an element and all its parents show.</summary>
    /// <param name="element">The element.</param>
    /// <returns><see langword="true"/> when they do.</returns>
    private static bool Shows(IElement element)
    {
        for (var at = element; at is not null; at = at.ElementState.Parent)
        {
            if (!at.IsVisible)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>How a panel hangs in the tree.</summary>
    /// <param name="Parent">Which earlier panel holds it, counted from the root.</param>
    /// <param name="Shown">Whether it shows.</param>
    /// <param name="Screen">Whether it has a screen of icons.</param>
    private sealed record PanelSpec(int Parent, bool Shown, bool Screen);
}
