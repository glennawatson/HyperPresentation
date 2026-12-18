// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Tests that the rows of lists, trees, tables and tile views are read one by one.</summary>
public sealed class ElementAccessibilityRowsTests
{
    /// <summary>The window's side.</summary>
    private const int Side = 600;

    /// <summary>The first row's words.</summary>
    private const string Alpha = "Alpha";

    /// <summary>The second row's words.</summary>
    private const string Beta = "Beta";

    /// <summary>Verifies a list is named by its label, gives a child for each row and follows the keyboard from row to row.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task List_ReadsEachRowAndFollowsTheKeyboard()
    {
        var list = new ListView { Items = [Alpha, Beta], SelectedIndex = 0 };
        using var driver = new ElementDriver(Stack(new Label { Text = "Letters" }, list), Side, Side);
        using var tree = ElementAccessibility.Attach(driver.Host);
        var node = tree.Get(tree.IdOf(list))!;
        var told = new List<AccessibleChange>();
        using var watch = tree.Changes.SubscribeSafe(told.Add);
        driver.Host.Focus(list);
        tree.Sync();

        _ = driver.Key(Key.Down);
        tree.Sync();

        var focused = told.Last(static change => change.Kind == AccessibleChangeKind.Focus).Current!;
        await Assert.That(node.Name).IsEqualTo("Letters");
        await Assert.That(node.Children.Length).IsEqualTo(list.Items.Count);
        await Assert.That(focused.Id).IsEqualTo(node.Children[1]);
        await Assert.That(focused.Name).IsEqualTo(Beta);
        await Assert.That(focused.Role).IsEqualTo(AccessibleRole.ListItem);
        await Assert.That(focused.PositionInSet).IsEqualTo(list.Items.Count);
        await Assert.That(focused.States & AccessibleStates.Selected).IsEqualTo(AccessibleStates.Selected);
    }

    /// <summary>Verifies rows that stay keep their numbers when the list grows and shrinks.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task List_KeepsTheRowsThatStay()
    {
        var list = new ListView { Items = [Alpha] };
        using var driver = new ElementDriver(Stack(list), Side, Side);
        using var tree = ElementAccessibility.Attach(driver.Host);
        var first = tree.Get(tree.IdOf(list))!.Children[0];

        list.Items = [Alpha, Beta];
        var grown = tree.Get(tree.IdOf(list))!.Children;
        list.Items = [Alpha];
        var shrunk = tree.Get(tree.IdOf(list))!.Children;

        await Assert.That(grown[0]).IsEqualTo(first);
        await Assert.That(grown.Length).IsEqualTo(shrunk.Length + 1);
        await Assert.That(shrunk[0]).IsEqualTo(first);
        await Assert.That(tree.Get(grown[1])).IsNull();
    }

    /// <summary>Verifies a reader can choose a row of a list with check boxes, which checks it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task List_ARowChosenByTheReaderIsChecked()
    {
        var list = new ListView { Items = [Alpha, Beta], IsMultiSelect = true };
        using var driver = new ElementDriver(Stack(list), Side, Side);
        using var tree = ElementAccessibility.Attach(driver.Host);
        var row = tree.Get(tree.IdOf(list))!.Children[1];

        var done = tree.DoAction(row, 0);

        await Assert.That(done).IsTrue();
        await Assert.That(list.SelectedIndex).IsEqualTo(1);
        await Assert.That(tree.Get(row)!.States & AccessibleStates.Checked).IsEqualTo(AccessibleStates.Checked);
    }

    /// <summary>Verifies a tree's rows say whether they open, and a reader can move among them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Tree_RowsSayWhetherTheyOpen()
    {
        var branch = new TreeNode(Alpha, [new TreeNode(Beta)]);
        var view = new TreeView { Roots = [branch] };
        using var driver = new ElementDriver(Stack(view), Side, Side);
        using var tree = ElementAccessibility.Attach(driver.Host);
        var closed = tree.Get(tree.Get(tree.IdOf(view))!.Children[0])!;

        view.Expand(branch, true);
        var rows = tree.Get(tree.IdOf(view))!.Children;
        var focused = tree.Focus(rows[1]);

        await Assert.That(closed.Role).IsEqualTo(AccessibleRole.TreeItem);
        await Assert.That(closed.States & (AccessibleStates.Expandable | AccessibleStates.Expanded)).IsEqualTo(AccessibleStates.Expandable);
        await Assert.That(tree.Get(rows[0])!.States & AccessibleStates.Expanded).IsEqualTo(AccessibleStates.Expanded);
        await Assert.That(focused).IsTrue();
        await Assert.That(view.SelectedNode!.Text).IsEqualTo(Beta);
    }

    /// <summary>Verifies a reader can open and close a tree's item, and check one of a list's.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Actions_OpenTreeItemsAndCheckRows()
    {
        var view = new TreeView { Roots = [new TreeNode(Alpha, [new TreeNode(Beta)])] };
        var list = new ListView { Items = [Alpha], IsMultiSelect = true };
        using var driver = new ElementDriver(Stack(view, list), Side, Side);
        using var tree = ElementAccessibility.Attach(driver.Host);
        var branch = tree.Get(tree.IdOf(view))!.Children[0];
        var row = tree.Get(tree.IdOf(list))!.Children[0];

        var opened = tree.DoAction(branch, 0);
        var actions = tree.Get(branch)!.Actions;
        var rows = tree.Get(tree.IdOf(view))!.Children.Length;
        var closed = tree.DoAction(branch, 0);

        await Assert.That(opened).IsTrue();
        await Assert.That(actions[0]).IsEqualTo(AccessibleActions.Collapse);
        await Assert.That(rows).IsEqualTo(tree.Get(tree.IdOf(view))!.Children.Length + 1);
        await Assert.That(closed).IsTrue();
        await Assert.That(tree.Get(row)!.Actions[0]).IsEqualTo(AccessibleActions.Toggle);
        await Assert.That(tree.DoAction(row, 1)).IsFalse();
    }

    /// <summary>Verifies a password field says it holds a secret, and a box that only holds others has no name.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Fields_SayTheyHoldASecretAndBoxesStayUnnamed()
    {
        var secret = new TextField { Kind = TextFieldKind.Password, Text = Alpha };
        var column = new Column { Name = Beta };
        Panels.Add(column, secret);
        using var driver = new ElementDriver(column, Side, Side);
        using var tree = ElementAccessibility.Attach(driver.Host);

        var field = tree.Get(tree.IdOf(secret))!;

        await Assert.That(field.States & AccessibleStates.Protected).IsEqualTo(AccessibleStates.Protected);
        await Assert.That(field.Text!.Value).DoesNotContain(Alpha);
        await Assert.That(tree.Get(tree.IdOf(column))!.Name).IsEqualTo(string.Empty);
    }

    /// <summary>Verifies that a text field places its caret inside itself for a magnifier, further right for later text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TextField_PlacesItsCaret()
    {
        var field = new TextField { Text = Alpha };
        var button = new Button { Text = Beta };
        using var driver = new ElementDriver(Stack(field, button), Side, Side);
        using var tree = ElementAccessibility.Attach(driver.Host);

        field.MoveCaret(0);
        var first = tree.CaretBoundsOf(tree.IdOf(field))!.Value;
        field.MoveCaret(Alpha.Length);
        var last = tree.CaretBoundsOf(tree.IdOf(field))!.Value;
        var box = tree.Get(tree.IdOf(field))!.Bounds;

        await Assert.That(last.X).IsGreaterThan(first.X);
        await Assert.That(last.X).IsLessThanOrEqualTo(box.X + box.Width);
        await Assert.That(first.Y).IsGreaterThanOrEqualTo(box.Y);
        await Assert.That(tree.CaretBoundsOf(tree.IdOf(button))).IsNull();
    }

    /// <summary>Verifies that a checked radio button, a checkable menu item and a submenu say what they are.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RadiosAndMenuItems_SayTheirMarks()
    {
        var radio = new RadioButton { Text = Alpha, IsChecked = true };
        var bar = new MenuBar();
        var title = new MenuItem { Text = Alpha };
        var wrap = new MenuItem { Text = Beta, IsCheckable = true };
        var more = new MenuItem { Text = Alpha };
        more.Add(new MenuItem { Text = Beta });
        title.Add(wrap);
        title.Add(more);
        bar.Add(title);
        using var driver = new ElementDriver(Stack(bar, radio), Side, Side);
        using var tree = ElementAccessibility.Attach(driver.Host);

        var chosen = tree.Get(tree.IdOf(radio))!;
        var checkable = tree.Get(tree.IdOf(wrap))!;
        var submenu = tree.Get(tree.IdOf(more))!;
        _ = tree.DoAction(tree.IdOf(title), 0);
        _ = tree.DoAction(tree.IdOf(more), 0);
        var opened = tree.Get(tree.IdOf(more))!;

        await Assert.That(chosen.States & AccessibleStates.Selected).IsEqualTo(AccessibleStates.Selected);
        await Assert.That(checkable.Actions[0]).IsEqualTo(AccessibleActions.Toggle);
        await Assert.That(submenu.Actions[0]).IsEqualTo(AccessibleActions.Expand);
        await Assert.That(submenu.States & (AccessibleStates.Expandable | AccessibleStates.Expanded)).IsEqualTo(AccessibleStates.Expandable);
        await Assert.That(opened.States & AccessibleStates.Expanded).IsEqualTo(AccessibleStates.Expanded);
    }

    /// <summary>Verifies a table's row is read cell by cell, and choosing it selects it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Table_RowIsReadAcrossItsCells()
    {
        var table = new Table { Columns = ["Name", "Pages"], Rows = [[Alpha, "3"], [Beta, "5"]] };
        using var driver = new ElementDriver(Stack(table), Side, Side);
        using var tree = ElementAccessibility.Attach(driver.Host);
        var rows = tree.Get(tree.IdOf(table))!.Children;

        var done = tree.DoAction(rows[1], 0);
        var row = tree.Get(rows[1])!;

        await Assert.That(done).IsTrue();
        await Assert.That(row.Name).IsEqualTo("Name Beta, Pages 5");
        await Assert.That(tree.Get(tree.IdOf(table))!.Name).IsEqualTo(row.Name);
        await Assert.That(row.Role).IsEqualTo(AccessibleRole.TableRow);
        await Assert.That(table.SelectedIndex).IsEqualTo(1);
        await Assert.That(tree.HitTest(row.Bounds.X + 1, row.Bounds.Y + 1)).IsEqualTo(row.Id);
    }

    /// <summary>Verifies tiles are read by their captions.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Tiles_AreReadByTheirCaptions()
    {
        var view = new TileView { Tiles = [new Tile(Alpha, null), new Tile(Beta, null)] };
        using var driver = new ElementDriver(Stack(view), Side, Side);
        using var tree = ElementAccessibility.Attach(driver.Host);
        var tiles = tree.Get(tree.IdOf(view))!.Children;

        var done = tree.DoAction(tiles[1], 0);
        var tile = tree.Get(tiles[1])!;

        await Assert.That(done).IsTrue();
        await Assert.That(tile.Name).IsEqualTo(Beta);
        await Assert.That(tile.Role).IsEqualTo(AccessibleRole.ListItem);
        await Assert.That(view.SelectedIndex).IsEqualTo(1);
        await Assert.That(tree.HitTest(tile.Bounds.X + 1, tile.Bounds.Y + 1)).IsEqualTo(tile.Id);
    }

    /// <summary>Puts elements in a column.</summary>
    /// <param name="children">The elements.</param>
    /// <returns>The column.</returns>
    private static Column Stack(params IElement[] children)
    {
        var column = new Column();
        foreach (var child in children)
        {
            Panels.Add(column, child);
        }

        return column;
    }
}
