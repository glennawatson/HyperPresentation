// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Layout;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks a navigation view lists its pages down the side and shows, draws and reaches only the page chosen.</summary>
public sealed class NavigationViewTests
{
    /// <summary>The frame's width.</summary>
    private const int Width = 640;

    /// <summary>The frame's height.</summary>
    private const int Height = 480;

    /// <summary>The first page's header.</summary>
    private const string General = "General";

    /// <summary>The second page's header.</summary>
    private const string Reading = "Reading";

    /// <summary>The second page.</summary>
    private const int Second = 1;

    /// <summary>Checks choosing a page in the list shows it, signals it, and moves the keyboard into it rather than another page.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Choosing_ShowsOnlyThatPage()
    {
        var parts = Pages();
        using var navigation = parts.View;
        using var driver = new ElementDriver(navigation, Width, Height);
        var chosen = new List<int>();
        using var watch = navigation.SelectedIndexChanged.SubscribeSafe(chosen.Add);
        driver.Layout();
        var firstShown = Shown(navigation);

        driver.Host.Focus(navigation.Pane);
        _ = driver.Key(Key.Down);
        driver.Paint();
        var secondShown = Shown(navigation);
        _ = driver.Key(Key.Tab);
        var focused = driver.Host.Focused;
        var hit = ElementInput.HitTest(driver.Host, ElementDriver.MiddleX(parts.Second), ElementDriver.MiddleY(parts.Second));

        await Assert.That(firstShown).IsSameReferenceAs(parts.FirstPage);
        await Assert.That(secondShown).IsSameReferenceAs(parts.SecondPage);
        await Assert.That(chosen).IsEquivalentTo([Second]);
        await Assert.That(focused).IsSameReferenceAs(parts.Second);
        await Assert.That(hit).IsSameReferenceAs(parts.Second);
        await Assert.That(parts.First.Bounds).IsEqualTo(parts.Second.Bounds);
        await Assert.That(navigation.SelectedPage).IsSameReferenceAs(parts.SecondPage);
    }

    /// <summary>Checks a page chosen from code before the pages are added shows once they are, and the list follows header changes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CodeChoice_AndHeaders_ReachTheList()
    {
        using var navigation = new NavigationView { SelectedIndex = Second };
        var first = new TabPage { Header = General };
        var second = new TabPage { Header = Reading };
        navigation.Add(first);
        navigation.Add(second);
        using var driver = new ElementDriver(navigation, Width, Height);

        driver.Layout();
        var listed = navigation.Pane.SelectedIndex;
        var items = navigation.Pane.Items;
        second.Header = "Reading aids";
        driver.Layout();
        var renamed = navigation.Pane.Items[Second];
        driver.Layout();
        var kept = navigation.Pane.Items;
        navigation.SelectedIndex = -1;
        var below = navigation.SelectedIndex;
        navigation.SelectedIndex = navigation.PageCount + 1;
        driver.Layout();

        await Assert.That(listed).IsEqualTo(Second);
        await Assert.That(items).IsEquivalentTo([General, Reading]);
        await Assert.That(renamed).IsEqualTo("Reading aids");
        await Assert.That(kept).IsSameReferenceAs(navigation.Pane.Items);
        await Assert.That(below).IsEqualTo(0);
        await Assert.That(navigation.SelectedIndex).IsEqualTo(navigation.PageCount - 1);
        await Assert.That(navigation.PageAt(navigation.PageCount)).IsNull();
        await Assert.That(LaidOut(new())).IsEqualTo(0);
        await Assert.That(LaidOut(new NavigationView { SelectedIndex = Second + 1 }, new TabPage { Header = General })).IsEqualTo(0);
        await Assert.That(new NavigationView().SelectedPage).IsNull();
    }

    /// <summary>Checks closing the list gives the page the whole room and takes the list out of the layout.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ClosedPane_GivesThePageTheRoom()
    {
        var parts = Pages();
        using var navigation = parts.View;
        using var driver = new ElementDriver(navigation, Width, Height);
        driver.Layout();
        var open = parts.FirstPage.Bounds.Width;

        navigation.IsPaneOpen = false;
        driver.Layout();
        var size = ElementNavigation.Measure(driver.Host.Look, navigation);

        await Assert.That(navigation.IsPaneOpen).IsFalse();
        await Assert.That(parts.FirstPage.Bounds.Width).IsGreaterThan(open);
        await Assert.That(navigation.Pane.Bounds).IsEqualTo(default(LayoutRect));
        await Assert.That(size.Width).IsLessThan(Width);
    }

    /// <summary>Draws a navigation view into the gallery for review.</summary>
    /// <param name="cancellationToken">The test's cancellation.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Gallery_DrawsNavigation(CancellationToken cancellationToken)
    {
        using var frame = new CpuFrame(Width, Height);
        var parts = Pages();
        using var navigation = parts.View;
        navigation.SelectedIndex = Second;
        using var host = await ElementsGallery.DrawAsync(frame, Theming.SoftPalettes.Light, "elements-navigation.png", navigation, cancellationToken);

        await Assert.That(parts.Second.Bounds.Width).IsGreaterThan(0);
    }

    /// <summary>Lays out a view holding pages, and gets the page it shows.</summary>
    /// <param name="navigation">The view, disposed once laid out.</param>
    /// <param name="pages">The pages.</param>
    /// <returns>The page chosen once laid out.</returns>
    private static int LaidOut(NavigationView navigation, params TabPage[] pages)
    {
        using var view = navigation;
        foreach (var page in pages)
        {
            view.Add(page);
        }

        using var driver = new ElementDriver(view, Width, Height);
        driver.Layout();
        return view.SelectedIndex;
    }

    /// <summary>Gets the page that shows of a view.</summary>
    /// <param name="navigation">The view.</param>
    /// <returns>The page.</returns>
    private static IElement? Shown(NavigationView navigation)
    {
        for (var i = 0; i < navigation.PageCount; i++)
        {
            if (ElementPanels.Shows(navigation, navigation.PageAt(i)!))
            {
                return navigation.PageAt(i);
            }
        }

        return null;
    }

    /// <summary>Makes a view of two pages, each with a button in the same place.</summary>
    /// <returns>The view and its parts.</returns>
    private static NavigationParts Pages()
    {
        var view = new NavigationView();
        var firstPage = new TabPage { Header = General };
        var first = new Button { Text = "Reset" };
        firstPage.Add(first);
        var secondPage = new TabPage { Header = Reading };
        var second = new Button { Text = "Ruler" };
        secondPage.Add(second);
        view.Add(firstPage);
        view.Add(secondPage);
        return new(view, firstPage, first, secondPage, second);
    }

    /// <summary>A navigation view of two pages and the button on each.</summary>
    /// <param name="View">The view.</param>
    /// <param name="FirstPage">The first page.</param>
    /// <param name="First">The first page's button.</param>
    /// <param name="SecondPage">The second page.</param>
    /// <param name="Second">The second page's button.</param>
    private sealed record NavigationParts(NavigationView View, TabPage FirstPage, Button First, TabPage SecondPage, Button Second);
}
