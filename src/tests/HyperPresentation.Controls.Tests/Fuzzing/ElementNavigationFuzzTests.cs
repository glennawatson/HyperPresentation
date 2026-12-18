// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Layout;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks how a navigation view measures itself and places its pane and pages, whatever the pages and the room.</summary>
public sealed class ElementNavigationFuzzTests
{
    /// <summary>The most pages.</summary>
    private const int MostPages = 5;

    /// <summary>The largest side of the room given.</summary>
    private const double MostRoom = 400;

    /// <summary>The side of the window.</summary>
    private const int Side = 120;

    /// <summary>Verifies a navigation view is never measured smaller than nothing, and measured larger when its pane is open.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Measure_AnyPages_IsNotNegativeAndGrowsWithAnOpenPane()
    {
        var checkedCases = 0;
        Gen.Select(ChartInputs.Names.Array[0, MostPages], Gen.Int[-1, MostPages]).Sample(
            (titles, selected) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var navigation = Make(titles, selected);
                using var driver = new ElementDriver(navigation, Side, Side);
                var look = driver.Host.Look;
                navigation.IsPaneOpen = false;
                var closed = ElementNavigation.Measure(look, navigation);
                navigation.IsPaneOpen = true;
                var open = ElementNavigation.Measure(look, navigation);
                return closed is { Width: >= 0, Height: >= 0 } && open.Width >= closed.Width && open.Height >= closed.Height;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies the pane and the pages sit inside the room, the pane is left of the pages, a closed pane has no place, and every page gets the same room.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Arrange_AnyPagesAndRoom_KeepsThePaneAndPagesInsideTheRoom()
    {
        var checkedCases = 0;
        Gen.Select(ChartInputs.Names.Array[0, MostPages], Gen.Int[-1, MostPages], Gen.Bool, Gen.Double[0, MostRoom], Gen.Double[0, MostRoom]).Sample(
            (titles, selected, open, width, height) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var navigation = Make(titles, selected);
                navigation.IsPaneOpen = open;
                using var driver = new ElementDriver(navigation, Side, Side);
                var look = driver.Host.Look;
                var room = new LayoutRect(0, 0, width, height);
                _ = ElementNavigation.Measure(look, navigation);
                ElementNavigation.Arrange(look, navigation, room);
                var content = ElementLayout.ContentOf(look, navigation, room);
                var pane = navigation.Pane.Bounds;
                if (open ? pane.Width > content.Width + FuzzNumbers.Tolerance : pane != default)
                {
                    return false;
                }

                LayoutRect[] pages = [.. navigation.Children.Skip(1).Select(static page => page.Bounds)];
                var inside = pages.Length == 0 || (pages[0].X >= pane.Right - FuzzNumbers.Tolerance && pages[0].Right <= content.Right + FuzzNumbers.Tolerance);
                return Array.TrueForAll(pages, page => page == pages[0]) && inside;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Makes a navigation view with a page per title.</summary>
    /// <param name="titles">The pages' titles.</param>
    /// <param name="selected">The page to select, which may be out of range.</param>
    /// <returns>The view.</returns>
    private static NavigationView Make(string[] titles, int selected)
    {
        var navigation = new NavigationView();
        foreach (var title in titles)
        {
            navigation.Add(new Label { Text = title, Name = title });
        }

        navigation.SelectedIndex = selected;
        return navigation;
    }
}
