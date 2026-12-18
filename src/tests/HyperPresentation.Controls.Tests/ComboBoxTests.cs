// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks a combo box's items, choosing and the text it shows.</summary>
public sealed class ComboBoxTests
{
    /// <summary>Three items.</summary>
    private const int Three = 3;

    /// <summary>The window's width.</summary>
    private const int Width = 320;

    /// <summary>The window's height.</summary>
    private const int Height = 240;

    /// <summary>Verifies choosing signals once, and refuses a place out of range, the same item and a disabled box.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Choose_SignalsChangesOnly()
    {
        var combo = new ComboBox { Items = ["a", "b"] };
        var chosen = new List<int>();
        using var watch = combo.SelectedIndexChanged.SubscribeSafe(chosen.Add);

        combo.Choose(1);
        combo.Choose(1);
        combo.Choose(-1);
        combo.Choose(Three);
        combo.IsEnabled = false;
        combo.Choose(0);

        await Assert.That(chosen.Count).IsEqualTo(1);
        await Assert.That(combo.SelectedText).IsEqualTo("b");
    }

    /// <summary>Verifies that the arrows on an empty combo box, closed or open, choose nothing and do not fail.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Arrows_OnAnEmptyBox_ChooseNothing()
    {
        // The element edge sweep found that Up and Down clamped to an empty range and threw.
        using var window = new FakeWindow(Width, Height);
        var combo = new ComboBox();
        var root = new Column();
        root.Add(combo);
        using var ui = Hosting.UiWindow.Attach(window, root, new("Combo", 0, 0));
        ui.Draw();
        ui.Host.Focus(combo);

        var closed = ElementInput.Handle(ui.Host, Key(Core.Input.Key.Down));
        combo.Items = ["a"];
        _ = ElementInput.Handle(ui.Host, Key(Core.Input.Key.Space));
        combo.Items = [];
        var open = ElementInput.Handle(ui.Host, Key(Core.Input.Key.Down));

        await Assert.That(closed).IsFalse();
        await Assert.That(open).IsTrue();
        await Assert.That(ui.Host.ListHighlight).IsEqualTo(-1);
        await Assert.That(combo.SelectedIndex).IsEqualTo(-1);
    }

    /// <summary>Verifies replacing the items keeps the choice in range, null clears them, and the text is empty when nothing is chosen.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Items_KeepTheChoiceInRange()
    {
        var combo = new ComboBox { Items = ["a", "b", "c"] };

        combo.SelectedIndex = Three;
        var clamped = combo.SelectedIndex;
        combo.Items = ["a"];
        var kept = combo.SelectedIndex;
        combo.Items = null!;
        combo.SelectedIndex = AtRunTime.Value(-Three);

        await Assert.That(clamped).IsEqualTo(Three - 1);
        await Assert.That(kept).IsEqualTo(0);
        await Assert.That(combo.SelectedText).IsEmpty();
        await Assert.That(combo.SelectedIndex).IsEqualTo(-1);
    }

    /// <summary>Verifies that a press in an open list's top gap, or on a row whose item has since gone, closes the list without choosing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Press_OffTheRows_ClosesWithoutChoosing()
    {
        var combo = new ComboBox { Items = ["a", "b"] };
        var column = new Column();
        column.Add(combo);
        using var driver = new ElementDriver(column, Width, Height);
        driver.Click(combo);
        var list = ElementLayout.ListOf(driver.Host, combo);
        driver.ClickAt(list.X + 1, list.Y);
        var gapOpen = driver.Host.OpenList;
        driver.Click(combo);
        combo.Items = [];
        driver.ClickAt(list.X + 1, list.Y + ElementLayout.ListGap(driver.Host.Look) + 1);

        await Assert.That(gapOpen).IsNull();
        await Assert.That(driver.Host.OpenList).IsNull();
        await Assert.That(combo.SelectedIndex).IsEqualTo(-1);
    }

    /// <summary>Makes a key press with no modifiers.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The event.</returns>
    private static Windowing.Windows.WindowEvent Key(Core.Input.Key key) => new(Windowing.Windows.WindowEventKind.KeyDown, 0, 0, (uint)key, 0);
}
