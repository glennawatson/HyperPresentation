// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks how the wheel and keys scroll lists, tables, fields and scrolled views.</summary>
public sealed class ElementScrollingTests
{
    /// <summary>A few pixels in from an edge.</summary>
    private const int Near = 3;

    /// <summary>The fields of a long form.</summary>
    private const int Fields = 30;

    /// <summary>The width of a field wider than the view.</summary>
    private const int WideField = 2000;

    /// <summary>The side of the viewport.</summary>
    private const int Side = 300;

    /// <summary>Verifies that the wheel scrolls a view, then reports nothing when it is at the end, and Shift scrolls across.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Wheel_ScrollsViewsDownAndAcross()
    {
        var scroll = TallAndWide();
        var column = new Column();
        column.Add(scroll);
        using var driver = new ElementDriver(column, Side, Side);
        _ = driver.Move(scroll.Bounds.X + Near, scroll.Bounds.Y + Near);

        var down = driver.Wheel(-1);
        var at = scroll.Scroll;
        var up = driver.Wheel(1);
        var top = driver.Wheel(1);
        var across = driver.Wheel(-1, KeyModifiers.Shift);
        var back = driver.Wheel(1, KeyModifiers.Shift);
        var edge = driver.Wheel(1, KeyModifiers.Shift);
        driver.Paint();

        await Assert.That(down).IsTrue();
        await Assert.That(at).IsGreaterThan(0);
        await Assert.That(up).IsTrue();
        await Assert.That(top).IsFalse();
        await Assert.That(across).IsTrue();
        await Assert.That(back).IsTrue();
        await Assert.That(edge).IsFalse();
        await Assert.That(scroll.ScrollAcross).IsEqualTo(0);
    }

    /// <summary>Verifies that the wheel with no hovered control finds the scrolled view under the pointer, and a shift wheel over a plain list does nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Wheel_FindsTheViewUnderThePointer()
    {
        var scroll = TallAndWide();
        var list = new ListView { Items = Numbered(Fields) };
        var column = new Column();
        column.Add(scroll);
        column.Add(list);
        using var driver = new ElementDriver(column, Side, Side + Side);
        driver.Host.Hovered = null;
        driver.Host.PointerAt = new(scroll.Bounds.X + Near, scroll.Bounds.Y + Near, 0, 0);

        var viaPoint = driver.Wheel(-1);
        driver.Host.Hovered = null;
        driver.Host.PointerAt = new(-1, -1, 0, 0);
        var nowhere = driver.Wheel(-1);
        var shiftNowhere = driver.Wheel(-1, KeyModifiers.Shift);
        driver.Host.Hovered = list;
        var shiftList = driver.Wheel(-1, KeyModifiers.Shift);

        await Assert.That(viaPoint).IsTrue();
        await Assert.That(nowhere).IsFalse();
        await Assert.That(shiftNowhere).IsFalse();
        await Assert.That(shiftList).IsFalse();
    }

    /// <summary>Verifies that the wheel scrolls a list, a table and a multi-line field, and stops at their ends.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Wheel_ScrollsListsTablesAndFields()
    {
        var list = new ListView { Items = Numbered(Fields) };
        var rows = new List<IReadOnlyList<string>>();
        for (var i = 0; i < Fields; i++)
        {
            rows.Add([$"Row {i}"]);
        }

        var table = new Table { Columns = ["Name"], Rows = rows, VisibleRows = Near };
        var area = new TextField { Kind = TextFieldKind.MultiLine, Rows = Near, Text = string.Join('\n', Numbered(Fields)) };
        var column = new Column();
        column.Add(list);
        column.Add(table);
        column.Add(area);
        using var driver = new ElementDriver(column, Side, Side * Near);

        _ = driver.MoveTo(list);
        var listDown = driver.Wheel(-1);
        var listTop = driver.Wheel(Fields);
        var listStill = driver.Wheel(1);
        _ = driver.MoveTo(table);
        var tableDown = driver.Wheel(-1);
        _ = driver.Wheel(Fields);
        var tableStill = driver.Wheel(1);
        _ = driver.MoveTo(area);
        var areaDown = driver.Wheel(-1);
        _ = driver.Wheel(Fields);
        var areaStill = driver.Wheel(1);

        await Assert.That(listStill).IsFalse();
        await Assert.That(tableStill).IsFalse();
        await Assert.That(areaStill).IsFalse();
        await Assert.That(listDown).IsTrue();
        await Assert.That(listTop).IsTrue();
        await Assert.That(tableDown).IsTrue();
        await Assert.That(areaDown).IsTrue();
        await Assert.That(static () => ElementScrolling.Wheel(null!, 0)).Throws<ArgumentNullException>();
        await Assert.That(static () => ElementScrolling.Wheel(null!, 0, KeyModifiers.None)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies the keys of a list: arrows, pages, ends, Enter, and Space in a multi-select list, and what an empty list refuses.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ListKey_ChoosesRowsAndToggles()
    {
        var list = new ListView { Items = Numbered(Fields) };
        var multi = new ListView { Items = Numbered(Near), IsMultiSelect = true };
        var empty = new ListView();
        var column = new Column();
        column.Add(list);
        column.Add(multi);
        column.Add(empty);
        using var driver = new ElementDriver(column, Side, Side * Near);
        driver.Host.Focus(list);

        _ = driver.Key(Key.Down);
        _ = driver.Key(Key.Down);
        _ = driver.Key(Key.Up);
        _ = driver.Key(Key.PageDown);
        var paged = list.SelectedIndex;
        _ = driver.Key(Key.PageUp);
        _ = driver.Key(Key.End);
        var end = list.SelectedIndex;
        _ = driver.Key(Key.Home);
        var other = driver.Key(Key.A);
        var enter = driver.Key(Key.Enter);
        driver.Host.Focus(multi);
        _ = driver.Key(Key.Down);
        var toggled = driver.Key(Key.Space);
        driver.Host.Focus(empty);
        var none = driver.Key(Key.Down);
        var enterNone = driver.Key(Key.Enter);

        await Assert.That(paged).IsGreaterThan(1);
        await Assert.That(end).IsEqualTo(Fields - 1);
        await Assert.That(other).IsFalse();
        await Assert.That(enter).IsTrue();
        await Assert.That(toggled).IsTrue();
        await Assert.That(none).IsFalse();
        await Assert.That(enterNone).IsFalse();
        await Assert.That(() => ElementScrolling.ListKey(null!, list, Key.Down)).Throws<ArgumentNullException>();
        await Assert.That(() => ElementScrolling.ListKey(driver.Host, null!, Key.Down)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that a press outside the rows of a list chooses nothing, and moving off the rows clears the lit row.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Press_AndHoverIgnoreGaps()
    {
        var list = new ListView { Items = Numbered(Near) };
        var column = new Column();
        column.Add(list);
        using var driver = new ElementDriver(column, Side, Side * Near);
        var below = list.Bounds.Bottom - Near;

        _ = driver.Move(list.Bounds.X + Near, list.Bounds.Y + Near);
        var lit = list.HoverRow;
        _ = driver.Move(list.Bounds.X + Near, list.Bounds.Y + Near);
        _ = driver.Move(list.Bounds.X + Near, below);
        var unlit = list.HoverRow;
        driver.ClickAt(list.Bounds.X + Near, below);
        ElementScrolling.Press(driver.Host, list, list.Bounds.Y - Near);

        await Assert.That(lit).IsEqualTo(0);
        await Assert.That(unlit).IsEqualTo(-1);
        await Assert.That(list.SelectedIndex).IsEqualTo(-1);
        await Assert.That(() => ElementScrolling.Hover(null!, list, 0)).Throws<ArgumentNullException>();
        await Assert.That(() => ElementScrolling.Hover(driver.Host, null!, 0)).Throws<ArgumentNullException>();
        await Assert.That(() => ElementScrolling.Press(null!, list, 0)).Throws<ArgumentNullException>();
        await Assert.That(() => ElementScrolling.Press(driver.Host, null!, 0)).Throws<ArgumentNullException>();
        await Assert.That(() => ElementScrolling.RowIntoView(null!, list)).Throws<ArgumentNullException>();
        await Assert.That(() => ElementScrolling.RowIntoView(driver.Host, null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that a key in a list too short for one row shows the chosen row's top instead of failing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ListKey_ListShorterThanARow_ShowsTheRowsTop()
    {
        var list = new ListView { Items = Numbered(Near) };
        var column = new Column();
        column.Add(list);
        using var driver = new ElementDriver(column, Side, Side);
        ElementLayout.Arrange(driver.Host.Look, list, new(0, 0, Side, Near));

        var used = ElementScrolling.ListKey(driver.Host, list, Key.End);

        await Assert.That(used).IsTrue();
        await Assert.That(list.Scroll).IsEqualTo((Near - 1) * (double)driver.Host.Look.Metrics.RowHeight);
    }

    /// <summary>Verifies that moving the keyboard to a control above or to the right of a scrolled view's window scrolls it back.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IntoView_ScrollsBothWays()
    {
        var scroll = TallAndWide();
        var column = new Column();
        column.Add(scroll);
        using var driver = new ElementDriver(column, Side, Side);
        var first = scroll.Children[0];
        var last = scroll.Children[^1];
        var wide = scroll.Children[1];

        ElementScrolling.IntoView(driver.Host, last);
        var down = scroll.Scroll;
        ElementScrolling.IntoView(driver.Host, first);
        var back = scroll.Scroll;
        ElementScrolling.IntoView(driver.Host, wide);

        await Assert.That(down).IsGreaterThan(0);
        await Assert.That(back).IsEqualTo(0);
        await Assert.That(() => ElementScrolling.IntoView(null!, first)).Throws<ArgumentNullException>();
        await Assert.That(() => ElementScrolling.IntoView(driver.Host, null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that showing a control past a scrolled view's right edge scrolls across to it, and showing one to the left scrolls back.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IntoView_ScrollsAcrossBothWays()
    {
        var label = new Label { Text = "Name" };
        var field = new TextField { Width = WideField };
        var row = new Row();
        row.Add(label);
        row.Add(field);
        var scroll = new ScrollView { Grow = 1 };
        scroll.Add(row);
        var column = new Column();
        column.Add(scroll);
        using var driver = new ElementDriver(column, Side, Side);

        ElementScrolling.IntoView(driver.Host, field);
        var right = scroll.ScrollAcross;
        ElementScrolling.IntoView(driver.Host, label);

        await Assert.That(right).IsGreaterThan(0);
        await Assert.That(scroll.ScrollAcross).IsEqualTo(0);
    }

    /// <summary>Makes a scrolled view with many fields and one wider than itself.</summary>
    /// <returns>The view.</returns>
    private static ScrollView TallAndWide()
    {
        var scroll = new ScrollView { Grow = 1 };
        scroll.Add(new TextField { Placeholder = "First" });
        scroll.Add(new TextField { Placeholder = "Wide", Width = WideField });
        for (var i = 0; i < Fields; i++)
        {
            scroll.Add(new TextField { Placeholder = $"Field {i}" });
        }

        return scroll;
    }

    /// <summary>Makes numbered items.</summary>
    /// <param name="count">The count.</param>
    /// <returns>The items.</returns>
    private static string[] Numbered(int count)
    {
        var items = new string[count];
        for (var i = 0; i < count; i++)
        {
            items[i] = $"Item {i}";
        }

        return items;
    }
}
