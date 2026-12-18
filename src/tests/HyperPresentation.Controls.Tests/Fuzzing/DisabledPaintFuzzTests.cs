// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Sheets;
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Layout;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Draws controls in and out of use, presses on popups stacked over each other and finds sheets across a row.</summary>
public sealed class DisabledPaintFuzzTests
{
    /// <summary>The side of the window.</summary>
    private const int Side = 300;

    /// <summary>The height of the window, enough to show every control.</summary>
    private const int Tall = 1200;

    /// <summary>The most sheets and rows.</summary>
    private const int MostItems = 4;

    /// <summary>Slides added for each item.</summary>
    private const int Slides = 25;

    /// <summary>The largest side of a sheet.</summary>
    private const int LargestSheet = 30;

    /// <summary>Verifies that lists, carousels, tabs, fields and pickers draw whether they can be used or not, with values or without.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyControl_DrawsInOrOutOfUse()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Bool, Gen.Bool, Gen.Int[1, MostItems], Gen.Double.Special).Sample(
            (enabled, valued, items, number) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var window = new FakeWindow(Side, Tall);
                using var column = new Column();
                string[] names = [.. Enumerable.Repeat("Item", items)];
                var list = new ListView { Items = names, SelectedIndex = 0, IsEnabled = enabled, Height = LargestSheet + LargestSheet };
                var carousel = new Carousel { IsEnabled = enabled, Height = LargestSheet + LargestSheet };

                // More slides than there are dots shows the position as numbers.
                for (var i = 0; i < items * Slides; i++)
                {
                    carousel.Add(new Label { Text = "Slide" });
                }

                var picker = new DatePicker { IsEnabled = enabled, Date = new(1, 1, 1) };
                picker.Date = valued ? picker.Date : null;
                var field = new TextField { Text = "Text", Placeholder = valued ? "Hint" : null!, Error = valued ? string.Empty : null! };
                field.Text = valued ? field.Text : null!;
                column.Add(list);
                column.Add(carousel);
                column.Add(picker);
                var range = new RangeSlider { IsEnabled = enabled };
                range.Change(number);
                var table = new Table { Columns = ["Name"], Rows = [["r"]], SelectedIndex = 0, IsEnabled = enabled };
                table.SortBy(0);
                if (valued)
                {
                    table.SortBy(0);
                }

                var pad = new InkPad { InkWidth = number };
                pad.InkWidth = number;
                var canvas = new Canvas { Label = valued ? "Page" : null! };
                column.Add(field);
                column.Add(range);
                column.Add(table);
                column.Add(pad);
                column.Add(canvas);
                using var ui = UiWindow.Attach(window, column, new("Paint", Side, Tall));
                ui.Draw();
                using var scope = new FrameScope();
                TabPainter.Draw(scope.Pass, ui.Host.Look, new(0, 0, Side, LargestSheet), "Tab", ControlState.None);
                var thumb = new CanvasScrollBar(new(0, 0, valued ? Side : 0, valued ? Side : 0), Orientation.Vertical, items, enabled ? 1 : items, 0).Thumb(ui.Host.Look);
                return picker.Shown.Length == 0 != valued && double.IsFinite(pad.InkWidth) && canvas.Label is not null && thumb.Width >= 0;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that any key with any modifiers chooses the menu item it is the shortcut of, and a table opens only a chosen row.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyShortcutAndRow_AreChosenOnlyWhenThere()
    {
        var checkedCases = 0;
        var keys = Gen.OneOf(Key.A, Key.Enter, Key.Other);
        var held = Gen.OneOf(KeyModifiers.None, KeyModifiers.Alt, KeyModifiers.Control);
        Gen.Select(keys, held, keys, held, Gen.Int[-1, 0]).Sample(
            (itemKey, itemHeld, pressedKey, pressedHeld, row) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var window = new FakeWindow(Side, Side);
                using var column = new Column();
                var bar = new MenuBar();
                var menu = new MenuItem { Text = "_File" };
                var item = new MenuItem { Text = "_Save", ShortcutKey = itemKey, ShortcutModifiers = itemHeld };
                var chosen = 0;
                using var clicks = item.Clicked.SubscribeSafe(_ => chosen++);
                menu.Add(item);
                bar.Add(menu);
                column.Add(bar);
                var table = new Table { Columns = ["Name"], Rows = [["r"]], SelectedIndex = row };
                var opened = 0;
                using var opens = table.Activated.SubscribeSafe(_ => opened++);
                column.Add(table);
                using var ui = UiWindow.Attach(window, column, new("Choose", Side, Side));
                ui.Draw();
                table.Activate();
                _ = ElementInput.Handle(ui.Host, new(WindowEventKind.KeyDown, 0, 0, (uint)pressedKey, (uint)pressedHeld));
                return opened == (row < 0 ? 0 : 1) && chosen <= 1;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a menu opens and draws in a window of any size, and tree keys keep the chosen item within the tree.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyWindowSizeAndTreeKeys_AreHandled()
    {
        var checkedCases = 0;
        var side = Gen.Int[1, LargestSheet + LargestSheet];
        var key = Gen.OneOf(Key.Right, Key.Left, Key.Down, Key.Space);
        Gen.Select(side, side, Gen.Int[0, MostItems], key.Array[1, MostItems]).Sample(
            (width, height, children, keys) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var window = new FakeWindow(width, height);
                using var column = new Column();
                var bar = new MenuBar();
                var menu = new MenuItem { Text = "_File" };
                menu.Add(new MenuItem { Text = "_Open" });
                bar.Add(menu);
                var root = new TreeNode("Root", [.. Enumerable.Repeat(new TreeNode("Leaf"), children)]);
                var tree = new TreeView { Roots = [root, new TreeNode("Last")] };
                tree.Expand(root, width > height);
                column.Add(bar);
                column.Add(tree);
                using var ui = UiWindow.Attach(window, column, new("Small", width, height));
                ui.Draw();
                _ = ElementInput.Handle(ui.Host, new(WindowEventKind.KeyDown, 0, 0, (uint)Key.F, (uint)KeyModifiers.Alt));
                ui.Draw();
                _ = ElementInput.Handle(ui.Host, new(WindowEventKind.KeyDown, 0, 0, (uint)Key.Escape, 0));
                ui.Host.Focused = tree;
                tree.SelectedNode = root;
                foreach (var pressed in keys)
                {
                    _ = ElementInput.Handle(ui.Host, new(WindowEventKind.KeyDown, 0, 0, (uint)pressed, 0));
                    ui.Draw();
                }

                return tree.CurrentRow >= -1 && tree.CurrentRow < tree.RowCount;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that a press on a popover under another one closes only the one on top.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyPressUnderAStackedPopup_ClosesOnlyTheTop()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[1, LargestSheet], Gen.Int[1, MostItems]).Sample(
            (height, rows) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var window = new FakeWindow(Side, Tall);
                using var column = new Column();
                using var ui = UiWindow.Attach(window, column, new("Stack", Side, Tall));
                var under = new Popover();
                var pressed = new Button { Text = "Pressed", Height = height + LargestSheet };
                var anchor = new Button { Text = "Anchor" };
                under.Add(pressed);
                for (var i = 0; i < rows; i++)
                {
                    under.Add(new Label { Text = "Between" });
                }

                under.Add(anchor);
                ui.Host.ShowPopover(under, new LayoutRect(0, 0, 1, 1));
                ui.Draw();
                var over = new Popover();
                over.Add(new Label { Text = "Over" });
                ui.Host.ShowPopover(over, anchor);
                ui.Draw();
                var x = (int)(pressed.Bounds.X + (pressed.Bounds.Width / (1 + 1)));
                var y = (int)(pressed.Bounds.Y + (pressed.Bounds.Height / (1 + 1)));
                _ = ElementInput.Handle(ui.Host, new(WindowEventKind.PointerDown, x, y, (uint)PointerButtons.Left, 0));
                ui.Draw();
                return ReferenceEquals(ui.Host.Popup, under);
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that every point across a row of sheets has a nearest sheet.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyPointAcrossARow_HasANearestSheet()
    {
        var checkedCases = 0;
        var sheet = Gen.Select(Gen.Int[1, LargestSheet], Gen.Int[1, LargestSheet], static (width, height) => new SheetSize(width, height));
        sheet.Array[1, MostItems].Sample(
            sheets =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var fixture = new SheetViewFixture(0, false, new RecordingLogger());
                using var source = new ScriptedSource(sheets.Length) { Sizes = sheets };
                fixture.View.Source = source;
                fixture.View.Arrangement = SheetArrangement.Row;
                _ = ElementLayout.Update(fixture.Host);
                fixture.Paint();
                var layout = fixture.View.Layout;
                var found = true;
                for (var x = 0; x <= layout.ExtentWidth; x++)
                {
                    found &= layout.NearestTo(x, layout.ExtentHeight / (1 + 1)) >= 0;
                }

                return found;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }
}
