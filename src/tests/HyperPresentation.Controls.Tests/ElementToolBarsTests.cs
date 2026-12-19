// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Core.Input;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that a tool bar too narrow for its buttons keeps every command in reach, in a menu at its end.</summary>
public sealed class ElementToolBarsTests
{
    /// <summary>A width every button fits in.</summary>
    private const int Wide = 600;

    /// <summary>A width only some buttons fit in.</summary>
    private const int Narrow = 170;

    /// <summary>The height of the window.</summary>
    private const int Height = 300;

    /// <summary>The width of the search field.</summary>
    private const int FieldWidth = 60;

    /// <summary>Verifies a bar with room shows everything and has no menu.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WideBar_HasNoMenu()
    {
        var parts = Build();
        using var driver = new ElementDriver(parts.Root, Wide, Height);

        ElementToolBars.Open(driver.Host, parts.Bar);

        await Assert.That(parts.Bar.More.Width).IsEqualTo(0);
        await Assert.That(parts.Last.Bounds.Width).IsGreaterThan(0);
        await Assert.That(driver.Host.Menus.Count).IsEqualTo(0);
    }

    /// <summary>Verifies the buttons that do not fit leave the bar from the end, while a field stays on it, inside the bar.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NarrowBar_KeepsWhatAMenuCannotHold()
    {
        var parts = Build();
        using var driver = new ElementDriver(parts.Root, Narrow, Height);

        await Assert.That(parts.Open.Bounds.Width).IsGreaterThan(0);
        await Assert.That(parts.Last.Bounds.Width).IsEqualTo(0);
        await Assert.That(parts.Field.Bounds.Width).IsEqualTo(FieldWidth);
        await Assert.That(parts.Field.Bounds.Right).IsLessThanOrEqualTo(parts.Bar.More.X);
        await Assert.That(parts.Bar.More.Right).IsLessThanOrEqualTo(parts.Bar.Bounds.Right);

        driver.Resize(Wide, Height);

        await Assert.That(parts.Last.Bounds.Width).IsGreaterThan(0);
    }

    /// <summary>Verifies the menu has an item for each button that did not fit, and choosing one presses the button itself.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MenuItems_PressTheirButtons()
    {
        var parts = Build();
        using var driver = new ElementDriver(parts.Root, Narrow, Height);
        var pressed = 0;
        using var watch = parts.Last.Clicked.SubscribeSafe(_ => pressed++);

        driver.ClickAt(parts.Bar.More.X + 1, parts.Bar.More.Y + 1);
        var source = driver.Host.Menus[0].Source;
        var last = (MenuItem)source.Children[^1];
        _ = ElementMenus.Activate(driver.Host, last);

        await Assert.That(last.Access.Shown).IsEqualTo("Grid_lines");
        await Assert.That(last.IsCheckable).IsTrue();
        await Assert.That(pressed).IsEqualTo(1);
        await Assert.That(parts.Last.IsChecked).IsTrue();
        await Assert.That(driver.Host.Menus.Count).IsEqualTo(0);
    }

    /// <summary>Verifies a menu button becomes a submenu with its own action first, its items' state, and items that choose the first ones.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MenuButton_BecomesASubmenu()
    {
        var parts = Build();
        using var driver = new ElementDriver(parts.Root, Narrow, Height);
        var zoomed = 0;
        var chosen = 0;
        using var main = parts.Zoom.Clicked.SubscribeSafe(_ => zoomed++);
        using var item = ((MenuItem)parts.Zoom.Children[0]).Clicked.SubscribeSafe(_ => chosen++);

        ElementToolBars.Open(driver.Host, parts.Bar);
        var submenu = driver.Host.Menus[0].Source.Children.OfType<MenuItem>().Single(static entry => entry.HasSubmenu);
        ((MenuItem)submenu.Children[0]).Click();
        ((MenuItem)submenu.Children[^1]).Click();

        await Assert.That(submenu.Children[1]).IsTypeOf<Separator>();
        await Assert.That(((MenuItem)submenu.Children[^1]).Group).IsEqualTo("zoom");
        await Assert.That(zoomed).IsEqualTo(1);
        await Assert.That(chosen).IsEqualTo(1);
    }

    /// <summary>Verifies Tab reaches the menu's button only while it shows, skips the buttons in the menu, and Enter opens it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Keyboard_ReachesTheMenu()
    {
        var parts = Build();
        using var driver = new ElementDriver(parts.Root, Narrow, Height);
        var visited = new List<IElement?>();
        for (var i = 0; i < parts.Bar.Children.Count; i++)
        {
            _ = ElementInput.MoveFocus(driver.Host, false);
            visited.Add(driver.Host.Focused);
        }

        driver.Host.Focus(parts.Bar);
        var unused = driver.Key(Key.A);
        var opened = driver.Key(Key.Enter);

        await Assert.That(visited).Contains(parts.Bar);
        await Assert.That(visited).DoesNotContain(parts.Last);
        await Assert.That(unused).IsFalse();
        await Assert.That(opened).IsTrue();
        await Assert.That(driver.Host.Menus.Count).IsEqualTo(1);

        driver.Resize(Wide, Height);

        await Assert.That(ElementInput.IsFocusable(parts.Bar)).IsFalse();
    }

    /// <summary>Verifies the menu is made again each time it opens, so it always has the buttons' current state, and goes with the bar.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Menu_IsMadeWhenItOpens()
    {
        var parts = Build();
        using var driver = new ElementDriver(parts.Root, Narrow, Height);

        ElementToolBars.Open(driver.Host, parts.Bar);
        var first = parts.Bar.MoreMenu;
        driver.Host.CloseMenus();
        parts.Last.IsEnabled = false;
        ElementToolBars.Open(driver.Host, parts.Bar);
        var second = parts.Bar.MoreMenu;
        driver.Paint();
        parts.Bar.Dispose();

        await Assert.That(second).IsNotSameReferenceAs(first);
        await Assert.That(second!.Children[^1].IsEnabled).IsFalse();
        await Assert.That(parts.Bar.MoreMenu).IsNull();
    }

    /// <summary>Verifies a hint is cut short, with its whole text as its tool tip, before any button leaves the bar, and goes altogether once buttons must.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Hint_GivesUpItsRoomFirst()
    {
        var parts = Build();
        var hint = new Label { Text = "Click a field to fill it in, or click anywhere on the page and type.", Kind = LabelKind.Hint };
        var away = new Label { Text = "Hidden", Kind = LabelKind.Hint, IsVisible = false };
        parts.Bar.Add(hint);
        parts.Bar.Add(away);
        using var driver = new ElementDriver(parts.Root, Wide, Height);
        var menu = parts.Bar.More.Width;
        var shown = hint.Bounds;
        var tip = ElementToolTips.TextOf(hint);
        driver.Resize(Wide * Wide, Height);
        var whole = ElementToolTips.TextOf(hint);
        driver.Resize(Narrow, Height);

        await Assert.That(menu).IsEqualTo(0);
        await Assert.That(shown.Width).IsGreaterThan(0);
        await Assert.That(shown.Right).IsLessThanOrEqualTo(Wide);
        await Assert.That(tip).IsEqualTo(hint.Text);
        await Assert.That(whole).IsEmpty();
        await Assert.That(away.Bounds.Width).IsEqualTo(0);
        await Assert.That(hint.Bounds.Width).IsEqualTo(0);
        await Assert.That(parts.Bar.More.Width).IsGreaterThan(0);
        await Assert.That(parts.Field.Bounds.Width).IsEqualTo(FieldWidth);
    }

    /// <summary>Verifies a button that shows only its icon names itself in its tool tip, and one with text does not repeat it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IconButton_NamesItselfInItsToolTip()
    {
        const string Name = "Underline";
        var icon = new ToolButton { Text = Name, ShowText = false };
        var told = new ToolButton { Text = Name, ShowText = false, ToolTip = "Underline the text" };
        var named = new ToolButton { Text = Name, ShowText = true };

        await Assert.That(ElementToolTips.TextOf(icon)).IsEqualTo(Name);
        await Assert.That(ElementToolTips.TextOf(told)).IsEqualTo("Underline the text");
        await Assert.That(ElementToolTips.TextOf(named)).IsEmpty();
        await Assert.That(ElementToolTips.TextOf(null)).IsEmpty();
    }

    /// <summary>Builds a window with a tool bar.</summary>
    /// <returns>The parts.</returns>
    private static BarParts Build()
    {
        var open = new ToolButton { Text = "Open", Glyph = GlyphKind.Plus };
        var save = new Button { Text = "Save" };
        var zoom = new MenuButton { Text = "Zoom", IsSplit = true };
        zoom.Add(new MenuItem { Text = "100%", Group = "zoom", IsChecked = true });
        var field = new TextField { Width = FieldWidth };
        var last = new ToolButton { Text = "Grid_lines", IsToggle = true };
        var bar = new ToolBar();
        foreach (var child in (IElement[])[open, new Separator(), save, zoom, field, new Spacer(), new Separator(), last])
        {
            bar.Add(child);
        }

        var root = new Column();
        root.Add(bar);
        return new(root, bar, open, zoom, field, last);
    }

    /// <summary>A window with a tool bar.</summary>
    /// <param name="Root">The window's tree.</param>
    /// <param name="Bar">The bar.</param>
    /// <param name="Open">The first button.</param>
    /// <param name="Zoom">The split button.</param>
    /// <param name="Field">The field.</param>
    /// <param name="Last">The last button, a toggle.</param>
    private sealed record BarParts(Column Root, ToolBar Bar, ToolButton Open, MenuButton Zoom, TextField Field, ToolButton Last);
}
