// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks what a tab view reports of the tab header under the pointer.</summary>
public sealed class TabHoverTests
{
    /// <summary>The window's side.</summary>
    private const int Side = 400;

    /// <summary>How far inside a tab's corner the tests point.</summary>
    private const int Inset = 2;

    /// <summary>The most moves of a fuzzed pointer.</summary>
    private const int MostMoves = 20;

    /// <summary>Verifies the tab under the pointer is reported once with its bounds, and none when the pointer leaves the strip.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Moving_OverTheStrip_ReportsEachTabOnce()
    {
        var tabs = Tabs(out var first, out var second);
        using var driver = new ElementDriver(tabs, Side, Side);
        driver.Paint();
        var seen = new List<TabHover>();
        using var watching = tabs.HoveredTabChanged.SubscribeSafe(seen.Add);
        var look = driver.Host.Look;
        var one = TabStrip.VisibleTabBounds(look, tabs, 0);
        var two = TabStrip.VisibleTabBounds(look, tabs, 1);

        await Assert.That(tabs.HoveredTab).IsEqualTo(TabHover.None);
        _ = driver.Move((int)one.X + Inset, (int)one.Y + Inset);
        _ = driver.Move((int)one.X + Inset + 1, (int)one.Y + Inset);
        _ = driver.Move((int)two.X + Inset, (int)two.Y + Inset);
        _ = driver.Move((int)two.X + Inset, Side - Inset);

        await Assert.That(seen).IsEquivalentTo([new(first, 0, one), new(second, 1, two), TabHover.None]);
        await Assert.That(tabs.HoveredIndex).IsEqualTo(-1);
        await Assert.That(TabStrip.Hover(look, tabs, one.X + Inset, one.Y + Inset)).IsTrue();
        await Assert.That(TabStrip.Hover(look, tabs, one.X + Inset, Side - Inset)).IsTrue();
        await Assert.That(tabs.HoveredTab).IsEqualTo(TabHover.None);
    }

    /// <summary>Verifies the generated fluent method follows the hovered tab.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OnHoveredTabChanged_BuiltInCode_IsFollowed()
    {
        var seen = new List<int>();
        using var subscriptions = new MultipleDisposable();
        var tabs = Tabs(out _, out _).OnHoveredTabChanged(hover => seen.Add(hover.Index), static _ => { }, subscriptions);

        _ = tabs.ShowHover(1, new(null, 1, default));

        await Assert.That(seen).IsEquivalentTo([1]);
    }

    /// <summary>Verifies leaving the window reports no tab.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Leaving_TheWindow_ReportsNone()
    {
        var tabs = Tabs(out var first, out _);
        using var driver = new ElementDriver(tabs, Side, Side);
        driver.Paint();
        var one = TabStrip.VisibleTabBounds(driver.Host.Look, tabs, 0);
        _ = driver.Move((int)one.X + Inset, (int)one.Y + Inset);
        await Assert.That(tabs.HoveredTab.Page).IsSameReferenceAs(first);

        _ = driver.Send(WindowEventKind.PointerLeft, 0, 0, 0U, KeyModifiers.None);

        await Assert.That(tabs.HoveredTab).IsEqualTo(TabHover.None);
        await Assert.That(tabs.HoveredIndex).IsEqualTo(-1);
    }

    /// <summary>Verifies a page removed under a still pointer is no longer reported once the view is laid out again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Layout_AfterThePagesChange_ReportsWhatIsThereNow()
    {
        var tabs = Tabs(out var first, out var second);
        using var driver = new ElementDriver(tabs, Side, Side);
        driver.Paint();
        var one = TabStrip.VisibleTabBounds(driver.Host.Look, tabs, 0);
        _ = driver.Move((int)one.X + Inset, (int)one.Y + Inset);

        _ = tabs.Remove(first);
        driver.Paint();

        await Assert.That(tabs.HoveredTab.Page).IsSameReferenceAs(second);
        _ = tabs.Remove(second);
        driver.Paint();
        await Assert.That(tabs.HoveredTab).IsEqualTo(TabHover.None);
    }

    /// <summary>Verifies a child that is not a page lights but reports no tab.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AChildThatIsNoPage_IsNotReported()
    {
        var tabs = new TabView();
        tabs.Add(new Label { Text = "No page" });
        using var driver = new ElementDriver(tabs, Side, Side);
        driver.Paint();
        var box = TabStrip.TabBounds(driver.Host.Look, tabs, 0);

        await Assert.That(TabStrip.Hover(driver.Host.Look, tabs, box.X, box.Y)).IsEqualTo(box.Width > 0);
        await Assert.That(tabs.HoveredTab).IsEqualTo(TabHover.None);
        await Assert.That(tabs.ShowHover(tabs.HoveredIndex, TabHover.None)).IsFalse();
    }

    /// <summary>Verifies disposing the view completes the signal.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_CompletesTheSignal()
    {
        var tabs = new TabView();
        var completed = false;
        using var watching = tabs.HoveredTabChanged.SubscribeSafe(static _ => { }, static _ => { }, () => completed = true);

        tabs.Dispose();

        await Assert.That(completed).IsTrue();
    }

    /// <summary>Fuzzes the pointer: what is reported is always the page at the reported index, or nothing.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyMoves_ReportThePageThere() =>
        Gen.Select(Gen.Int[-Inset, Side + Inset], Gen.Int[-Inset, Side + Inset]).Array[1, MostMoves].Sample(
            static moves =>
            {
                var tabs = Tabs(out _, out _);
                using var driver = new ElementDriver(tabs, Side, Side);
                driver.Paint();
                foreach (var (x, y) in moves)
                {
                    _ = driver.Move(x, y);
                    var hover = tabs.HoveredTab;
                    if (hover.Index >= 0 ? !ReferenceEquals(tabs.Children[hover.Index], hover.Page) || !hover.Bounds.Contains(x, y) : hover != TabHover.None)
                    {
                        throw new InvalidOperationException($"{x},{y} reported {hover}");
                    }
                }
            },
            iter: FuzzCounts.Iterations,
            threads: 1);

    /// <summary>Makes a view of two pages.</summary>
    /// <param name="first">The first page.</param>
    /// <param name="second">The second page.</param>
    /// <returns>The view.</returns>
    private static TabView Tabs(out TabPage first, out TabPage second)
    {
        var tabs = new TabView();
        first = new() { Header = "First" };
        second = new() { Header = "Second" };
        tabs.Add(first);
        tabs.Add(second);
        return tabs;
    }
}
