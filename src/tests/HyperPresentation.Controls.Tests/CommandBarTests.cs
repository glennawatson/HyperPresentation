// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Layouts;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that generated bars keep custom icons and commands usable at narrow widths.</summary>
public sealed class CommandBarTests
{
    /// <summary>The narrow window width.</summary>
    private const int Narrow = 128;

    /// <summary>The wide window width.</summary>
    private const int Wide = 640;

    /// <summary>The height of the window.</summary>
    private const int Height = 360;

    /// <summary>The enlarged text size in points.</summary>
    private const int LargeText = 20;

    /// <summary>Checks icon binding, wrap height, focus order and the name of a button without visible text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Layout_UsesAppIconAndWrapsWhenNarrow()
    {
        var view = new CommandBarView();
        using var content = view.Content;
        var model = new CommandBarModel();
        using var bindings = view.Bind(model);
        using var driver = new ElementDriver(content, Wide, Height);
        var firstRow = view.Save.Bounds.Y;
        var wideLast = view.Print.Bounds.Y;
        driver.Resize(Narrow, Height);
        driver.Host.Look = driver.Host.Look with { Metrics = ControlMetrics.For(1, LargeText) };
        driver.Layout();
        var tallWidth = view.Save.Bounds.Width;
        view.Save.ShowText = false;
        driver.Paint();
        _ = driver.Key(Key.Tab);
        _ = driver.Key(Key.Tab);
        _ = driver.Key(Key.Tab);

        await Assert.That(wideLast).IsEqualTo(firstRow);
        await Assert.That(view.Print.Bounds.Y).IsGreaterThan(view.Save.Bounds.Y);
        await Assert.That(view.Print.Bounds.Right).IsLessThanOrEqualTo(view.Tools.Bounds.Right);
        await Assert.That(view.Below.Bounds.Y).IsGreaterThanOrEqualTo(view.Tools.Bounds.Bottom);
        await Assert.That(view.Save.Bounds.Width).IsLessThan(tallWidth);
        await Assert.That(model.LastPaint.Width).IsGreaterThan(0);
        await Assert.That(view.Save.Icon).IsSameReferenceAs(model);
        await Assert.That(ElementKinds.NameOf(view.Save)).IsEqualTo("Save document copy");
        await Assert.That(driver.Host.Focused).IsSameReferenceAs(view.Print);
    }

    /// <summary>Checks that a wrapping tool bar gives a hidden command no room and no place.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Flow_SkipsAHiddenCommand()
    {
        var shown = new ToolButton { Text = "Shown" };
        var hidden = new ToolButton { Text = "Hidden" };
        using var bar = new ToolBar { Wrap = true };
        bar.Add(shown);
        bar.Add(hidden);
        using var driver = new ElementDriver(bar, Wide, Height);
        var look = driver.Host.Look;
        var area = new LayoutRect(0, 0, Wide, Height);
        var both = ElementCommandBars.Flow(look, bar, area, false);
        hidden.IsVisible = false;

        var one = ElementCommandBars.Flow(look, bar, area, false);
        _ = ElementCommandBars.Flow(look, bar, area, true);

        await Assert.That(one).IsEqualTo(both);
        await Assert.That(hidden.Bounds).IsEqualTo(default(LayoutRect));
        await Assert.That(shown.Bounds.Width).IsGreaterThan(0);
    }

    /// <summary>Checks that a title on a wrapped menu bar can still open its menu by click or keyboard.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MenuBar_WrappedTitleRemainsReachable()
    {
        using var bar = new MenuBar { Wrap = true };
        var first = new MenuItem { Text = "Document operations" };
        var last = new MenuItem { Text = "Review commands" };
        first.Add(new MenuItem { Text = "Open" });
        last.Add(new MenuItem { Text = "Annotate" });
        bar.Add(first);
        bar.Add(last);
        using var driver = new ElementDriver(bar, Narrow, Height);

        driver.Click(last);
        var clicked = driver.Host.Menus[0].Source;
        _ = driver.Key(Key.Escape);
        _ = driver.Key(Key.F10);
        _ = driver.Key(Key.Right);

        await Assert.That(last.Bounds.Y).IsGreaterThan(first.Bounds.Y);
        await Assert.That(clicked).IsSameReferenceAs(last);
        await Assert.That(driver.Host.Menus[0].Source).IsSameReferenceAs(last);
    }
}
