// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Tests;

/// <summary>Opens combo boxes with more items than fit and moves through their lists with the wheel, the scroll bar, the keyboard and typing.</summary>
public sealed class ElementDropDownsTests
{
    /// <summary>The window's width.</summary>
    private const int Width = 320;

    /// <summary>The window's height.</summary>
    private const int Height = 400;

    /// <summary>More items than a list shows at once.</summary>
    private const int Many = 40;

    /// <summary>The most rows a list shows at once.</summary>
    private const int MostRows = 12;

    /// <summary>Rows a notch of the wheel moves.</summary>
    private const int RowsPerNotch = 3;

    /// <summary>An item in the middle.</summary>
    private const int Middle = 20;

    /// <summary>The text of the item in the middle.</summary>
    private const string MiddleText = "Item 20";

    /// <summary>Verifies that the wheel over an open list scrolls it, the highlight goes to the row now under the pointer, and the page behind stays still.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Wheel_OverAnOpenList_ScrollsItAndMovesTheHighlight()
    {
        var combo = Combo();
        var page = new ScrollView { Grow = 1 };
        var root = new Column();
        root.Add(page);
        var column = new Column();
        column.Add(combo);
        column.Add(new Label { Text = "A long page", Height = Height + Height });
        page.Add(column);
        using var driver = new ElementDriver(root, Width, Height);
        driver.Click(combo);
        var row = Row(driver, combo, 1);
        _ = driver.Move(row.X, row.Y);
        var before = driver.Host.ListHighlight;

        _ = driver.Wheel(-1);
        driver.Paint();

        await Assert.That(before).IsEqualTo(1);
        await Assert.That(driver.Host.ListHighlight).IsEqualTo(1 + RowsPerNotch);
        await Assert.That(page.Scroll).IsEqualTo(0);
    }

    /// <summary>Verifies that a row's box is where a press chooses its item, and that there is none for a closed list, a row out of sight or no such item.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RowBounds_IsWhereAPressChoosesTheItem()
    {
        var combo = Combo();
        var closed = Combo();
        using var driver = Open(combo);
        var row = ElementDropDowns.RowBounds(driver.Host, combo, 1 + 1);
        var outOfSight = ElementDropDowns.RowBounds(driver.Host, combo, MostRows);
        var before = ElementDropDowns.RowBounds(driver.Host, combo, -1);
        var after = ElementDropDowns.RowBounds(driver.Host, combo, Many);
        var notOpen = ElementDropDowns.RowBounds(driver.Host, closed, 0);

        driver.ClickAt(row!.Value.X + 1, row.Value.Y + 1);

        await Assert.That(combo.SelectedIndex).IsEqualTo(1 + 1);
        await Assert.That(outOfSight).IsNull();
        await Assert.That(before).IsNull();
        await Assert.That(after).IsNull();
        await Assert.That(notOpen).IsNull();
        await Assert.That(ElementDropDowns.RowBounds(driver.Host, combo, 0)).IsNull();
        await Assert.That(() => ElementDropDowns.RowBounds(null!, combo, 0)).Throws<ArgumentNullException>();
        await Assert.That(() => ElementDropDowns.RowBounds(driver.Host, null!, 0)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that turning the wheel as far as asked brings a row below or above the rows shown just into sight.</summary>
    /// <param name="index">The item to show.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(Many - 1)]
    [Arguments(Middle + MostRows)]
    [Arguments(0)]
    [Arguments(Middle)]
    public async Task NotchesToShow_BringsTheRowIntoSight(int index)
    {
        var combo = Combo();
        combo.SelectedIndex = Middle;
        using var driver = Open(combo);
        var list = ElementLayout.ListOf(driver.Host, combo);
        _ = driver.Move(list.X + (list.Width / (1 + 1)), list.Y + (list.Height / (1 + 1)));

        var notches = ElementDropDowns.NotchesToShow(driver.Host, combo, index);
        if (notches != 0)
        {
            _ = ElementInput.Scrolled(driver.Host, new(0, notches, KeyModifiers.None));
        }

        await Assert.That(ElementDropDowns.RowBounds(driver.Host, combo, index)).IsNotNull();
        await Assert.That(ElementDropDowns.NotchesToShow(driver.Host, combo, index)).IsEqualTo(0);
        await Assert.That(notches == 0).IsEqualTo(index == Middle);
    }

    /// <summary>Verifies that no turn of the wheel is asked for a closed list or an item there is none of.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NotchesToShow_WithNothingToShow_IsNone()
    {
        var combo = Combo();
        var closed = Combo();
        using var driver = Open(combo);

        await Assert.That(ElementDropDowns.NotchesToShow(driver.Host, closed, Middle)).IsEqualTo(0);
        await Assert.That(ElementDropDowns.NotchesToShow(driver.Host, combo, -1)).IsEqualTo(0);
        await Assert.That(ElementDropDowns.NotchesToShow(driver.Host, combo, Many)).IsEqualTo(0);
        await Assert.That(() => ElementDropDowns.NotchesToShow(null!, combo, 0)).Throws<ArgumentNullException>();
        await Assert.That(() => ElementDropDowns.NotchesToShow(driver.Host, null!, 0)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that the wheel outside an open list moves neither the list nor the page.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Wheel_OutsideAnOpenList_MovesNothing()
    {
        var combo = Combo();
        using var driver = Open(combo);

        _ = driver.Move(Width - 1, Height - 1);
        _ = driver.Wheel(-1);

        await Assert.That(driver.Host.OpenList).IsSameReferenceAs(combo);
        await Assert.That(driver.Host.ListHighlight).IsEqualTo(0);
    }

    /// <summary>Verifies that an open list takes a character that starts no item, such as a control code or half of a pair, and stays where it is.</summary>
    /// <param name="code">The character's code point.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0x1BU)]
    [Arguments(0xD800U)]
    [Arguments((uint)'z')]
    public async Task CharacterThatStartsNoItem_MovesNothing(uint code)
    {
        var combo = Combo();
        using var driver = Open(combo);

        var taken = ElementDropDowns.Type(driver.Host, combo, code);

        await Assert.That(taken).IsTrue();
        await Assert.That(driver.Host.ListHighlight).IsEqualTo(0);
    }

    /// <summary>Verifies that a long list shows a dozen rows inside the window, and the last item can be reached and chosen.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ALongList_ShowsADozenRows_AndEndReachesTheLast()
    {
        var combo = Combo();
        using var driver = Open(combo);
        var look = driver.Host.Look;
        var list = ElementLayout.ListOf(driver.Host, combo);
        var gap = ElementLayout.ListGap(look);

        _ = driver.Key(Key.End);
        driver.Paint();
        driver.ClickAt(list.X + gap + 1, list.Bottom - gap - 1);

        await Assert.That(list.Height).IsEqualTo((MostRows * look.Metrics.RowHeight) + gap + gap);
        await Assert.That(list.Bottom).IsLessThanOrEqualTo(Height);
        await Assert.That(combo.SelectedIndex).IsEqualTo(Many - 1);
    }

    /// <summary>Verifies that the list opens above a box at the bottom of the window, inside it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AListWithNoRoomBelow_OpensAboveInsideTheWindow()
    {
        var combo = Combo();
        var column = new Column();
        column.Add(new Spacer { Grow = 1 });
        column.Add(combo);
        using var driver = new ElementDriver(column, Width, Height);
        driver.Click(combo);
        var list = ElementLayout.ListOf(driver.Host, combo);

        await Assert.That(list.Bottom).IsLessThanOrEqualTo(combo.Bounds.Y);
        await Assert.That(list.Y).IsGreaterThanOrEqualTo(0);
    }

    /// <summary>Verifies that the chosen item is in sight when the list opens.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Opening_ShowsTheChosenItem()
    {
        var combo = Combo();
        combo.SelectedIndex = Middle;
        using var driver = Open(combo);

        // The row half way down the list is the chosen one, so a press there changes nothing.
        var at = Row(driver, combo, MostRows >> 1);
        _ = driver.Move(at.X, at.Y);

        await Assert.That(driver.Host.ListHighlight).IsEqualTo(Middle);
    }

    /// <summary>Verifies the paging and end keys, kept inside the items.</summary>
    /// <param name="key">The key.</param>
    /// <param name="expected">The row it highlights from the middle.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(Key.Down, Middle + 1)]
    [Arguments(Key.Up, Middle - 1)]
    [Arguments(Key.PageDown, Middle + MostRows - 1)]
    [Arguments(Key.PageUp, Middle - MostRows + 1)]
    [Arguments(Key.Home, 0)]
    [Arguments(Key.End, Many - 1)]
    [Arguments(Key.Left, Middle)]
    public async Task Keys_MoveTheHighlight(Key key, int expected)
    {
        var combo = Combo();
        combo.SelectedIndex = Middle;
        using var driver = Open(combo);

        _ = driver.Key(key);

        await Assert.That(driver.Host.ListHighlight).IsEqualTo(expected);
        await Assert.That(combo.SelectedIndex).IsEqualTo(Middle);
    }

    /// <summary>Verifies that typing a letter goes to the next item that starts with it, in an open list and on a closed box.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Typing_GoesToTheNextItemThatStartsWithTheLetter()
    {
        var combo = new ComboBox { Items = ["Arial", "Baskerville", "Calibri", "Bodoni"], SelectedIndex = 0 };
        using var driver = Open(combo);

        driver.Type("b");
        var first = driver.Host.ListHighlight;
        driver.Type("b");
        var second = driver.Host.ListHighlight;
        driver.Type("z");
        var none = driver.Host.ListHighlight;
        _ = driver.Key(Key.Escape);
        driver.Type("c");

        await Assert.That(first).IsEqualTo(1);
        await Assert.That(second).IsEqualTo(combo.Items.Count - 1);
        await Assert.That(none).IsEqualTo(second);
        await Assert.That(combo.SelectedText).IsEqualTo("Calibri");
    }

    /// <summary>Verifies that dragging the scroll bar to its end scrolls to the last item without choosing, and the list stays open.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DraggingTheScrollBar_ScrollsWithoutChoosing()
    {
        var combo = Combo();
        using var driver = Open(combo);
        var list = ElementLayout.ListOf(driver.Host, combo);
        var gap = ElementLayout.ListGap(driver.Host.Look);
        var bar = new LayoutRect(list.Right - gap - 1, list.Y + gap + 1, 0, 0);

        _ = driver.Down(bar.X, bar.Y);
        _ = driver.Move(bar.X, list.Bottom);
        driver.Paint();
        _ = driver.Up(bar.X, list.Bottom);
        var last = Row(driver, combo, MostRows - 1);
        _ = driver.Move(last.X, last.Y);

        await Assert.That(driver.Host.OpenList).IsSameReferenceAs(combo);
        await Assert.That(combo.SelectedIndex).IsEqualTo(-1);
        await Assert.That(driver.Host.ListHighlight).IsEqualTo(Many - 1);
    }

    /// <summary>Verifies that a screen reader is told the highlighted item while the list is open, and the chosen one once it closes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TheSpokenValue_FollowsTheHighlight()
    {
        var combo = Combo();
        combo.SelectedIndex = Middle - 1;
        using var driver = Open(combo);

        _ = driver.Key(Key.Down);
        var open = Spoken(driver, combo);
        _ = driver.Key(Key.Escape);
        var closed = Spoken(driver, combo);

        await Assert.That(open).IsEqualTo(MiddleText);
        await Assert.That(closed).IsEqualTo(combo.Items[Middle - 1]);
    }

    /// <summary>Gets the words a screen reader is given as a combo box's value.</summary>
    /// <param name="driver">The driver.</param>
    /// <param name="combo">The combo box.</param>
    /// <returns>The words.</returns>
    private static string? Spoken(ElementDriver driver, ComboBox combo)
    {
        driver.Paint();
        return AccessibleValues.Of(combo)?.Text;
    }

    /// <summary>Makes a combo box with many items and none chosen.</summary>
    /// <returns>The combo box.</returns>
    private static ComboBox Combo() => new() { Items = [.. Enumerable.Range(0, Many).Select(static i => $"Item {i}")] };

    /// <summary>Puts a combo box in a window and opens its list.</summary>
    /// <param name="combo">The combo box.</param>
    /// <returns>The driver.</returns>
    private static ElementDriver Open(ComboBox combo)
    {
        var column = new Column();
        column.Add(combo);
        var driver = new ElementDriver(column, Width, Height);
        driver.Click(combo);
        return driver;
    }

    /// <summary>Gets the middle of a row the open list shows.</summary>
    /// <param name="driver">The driver.</param>
    /// <param name="combo">The combo box.</param>
    /// <param name="row">The row, from the first one shown.</param>
    /// <returns>The point.</returns>
    private static LayoutRect Row(ElementDriver driver, ComboBox combo, int row)
    {
        var look = driver.Host.Look;
        var list = ElementLayout.ListOf(driver.Host, combo);
        var gap = ElementLayout.ListGap(look);
        return new(list.X + gap + 1, list.Y + gap + (row * look.Metrics.RowHeight) + (look.Metrics.RowHeight >> 1), 0, 0);
    }
}
