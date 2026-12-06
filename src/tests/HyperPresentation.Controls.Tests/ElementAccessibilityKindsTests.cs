// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks what readers are told of every kind of element, what their actions do, and how changes are announced.</summary>
public sealed class ElementAccessibilityKindsTests
{
    /// <summary>The viewport's side.</summary>
    private const int Side = 800;

    /// <summary>The slider's value.</summary>
    private const double Level = 4;

    /// <summary>The header of the first tab page.</summary>
    private const string PageOne = "Page one";

    /// <summary>Verifies the role, name and states a reader gets for the core kinds.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Nodes_DescribeTheCoreKinds()
    {
        var parts = Window();
        using var driver = new ElementDriver(parts.Window, Side, Side);
        using var tree = ElementAccessibility.Attach(driver.Host);
        driver.Host.Focus(parts.Field);

        var field = Node(tree, parts.Field);
        var multi = Node(tree, parts.Area);
        var slider = Node(tree, parts.Slider);
        var combo = Node(tree, parts.Combo);
        var list = Node(tree, parts.List);
        var check = Node(tree, parts.Indeterminate);
        var radio = Node(tree, parts.Radio);
        var group = Node(tree, parts.Group);
        var separator = Node(tree, parts.Separator);
        var progress = Node(tree, parts.Progress);
        var tabs = Node(tree, parts.Tabs);
        var page = Node(tree, parts.Page);
        var ro = Node(tree, parts.ReadOnly);
        var invalid = Node(tree, parts.Invalid);
        var tool = Node(tree, parts.Tip);
        var title = Node(tree, parts.Title);

        await Assert.That(field.Role).IsEqualTo(AccessibleRole.Edit);
        await Assert.That(field.States & AccessibleStates.Focused).IsEqualTo(AccessibleStates.Focused);
        await Assert.That(multi.States & AccessibleStates.MultiLine).IsEqualTo(AccessibleStates.MultiLine);
        await Assert.That(slider.Role).IsEqualTo(AccessibleRole.Slider);
        await Assert.That(slider.States & AccessibleStates.Horizontal).IsEqualTo(AccessibleStates.Horizontal);
        await Assert.That(combo.Role).IsEqualTo(AccessibleRole.ComboBox);
        await Assert.That(combo.Name).IsEqualTo("Two");
        await Assert.That(list.Role).IsEqualTo(AccessibleRole.List);
        await Assert.That(list.Name).IsEqualTo("b");
        await Assert.That(check.States & AccessibleStates.Indeterminate).IsEqualTo(AccessibleStates.Indeterminate);
        await Assert.That(radio.States & AccessibleStates.Checked).IsEqualTo(AccessibleStates.Checked);
        await Assert.That(group.Role).IsEqualTo(AccessibleRole.Group);
        await Assert.That(group.Name).IsEqualTo("Options");
        await Assert.That(separator.Role).IsEqualTo(AccessibleRole.Separator);
        await Assert.That(progress.Role).IsEqualTo(AccessibleRole.ProgressBar);
        await Assert.That(tabs.Role).IsEqualTo(AccessibleRole.TabList);
        await Assert.That(tabs.Name).IsEqualTo(PageOne);
        await Assert.That(page.Role).IsEqualTo(AccessibleRole.TabItem);
        await Assert.That(page.Name).IsEqualTo(PageOne);
        await Assert.That(ro.States & AccessibleStates.ReadOnly).IsEqualTo(AccessibleStates.ReadOnly);
        await Assert.That(invalid.States & AccessibleStates.Invalid).IsEqualTo(AccessibleStates.Invalid);
        await Assert.That(invalid.Description).IsEqualTo("Required");
        await Assert.That(tool.Description).IsEqualTo("Hint");
        await Assert.That(title.HeadingLevel).IsEqualTo(1);
    }

    /// <summary>Verifies the menus, dialogs and the date picker's open calendar appear as the readers' tree.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Nodes_DescribeMenusDialogsAndPopups()
    {
        var parts = Window();
        using var driver = new ElementDriver(parts.Window, Side, Side);
        using var tree = ElementAccessibility.Attach(driver.Host);
        var dialog = new Dialog { Title = "Confirm" };
        dialog.Add(new Label { Text = "Sure?" });
        var picker = new DatePicker();
        parts.Window.Add(picker);
        driver.Layout();
        driver.Host.ShowDialog(dialog);
        driver.Host.OpenPopup(picker.Picker);
        driver.Layout();

        var root = tree.Get(tree.RootId)!;
        var dialogNode = tree.Get(root.Children[^1])!;
        var pickerNode = Node(tree, picker);
        var bar = Node(tree, parts.Bar);
        var menu = Node(tree, parts.MenuItem);
        var checkedItem = Node(tree, parts.CheckedItem);
        var closedExpander = Node(tree, parts.Closed);

        await Assert.That(dialogNode.Role).IsEqualTo(AccessibleRole.Dialog);
        await Assert.That(dialogNode.Name).IsEqualTo("Confirm");
        await Assert.That(dialogNode.States & AccessibleStates.Modal).IsEqualTo(AccessibleStates.Modal);
        await Assert.That(pickerNode.Children.Length).IsEqualTo(1);
        await Assert.That(bar.Role).IsEqualTo(AccessibleRole.MenuBar);
        await Assert.That(menu.Role).IsEqualTo(AccessibleRole.MenuItem);
        await Assert.That(checkedItem.States & AccessibleStates.Checked).IsEqualTo(AccessibleStates.Checked);
        await Assert.That(closedExpander.Children.Length).IsEqualTo(0);
        await Assert.That(tree.Get(int.MaxValue)).IsNull();
        await Assert.That(tree.HitTest(-1, -1)).IsEqualTo(-1);
        await Assert.That(ElementAccessibility.RoleOf(new Menu())).IsEqualTo(AccessibleRole.Menu);
    }

    /// <summary>Verifies that a field with suggestions shows its open list as its one child.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Nodes_ShowSuggestionsAsTheOnlyChild()
    {
        var field = new TextField { Suggestions = ["apple", "apricot"] };
        var column = new Column();
        column.Add(field);
        using var driver = new ElementDriver(column);
        using var tree = ElementAccessibility.Attach(driver.Host);
        driver.Host.Focus(field);
        driver.Type("ap");
        driver.Paint();

        var node = Node(tree, field);
        driver.Type("z");
        var closed = Node(tree, field);

        await Assert.That(node.Children.Length).IsEqualTo(1);
        await Assert.That(closed.Children.Length).IsEqualTo(0);
    }

    /// <summary>Verifies that a reader's actions work on buttons, items, check boxes and radio buttons, and are refused elsewhere.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DoAction_PressesTheControl()
    {
        var parts = Window();
        using var driver = new ElementDriver(parts.Window, Side, Side);
        using var tree = ElementAccessibility.Attach(driver.Host);
        var itemClicks = 0;
        using var watch = parts.MenuItem.Clicked.SubscribeSafe(_ => itemClicks++);

        var item = tree.DoAction(Id(tree, parts.MenuItem), 0);
        var check = tree.DoAction(Id(tree, parts.Indeterminate), 0);
        var radio = tree.DoAction(Id(tree, parts.Radio), 0);
        var slider = tree.DoAction(Id(tree, parts.Slider), 0);
        var wrongAction = tree.DoAction(Id(tree, parts.Indeterminate), 1);
        var unknown = tree.DoAction(int.MaxValue, 0);
        var disabled = tree.DoAction(Id(tree, parts.Off), 0);
        var focusLabel = tree.Focus(Id(tree, parts.Title));
        var focusUnknown = tree.Focus(int.MaxValue);
        var caretLabel = tree.SetCaret(Id(tree, parts.Title), 0);
        var caretUnknown = tree.SetCaret(int.MaxValue, 0);

        await Assert.That(item).IsTrue();
        await Assert.That(itemClicks).IsEqualTo(1);
        await Assert.That(check).IsTrue();
        await Assert.That(radio).IsTrue();
        await Assert.That(slider).IsFalse();
        await Assert.That(wrongAction).IsFalse();
        await Assert.That(unknown).IsFalse();
        await Assert.That(disabled).IsFalse();
        await Assert.That(focusLabel).IsFalse();
        await Assert.That(focusUnknown).IsFalse();
        await Assert.That(caretLabel).IsFalse();
        await Assert.That(caretUnknown).IsFalse();
        await Assert.That(tree.FocusedId).IsEqualTo(-1);
        await Assert.That(static () => ElementAccessibility.Attach(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that Sync tells readers of focus moves, state changes, value changes and menus, and Announce speaks.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Sync_TellsReadersWhatChanged()
    {
        var parts = Window();
        using var driver = new ElementDriver(parts.Window, Side, Side);
        using var tree = ElementAccessibility.Attach(driver.Host);
        var told = new List<AccessibleChangeKind>();
        using var watch = tree.Changes.SubscribeSafe(change => told.Add(change.Kind));

        tree.Sync();
        driver.Host.Focus(parts.Slider);
        tree.Sync();
        parts.Slider.Change(Level);
        tree.Sync();
        driver.Host.Focus(parts.Indeterminate);
        tree.Sync();
        parts.Indeterminate.IsIndeterminate = false;
        parts.Indeterminate.IsChecked = true;
        tree.Sync();
        tree.Sync();
        driver.Host.Focus(null);
        tree.Sync();
        tree.Sync();
        _ = driver.Key(Key.F10);
        tree.Sync();
        var menuFocus = tree.FocusedId;
        tree.Announce("Saved");

        await Assert.That(told).Contains(AccessibleChangeKind.Focus);
        await Assert.That(told).Contains(AccessibleChangeKind.Text);
        await Assert.That(told).Contains(AccessibleChangeKind.States);
        await Assert.That(told).Contains(AccessibleChangeKind.Announcement);
        await Assert.That(menuFocus).IsNotEqualTo(-1);
    }

    /// <summary>Verifies the nodes of elements in their plain states: headings, empty lists and tabs, closed pickers and unchecked marks.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Nodes_DescribePlainStates()
    {
        var column = new Column();
        var heading = new Label { Text = "Part", Kind = LabelKind.Heading };
        var body = new Label { Text = "Text" };
        var tabs = new TabView();
        var picker = new DatePicker();
        var list = new ListView { Items = ["a"] };
        var check = new CheckBox { Text = "Opt" };
        var radio = new RadioButton { Text = "One" };
        var combo = new ComboBox { Items = ["a", "b"] };
        var disabled = new Button { Text = "Off", IsEnabled = false };
        var empty = new Button { ToolTip = "Tip only" };
        foreach (var element in new Element[] { heading, body, tabs, picker, list, check, radio, combo, disabled, empty })
        {
            column.Add(element);
        }

        using var driver = new ElementDriver(column, Side, Side);
        using var tree = ElementAccessibility.Attach(driver.Host);
        driver.Host.Focus(combo);
        driver.Layout();

        await Assert.That(Node(tree, heading).HeadingLevel).IsGreaterThan(1);
        await Assert.That(Node(tree, body).Role).IsEqualTo(AccessibleRole.Label);
        await Assert.That(Node(tree, body).HeadingLevel).IsEqualTo(0);
        await Assert.That(Node(tree, tabs).Children.Length).IsEqualTo(0);
        await Assert.That(Node(tree, picker).Children.Length).IsEqualTo(0);
        await Assert.That(Node(tree, list).States & AccessibleStates.Checked).IsEqualTo(AccessibleStates.None);
        await Assert.That(Node(tree, check).States & AccessibleStates.Checked).IsEqualTo(AccessibleStates.None);
        await Assert.That(Node(tree, radio).States & AccessibleStates.Checked).IsEqualTo(AccessibleStates.None);
        await Assert.That(Node(tree, combo).States & AccessibleStates.Expanded).IsEqualTo(AccessibleStates.None);
        await Assert.That(Node(tree, disabled).States & AccessibleStates.Enabled).IsEqualTo(AccessibleStates.None);
        await Assert.That(Node(tree, empty).Name).IsEqualTo("Tip only");
    }

    /// <summary>Verifies that disposing a tree detaches it from the host and a second tree is not detached by the first.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_DetachesFromTheHost()
    {
        var column = new Column();
        column.Add(new Label { Text = "x" });
        using var driver = new ElementDriver(column);
        var first = ElementAccessibility.Attach(driver.Host);
        var second = ElementAccessibility.Attach(driver.Host);

        first.Dispose();
        var kept = driver.Host.Reader;
        second.Dispose();

        await Assert.That(kept).IsEqualTo(second);
        await Assert.That(driver.Host.Reader).IsNull();
    }

    /// <summary>Gets a node of an element.</summary>
    /// <param name="tree">The tree.</param>
    /// <param name="element">The element.</param>
    /// <returns>The node.</returns>
    private static AccessibleNode Node(ElementAccessibility tree, Element element) => tree.Get(Id(tree, element))!;

    /// <summary>Gets the id of an element: the place it holds among its shown siblings, in its parent's list of children.</summary>
    /// <param name="tree">The tree.</param>
    /// <param name="element">The element.</param>
    /// <returns>The id.</returns>
    private static int Id(ElementAccessibility tree, Element element)
    {
        if (element.Parent is not Panel parent)
        {
            return tree.RootId;
        }

        var place = 0;
        foreach (var sibling in parent.Children)
        {
            if (sibling == element)
            {
                break;
            }

            place += sibling.IsVisible ? 1 : 0;
        }

        return tree.Get(Id(tree, parent))!.Children[place];
    }

    /// <summary>Builds a window with one of most kinds.</summary>
    /// <returns>The parts.</returns>
    private static AccessibilityWindow Window()
    {
        var column = new Column();
        var title = new Label { Text = "Settings", Kind = LabelKind.Title };
        var field = new TextField { Text = "ab", Placeholder = "Name" };
        var area = new TextField { Kind = TextFieldKind.MultiLine, Text = "one\ntwo" };
        var readOnly = new TextField { Text = "fixed", IsReadOnly = true };
        var invalid = new TextField { Text = "x", Error = "Required" };
        var slider = new Slider { Minimum = 0, Maximum = Level + Level, Value = 1 };
        var combo = new ComboBox { Items = ["One", "Two"], SelectedIndex = 1 };
        var list = new ListView { Items = ["a", "b"], SelectedIndex = 1 };
        var indeterminate = new CheckBox { Text = "Mixed", IsIndeterminate = true };
        var radio = new RadioButton { Text = "R", IsChecked = true };
        var group = new Group { Title = "Options" };
        group.Add(new Label { Text = "In group" });
        var progress = new ProgressBar { Value = 1 };
        var tabs = new TabView();
        var page = new TabPage { Header = PageOne };
        page.Add(new Label { Text = "x" });
        tabs.Add(page);
        var tip = new Button { Text = "Tip", ToolTip = "Hint" };
        var off = new Button { Text = "Off", IsEnabled = false };
        var closed = new Expander { Header = "Closed" };
        closed.Add(new Label { Text = "Hidden" });
        var item = new MenuItem { Text = "Open" };
        var checkedItem = new MenuItem { Text = "Night", IsCheckable = true, IsChecked = true };
        var file = new MenuItem { Text = "File" };
        file.Add(item);
        file.Add(checkedItem);
        var bar = new MenuBar();
        bar.Add(file);
        column.Add(bar);
        column.Add(title);
        column.Add(field);
        column.Add(area);
        column.Add(readOnly);
        column.Add(invalid);
        column.Add(slider);
        column.Add(combo);
        column.Add(list);
        column.Add(indeterminate);
        column.Add(radio);
        column.Add(group);
        var separator = new Separator();
        column.Add(separator);
        column.Add(progress);
        column.Add(tabs);
        column.Add(tip);
        column.Add(off);
        column.Add(closed);
        return new(column, bar, title, field, area, readOnly, invalid, slider, combo, list, indeterminate, radio, group, progress, tabs, page, tip, off, closed, item, checkedItem, separator);
    }
}
