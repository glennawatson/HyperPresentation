// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks dialog stacking, popup stacking, rectangle-anchored popovers, menu custom icons and alternate tab presses.</summary>
public sealed class ElementStackingTests
{
    /// <summary>The test viewport side.</summary>
    private const int Side = 400;

    /// <summary>Anchor coordinates for rectangle-anchored popovers.</summary>
    private const int AnchorCoord = 60;

    /// <summary>Near-bottom coordinate that forces a popover above its anchor.</summary>
    private const int BottomAnchorY = 360;

    /// <summary>Anchor box size.</summary>
    private const int AnchorBox = 32;

    /// <summary>Verifies pushing dialogs, restoring focus and scrubbing detached branches.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PushDialog_StacksRestoresAndScrubsFocus()
    {
        var outerButton = new Button { Text = "Main" };
        var root = new Column();
        root.Add(outerButton);
        using var driver = new ElementDriver(root, Side, Side);
        var host = driver.Host;
        _ = ElementAccessibility.Attach(host);
        host.Focus(outerButton);

        var first = new Dialog { Title = "First" };
        var firstKeep = new Button { Text = "Keep" };
        var firstDrop = new Button { Text = "Drop" };
        first.Add(firstKeep);
        first.Add(firstDrop);

        var second = new Dialog { Title = "Second" };
        second.Add(new Button { Text = "Top" });

        host.PushDialog(first);
        host.PushDialog(first);
        host.Focus(firstDrop);
        host.PushDialog(second);
        driver.Paint();

        await Assert.That(() => host.PushDialog(first)).Throws<InvalidOperationException>();
        await Assert.That(host.Dialog).IsSameReferenceAs(second);

        _ = first.Remove(firstDrop);
        second.Close();
        await Assert.That(host.Dialog).IsSameReferenceAs(first);
        await Assert.That(host.Focused).IsSameReferenceAs(firstKeep);

        var secondField = new Button { Text = "SecondFocus" };
        first.Add(secondField);
        host.Focus(secondField);
        host.PushDialog(second);
        second.Close();
        await Assert.That(host.Focused).IsSameReferenceAs(secondField);

        host.Focus(secondField);
        host.PushDialog(second);
        secondField.IsEnabled = false;
        second.Close();
        await Assert.That(host.Focused).IsSameReferenceAs(firstKeep);

        host.Focus(outerButton);
        host.PushDialog(second);
        second.Close();
        await Assert.That(host.Focused).IsSameReferenceAs(firstKeep);
    }

    /// <summary>Verifies closing buried dialogs, headless dialog stacking and replacing a dialog stack.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PushDialog_ClosesBuriedAndReplacesStack()
    {
        var outerButton = new Button { Text = "Main" };
        var root = new Column();
        root.Add(outerButton);
        using var driver = new ElementDriver(root, Side, Side);
        var host = driver.Host;
        host.Focus(outerButton);

        var first = new Dialog { Title = "First" };
        var second = new Dialog { Title = "Second" };
        var third = new Dialog { Title = "Third" };
        host.PushDialog(first);
        host.PushDialog(second);
        host.PushDialog(third);
        await Assert.That(host.CloseDialog(new())).IsFalse();

        var firstClosed = 0;
        using var sub = first.Closed.SubscribeSafe(_ => firstClosed++);
        first.Close();
        first.Close();
        await Assert.That(firstClosed).IsEqualTo(1);
        await Assert.That(host.Dialog).IsSameReferenceAs(third);

        var replacement = new Dialog { Title = "Replacement" };
        host.ShowDialog(replacement);
        await Assert.That(second.ElementState.Host).IsNull();
        await Assert.That(third.ElementState.Host).IsNull();
        replacement.Close();
        await Assert.That(host.Dialog).IsNull();
        await Assert.That(host.Focused).IsSameReferenceAs(outerButton);
    }

    /// <summary>Verifies rectangle-anchored popovers, OverAnchor placement, and suggestion popups stacked inside a popover.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Popover_AnchorsToRectangleAndStacksInnerPopups()
    {
        using var driver = new ElementDriver(new Column(), Side, Side);
        var host = driver.Host;

        await Assert.That(() => host.ShowPopover(null!, new LayoutRect(0, 0, AnchorBox, AnchorBox))).Throws<ArgumentNullException>();

        var over = new Popover { OverAnchor = true };
        var field = new TextField { Suggestions = ["Alpha", "Alpine"] };
        var save = new Button { Text = "Save" };
        over.Add(save);
        over.Add(field);
        var saved = 0;
        using var clickSub = save.Clicked.SubscribeSafe(_ => saved++);

        host.ShowPopover(over, new LayoutRect(AnchorCoord, AnchorCoord, AnchorBox, AnchorBox));
        driver.Paint();
        await Assert.That(over.Bounds.Y).IsEqualTo(AnchorCoord);

        host.Focus(field);
        driver.Type("A");
        driver.Paint();
        await Assert.That(host.StackedPopups.Count).IsEqualTo(1);
        await Assert.That(host.Popup).IsNotSameReferenceAs(over);

        driver.Click(save);
        await Assert.That(saved).IsEqualTo(1);
        await Assert.That(host.Popup).IsSameReferenceAs(over);

        var transient = new Button { Text = "Temp" };
        over.Add(transient);
        host.Focus(transient);
        host.OpenPopup(field.SuggestionList, false);
        _ = over.Remove(transient);
        _ = driver.Down(1, 1);
        await Assert.That(host.Popup).IsNull();

        var flipped = new Popover();
        flipped.Add(new Label { Text = "Note" });
        host.ShowPopover(flipped, new LayoutRect(AnchorCoord, BottomAnchorY, AnchorBox, AnchorBox));
        driver.Paint();
        await Assert.That(flipped.Bounds.Bottom).IsLessThanOrEqualTo(BottomAnchorY);
    }

    /// <summary>Verifies that <see cref="MenuItem.Icon"/> draws beside the check box of an option, so an option keeps its icon when it is on.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MenuItemIcon_PaintsBesideTheCheckOfAnOption()
    {
        var icon = new CountingToolIcon();
        var menu = new Menu();
        var plain = new MenuItem { Text = "Open", Icon = icon, Glyph = GlyphKind.Close };
        var ticked = new MenuItem { Text = "Grid", Icon = icon, IsCheckable = true, IsChecked = true };
        menu.Add(plain);
        menu.Add(ticked);

        using var driver = new ElementDriver(new Column(), Side, Side);
        driver.Host.ShowMenu(menu, 1, 1);
        driver.Paint();

        await Assert.That(icon.Paints).IsEqualTo(menu.Children.Count);
    }

    /// <summary>Verifies hovered tab index, middle-click tab close and right-click tab context requests.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TabView_MiddleClickClosesAndRightClickRequestsContext()
    {
        var tabs = new TabView();
        var pinned = new TabPage { Header = "Pinned", IsClosable = false };
        var doc = new TabPage { Header = "Document", IsClosable = true };
        tabs.Add(pinned);
        tabs.Add(doc);
        tabs.Add(new Label { Text = "Ignored non-page" });

        var combo = new ComboBox { Items = ["One", "Two"] };
        var root = new Column();
        root.Add(tabs);
        root.Add(combo);
        using var driver = new ElementDriver(root, Side, Side);
        var host = driver.Host;
        driver.Paint();

        var closed = new List<TabPage>();
        var contexts = new List<TabContextRequest>();
        using var closeSub = tabs.CloseRequested.SubscribeSafe(closed.Add);
        using var contextSub = tabs.ContextRequested.SubscribeSafe(contexts.Add);

        var pinnedBox = TabStrip.TabBounds(host.Look, tabs, 0);
        var docBox = TabStrip.TabBounds(host.Look, tabs, 1);
        var nonPageBox = TabStrip.TabBounds(host.Look, tabs, 1 + 1);
        var pinnedX = (int)(pinnedBox.X + 1 + 1);
        var docX = (int)(docBox.X + 1 + 1);
        var nonPageX = (int)(nonPageBox.X + 1);
        var tabY = (int)(docBox.Y + 1 + 1);

        _ = driver.Move(docX, tabY);
        await Assert.That(tabs.HoveredIndex).IsEqualTo(1);

        host.OpenList = combo;
        await Assert.That(driver.Send(WindowEventKind.PointerDown, docX, tabY, (uint)PointerButtons.Middle, KeyModifiers.None)).IsFalse();
        host.OpenList = null;
        await Assert.That(driver.Send(WindowEventKind.PointerDown, pinnedX, tabY, (uint)PointerButtons.Middle, KeyModifiers.None)).IsFalse();
        await Assert.That(driver.Send(WindowEventKind.PointerDown, Side - 1, tabY, (uint)PointerButtons.Middle, KeyModifiers.None)).IsFalse();
        await Assert.That(driver.Send(WindowEventKind.PointerDown, nonPageX, tabY, (uint)PointerButtons.Middle, KeyModifiers.None)).IsFalse();
        await Assert.That(driver.Send(WindowEventKind.PointerDown, docX, Side - 1, (uint)PointerButtons.Right, KeyModifiers.None)).IsFalse();

        await Assert.That(driver.Send(WindowEventKind.PointerDown, docX, tabY, (uint)PointerButtons.Middle, KeyModifiers.None)).IsTrue();
        await Assert.That(driver.Send(WindowEventKind.PointerDown, pinnedX, tabY, (uint)PointerButtons.Right, KeyModifiers.None)).IsTrue();

        await Assert.That(closed).IsEquivalentTo([doc]);
        await Assert.That(contexts.Count).IsEqualTo(1);
        await Assert.That(contexts[0].Page).IsSameReferenceAs(pinned);
        await Assert.That(contexts[0].Index).IsEqualTo(0);
    }

    /// <summary>Counts custom icon paint calls.</summary>
    private sealed class CountingToolIcon : IToolIcon
    {
        /// <summary>Gets the number of times <see cref="Paint"/> ran.</summary>
        internal int Paints { get; private set; }

        /// <inheritdoc/>
        public void Paint(IFramePass pass, in LayoutRect bounds, uint foreground)
        {
            Paints++;
            pass.FillRect(bounds, foreground);
        }
    }
}
