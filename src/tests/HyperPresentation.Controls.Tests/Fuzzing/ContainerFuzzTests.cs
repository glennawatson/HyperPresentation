// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Conventions;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Layout;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Fills accordions, grids, popovers and menu bars in generated ways and uses them.</summary>
public sealed class ContainerFuzzTests
{
    /// <summary>The most children of a container.</summary>
    private const int MostChildren = 5;

    /// <summary>The most steps.</summary>
    private const int MostSteps = 12;

    /// <summary>The largest number a step chooses with.</summary>
    private const int Choices = 100;

    /// <summary>The window's width.</summary>
    private const int Width = 320;

    /// <summary>The window's height.</summary>
    private const int Height = 240;

    /// <summary>Verifies that opening a section of an accordion closes every other section that can be closed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyAccordion_KeepsOneSectionOpen()
    {
        var checkedCases = 0;
        var section = Gen.Select(Gen.Bool, Gen.Int[0, MostChildren], static (open, kind) => new Section(open, kind != 0, kind != 1));
        Gen.Select(section.Array[1, MostChildren], Gen.Int[0, Choices].Array[0, MostSteps]).Sample(
            (sections, opened) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var accordion = new Accordion();
                foreach (var (open, enabled, expander) in sections)
                {
                    accordion.Add(expander ? new Expander { IsExpanded = open, IsEnabled = enabled } : new Label { Text = "Between" });
                }

                var kept = true;
                foreach (var pick in opened)
                {
                    if (accordion.Children[pick % accordion.Children.Count] is not Expander chosen)
                    {
                        continue;
                    }

                    var wasOpen = chosen.IsExpanded;
                    chosen.Toggle();
                    kept &= wasOpen || !chosen.IsExpanded
                        || accordion.Children.ToArray().OfType<Expander>().All(other => other == chosen || !other.IsExpanded || !other.IsEnabled);
                }

                return kept;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a uniform grid with any children shown or hidden, and a popover over any place, lay out and draw.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyGridAndPopover_LayOutAndDraw()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Bool.Array[0, MostChildren], Gen.Int[1, MostChildren], Gen.Bool, Gen.Int[0, Height], Gen.Int[0, Choices]).Sample(
            (shown, columns, over, anchor, key) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var window = new FakeWindow(Width, Height);
                using var column = new Column();
                var grid = new Grid { Columns = columns, IsUniform = true };
                foreach (var visible in shown)
                {
                    grid.Add(new Button { Text = "Cell", IsVisible = visible });
                }

                column.Add(grid);
                using var ui = UiWindow.Attach(window, column, new("Grid", Width, Height));
                var popover = new Popover { OverAnchor = over };
                popover.Add(new Label { Text = "Over" });
                ui.Host.ShowPopover(popover, new LayoutRect(anchor, anchor, MostChildren, MostChildren));
                ui.Draw();
                _ = ElementPanels.Key(grid, (Key)(key % ((int)Key.Other + 1)));
                var placed = popover.Bounds.Y >= 0 && popover.Bounds.Bottom <= Height;
                if (key % (1 + 1) == 0)
                {
                    // A popup that is not a popover is placed by its parent.
                    ui.Host.OpenPopup(new Label { Text = "Plain" });
                    ui.Draw();
                }

                PressBesideAList(ui, anchor, key);

                return placed;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that a menu bar's menus open, move, fit and answer whatever is asked, including titles and items that are not there.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyMenuUse_IsAnswered()
    {
        var checkedCases = 0;
        var step = Gen.Select(Gen.Int[0, MostChildren + 1 + 1], Gen.Int[0, Choices], static (kind, pick) => new Step(kind, pick));
        Gen.Select(Gen.Int[0, Choices], step.Array[1, MostSteps]).Sample(
            (setup, steps) =>
            {
                _ = Interlocked.Increment(ref checkedCases);

                // Some windows are too short to show a row of a menu.
                using var window = new FakeWindow(Width, setup % (1 + 1 + 1 + 1 + 1) == 0 ? MostChildren : Height);
                using var column = new Column();
                var bar = new MenuBar();
                var menus = new Menus(bar, setup);
                column.Add(bar);
                using var ui = UiWindow.Attach(window, column, new("Menus", Width, Height));
                ui.Draw();
                ui.Host.Conventions = setup % (1 + 1) == 0 ? InputConventions.MacOS : InputConventions.Windows;
                ui.Host.OpenMenusOnHover = setup % (1 + 1 + 1) != 0;
                foreach (var next in steps)
                {
                    Refusals.Allow(() => menus.Take(ui, next));
                    ui.Draw();
                    Walk(window.Tree);
                    _ = ElementMenus.OpenFirst(ui.Host);
                    ui.Draw();
                    Walk(window.Tree);
                }

                return ui.IsOpen;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies an open menu takes any key, whichever order they are pressed in, keys it does not know included.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyKeyOnAnOpenMenu_IsTaken()
    {
        var checkedCases = 0;
        Gen.Shuffle(Enum.GetValues<Key>()).Sample(
            keys =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var window = new FakeWindow(Width, Height);
                using var column = new Column();
                var bar = new MenuBar();
                _ = new Menus(bar, 0);
                column.Add(bar);
                using var ui = UiWindow.Attach(window, column, new("Menus", Width, Height));
                ui.Draw();
                foreach (var key in keys)
                {
                    _ = ElementMenus.OpenFirst(ui.Host);
                    _ = ElementInput.Handle(ui.Host, new(WindowEventKind.KeyDown, 0, 0, (uint)key, 0));
                    ui.Draw();
                }

                return ui.IsOpen;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that resizing a column of a table with any number of columns, and pressing anywhere on a tree, are answered.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRowsUse_IsAnswered()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[0, MostChildren], Gen.Int[-1, MostChildren], Gen.Int[0, Width], Gen.Int[0, Width], Gen.Int[0, Height]).Sample(
            (columns, resizing, moved, x, y) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var window = new FakeWindow(Width, Height);
                using var column = new Column();
                var table = new Table { Columns = [.. Enumerable.Repeat("Name", columns)], Rows = [["r"]] };
                var tree = new TreeView { Roots = [new("Root", [new("Child")]), new("Leaf")] };
                column.Add(table);
                column.Add(tree);
                using var ui = UiWindow.Attach(window, column, new("Rows", Width, Height));
                ui.Draw();
                table.Resizing = resizing;
                ElementRows.Resize(ui.Host.Look, table, moved);
                _ = ElementInput.Handle(ui.Host, new(WindowEventKind.PointerDown, x, y, (uint)PointerButtons.Left, 0));
                _ = ElementInput.Handle(ui.Host, new(WindowEventKind.PointerUp, x, y, (uint)PointerButtons.Left, 0));
                ui.Draw();
                return ui.IsOpen;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that a canvas anywhere, mounted or not, takes a tree and reports changes, before and after its reader is gone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyCanvasPlacement_TakesATreeAndChanges()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[0, MostChildren], Gen.Bool, Gen.Bool, Gen.Int[-1, 0], Gen.Int[1, MostChildren * MostChildren * MostChildren]).Sample(
            (placement, gone, removes, root, side) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var window = new FakeWindow(Width, Height);
                using var column = new Column();
                var button = new Button { Text = "Anchor" };
                column.Add(button);
                using var ui = UiWindow.Attach(window, column, new("Canvas", Width, Height));
                ui.Draw();
                var canvas = new Canvas();
                Place(ui, column, button, canvas, placement);
                var readers = ui.Host.Reader;
                using var changes = readers?.Changes.SubscribeSafe(static _ => { });
                if (gone)
                {
                    readers?.Dispose();
                }

                var tree = new FuzzCanvasTree([0, placement]);
                using var source = new RootedTree(root);
                canvas.AccessibleContent = source;
                ui.Draw();
                source.Raise(new(AccessibleChangeKind.Name, root, null, null));
                readers?.ChangeCanvas(canvas, removes ? null : tree);
                readers?.PublishCanvasChange(canvas, new(AccessibleChangeKind.Announcement, 0, null, null) { Message = "Changed" });
                source.Raise(new(AccessibleChangeKind.Name, root, null, null));
                ScrollIn(ui, canvas, side);
                return readers is not null;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Puts a canvas nowhere, in the column, or in a popover anchored on a button or on the column, open or closed.</summary>
    /// <param name="ui">The running tree.</param>
    /// <param name="column">The column.</param>
    /// <param name="button">The button.</param>
    /// <param name="canvas">The canvas.</param>
    /// <param name="placement">Where it goes.</param>
    private static void Place(UiWindow ui, Column column, Button button, Canvas canvas, int placement)
    {
        if (placement == 0)
        {
            return;
        }

        if (placement == 1)
        {
            column.Add(canvas);
        }
        else
        {
            var popover = new Popover();
            popover.Add(canvas);
            ui.Host.ShowPopover(popover, placement % (1 + 1) == 0 ? button : column);
        }

        ui.Draw();
        if (placement <= 1 + 1 + 1)
        {
            return;
        }

        ui.Host.ClosePopover();
        ui.Draw();
    }

    /// <summary>Opens a list inside a popover, then presses beside it, on the popover or away from it.</summary>
    /// <param name="ui">The running tree.</param>
    /// <param name="x">The press's x.</param>
    /// <param name="y">The press's y.</param>
    private static void PressBesideAList(UiWindow ui, int x, int y)
    {
        var popover = new Popover();
        var combo = new ComboBox { Items = ["One", "Two"] };
        var beside = new Button { Text = "A button wide enough to press beside the list" };
        popover.Add(beside);
        popover.Add(combo);
        ui.Host.ShowPopover(popover, new LayoutRect(0, 0, 1, 1));
        ui.Draw();
        ui.Host.Focused = combo;
        _ = ElementInput.Handle(ui.Host, new(WindowEventKind.KeyDown, 0, 0, (uint)Key.Down, (uint)KeyModifiers.Alt));
        ui.Draw();
        var box = popover.Bounds;

        // A popover opened from inside the first stacks over it, and a press on the first closes only the second.
        var inner = new Popover();
        inner.Add(new Label { Text = "Inner" });
        ui.Host.ShowPopover(inner, beside);
        ui.Draw();
        _ = ElementInput.Handle(ui.Host, new(WindowEventKind.PointerDown, (int)box.X + (x % Math.Max(1, (int)box.Width)), (int)box.Y + 1, (uint)PointerButtons.Left, 0));
        ui.Host.ShowPopover(popover, new LayoutRect(0, 0, 1, 1));
        ui.Draw();
        var pressedX = x % (1 + 1) == 0 ? (int)box.Right - 1 - (x % MostSteps) : x;
        for (var down = (int)box.Y; down < Height; down += MostSteps)
        {
            _ = ElementInput.Handle(ui.Host, new(WindowEventKind.PointerMoved, (int)box.X + (x % Math.Max(1, (int)box.Width)), down, 0, 0));
        }

        _ = ElementInput.Handle(ui.Host, new(WindowEventKind.PointerDown, pressedX, (int)box.Y + (y % MostSteps), (uint)PointerButtons.Left, 0));
        ui.Draw();
    }

    /// <summary>Gives a canvas a small size and a long scroll, then drags along each of its edges.</summary>
    /// <param name="ui">The running tree.</param>
    /// <param name="canvas">The canvas.</param>
    /// <param name="side">The canvas's side.</param>
    private static void ScrollIn(UiWindow ui, Canvas canvas, int side)
    {
        canvas.Width = side;
        canvas.Height = side;
        canvas.IsFocusable = side % (1 + 1) == 0;
        canvas.SetScrollExtent(new(Width, Height));
        _ = canvas.SetScrollState(new(new(Width, Height), new(side, side), 1, 1));
        ui.Draw();
        var box = canvas.Bounds;
        int[] across = [(int)box.Right - 1, (int)box.X + 1];
        int[] down = [(int)box.Y, (int)box.Bottom - 1];
        for (var i = 0; i < across.Length; i++)
        {
            _ = ElementInput.Handle(ui.Host, new(WindowEventKind.PointerDown, across[0], down[i], (uint)PointerButtons.Left, 0));
            _ = ElementInput.Handle(ui.Host, new(WindowEventKind.PointerMoved, across[i], down[1], (uint)PointerButtons.Left, 0));
            _ = ElementInput.Handle(ui.Host, new(WindowEventKind.PointerUp, across[i], down[1], (uint)PointerButtons.Left, 0));
        }
    }

    /// <summary>Reads every published part.</summary>
    /// <param name="tree">The published tree.</param>
    private static void Walk(IAccessibleTree? tree)
    {
        if (tree is null)
        {
            return;
        }

        var waiting = new Stack<int>();
        waiting.Push(tree.RootId);
        while (waiting.TryPop(out var id))
        {
            foreach (var child in tree.Get(id)?.Children ?? [])
            {
                waiting.Push(child);
            }
        }
    }

    /// <summary>A menu bar with a submenu, and a title that is not on it.</summary>
    private sealed class Menus
    {
        /// <summary>Every item, the one not on the bar last.</summary>
        private readonly List<MenuItem> _items = [];

        /// <summary>The bar.</summary>
        private readonly MenuBar _bar;

        /// <summary>Initializes a new instance of the <see cref="Menus"/> class.</summary>
        /// <param name="bar">The bar to fill.</param>
        /// <param name="setup">Chooses what is shown.</param>
        internal Menus(MenuBar bar, int setup)
        {
            _bar = bar;
            foreach (var title in new[] { "_File", "_Edit" })
            {
                var menu = new MenuItem { Text = title, IsVisible = (setup & (1 << _items.Count)) == 0, IsEnabled = (setup & (1 << (1 + 1 + 1))) == 0 };
                bar.Add(menu);
                _items.Add(menu);
                var deeper = new MenuItem { Text = "_Open" };
                menu.Add(deeper);
                _items.Add(deeper);
                var leaf = new MenuItem { Text = "_Recent" };
                deeper.Add(leaf);
                _items.Add(leaf);
            }

            if ((setup & (1 << (1 + 1))) != 0)
            {
                bar.Add(new Label { Text = "Not a title" });
            }

            var stray = new MenuItem { Text = "_Stray" };
            stray.Add(new MenuItem { Text = "_Lost" });
            _items.Add(stray);
        }

        /// <summary>Takes one step.</summary>
        /// <param name="ui">The running tree.</param>
        /// <param name="step">The step.</param>
        internal void Take(UiWindow ui, Step step)
        {
            var item = _items[step.Pick % _items.Count];
            switch (step.Kind)
            {
                case 0:
                {
                    ElementMenus.OpenFromBar(ui.Host, _bar, item);
                    break;
                }

                case 1:
                {
                    _ = ElementMenus.OpenByAccessKey(ui.Host, step.Pick % (1 + 1) == 0 ? item.Access.Key : Key.Other);
                    break;
                }

                case 1 + 1:
                {
                    _ = ElementMenus.Activate(ui.Host, item);
                    break;
                }

                case 1 + 1 + 1 when ui.Host.Menus.Count > 0:
                {
                    // Another row lit under an open submenu closes it when the menus are fitted again.
                    ui.Host.Menus[0].Highlight = (step.Pick % (1 + 1)) - 1;
                    ElementMenus.Reflow(ui.Host);
                    break;
                }

                case 1 + 1 + 1 + 1 + 1 + 1:
                {
                    // Opening a submenu and then lighting another row closes it when the menus are fitted again.
                    // A menu of a title that is not on the bar moves to the bar's first.
                    ElementMenus.OpenFromBar(ui.Host, _bar, _items[^1]);
                    _ = ElementInput.Handle(ui.Host, new(WindowEventKind.KeyDown, 0, 0, (uint)Key.Left, 0));
                    ElementMenus.OpenFromBar(ui.Host, _bar, _items[0]);
                    _ = ElementInput.Handle(ui.Host, new(WindowEventKind.KeyDown, 0, 0, (uint)Key.Down, 0));
                    _ = ElementInput.Handle(ui.Host, new(WindowEventKind.KeyDown, 0, 0, (uint)Key.Right, 0));
                    if (ui.Host.Menus.Count > 1)
                    {
                        ui.Host.Menus[0].Highlight = (step.Pick % (1 + 1)) - 1;
                        ElementMenus.Reflow(ui.Host);
                    }

                    break;
                }

                case 1 + 1 + 1 + 1:
                {
                    Key[] keys = [Key.Up, Key.Down, Key.Left, Key.Right, Key.Enter, Key.Escape, Key.F, Key.E, Key.O, Key.R];
                    _ = ElementInput.Handle(ui.Host, new(WindowEventKind.KeyDown, 0, 0, (uint)keys[step.Pick % keys.Length], 0));
                    break;
                }

                default:
                {
                    _ = ElementInput.Handle(ui.Host, new(WindowEventKind.PointerMoved, step.Pick, step.Pick, 0, 0));
                    break;
                }
            }
        }
    }

    /// <summary>A tree of one part whose root may be no part at all.</summary>
    /// <param name="root">The root's identifier.</param>
    private sealed class RootedTree(int root) : IAccessibleTree, IDisposable
    {
        /// <summary>The changes.</summary>
        private readonly Signal<AccessibleChange> _changes = new();

        /// <inheritdoc/>
        public int RootId => root;

        /// <inheritdoc/>
        public int FocusedId => -1;

        /// <inheritdoc/>
        public IObservable<AccessibleChange> Changes => _changes;

        /// <inheritdoc/>
        public AccessibleNode? Get(int id) => null;

        /// <inheritdoc/>
        public int HitTest(int x, int y) => -1;

        /// <inheritdoc/>
        public bool DoAction(int id, int action) => false;

        /// <inheritdoc/>
        public bool Focus(int id) => false;

        /// <inheritdoc/>
        public bool SetCaret(int id, int offset) => false;

        /// <inheritdoc/>
        public void Dispose() => _changes.Dispose();

        /// <summary>Signals a change.</summary>
        /// <param name="change">The change.</param>
        internal void Raise(AccessibleChange change) => _changes.OnNext(change);
    }

    /// <summary>One section of an accordion.</summary>
    /// <param name="Open">Whether it starts open.</param>
    /// <param name="Enabled">Whether it can be used.</param>
    /// <param name="Expander">Whether it is a section rather than a label.</param>
    private sealed record Section(bool Open, bool Enabled, bool Expander);

    /// <summary>One step.</summary>
    /// <param name="Kind">What happens.</param>
    /// <param name="Pick">Chooses the rest.</param>
    private sealed record Step(int Kind, int Pick);
}
