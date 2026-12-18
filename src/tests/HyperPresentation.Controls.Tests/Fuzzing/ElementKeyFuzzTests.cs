// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Controls.Sheets;
using HyperPresentation.Core.Input;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Types, keys, hovers and presses on controls in generated states, shown in a window.</summary>
public sealed class ElementKeyFuzzTests
{
    /// <summary>The most items or steps.</summary>
    private const int MostItems = 3;

    /// <summary>The width of the window.</summary>
    private const int Side = 200;

    /// <summary>The height of the window, enough to show every control.</summary>
    private const int Tall = 2000;

    /// <summary>Verifies that keys, letters, hovers and presses on any of these controls are answered, whatever they hold.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyUse_OfAControl_IsAnswered()
    {
        var checkedCases = 0;
        var named = Gen.OneOf((int)Key.Enter, (int)Key.Space, (int)Key.Down, (int)Key.Left, (int)Key.Home, (int)Key.End, (int)Key.Right);
        var keys = Gen.Frequency((FuzzCounts.Common, Gen.Int[0, (int)Key.Other]), (FuzzCounts.Rare, named));
        var use = Gen.Select(keys, Gen.Int[0, Side], Gen.Int[0, Side]);
        Gen.Select(Gen.Int[0, MostItems], Gen.Bool, Gen.Bool, use.Array[1, MostItems]).Sample(
            (items, first, second, uses) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var window = new FakeWindow(Side, Tall);
                using var column = new Column();
                var parts = Parts.Add(column, items, first, second);
                using var ui = UiWindow.Attach(window, column, new("Keys", Side, Tall));
                ui.Draw();
                var answered = true;
                foreach (var (key, x, y) in uses)
                {
                    parts.Use(ui, (Key)key, x, y);

                    // Work that posts more work leaves some waiting when the window is pumped.
                    ui.Context.Post(static state => ((UiWindow)state!).Context.Post(static _ => { }, null), ui);
                    ui.Pump(0);
                    ui.Draw();
                    answered &= ui.IsOpen;
                }

                return answered;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>The controls used.</summary>
    /// <param name="Trail">A breadcrumb trail.</param>
    /// <param name="Spinner">An item spinner.</param>
    /// <param name="Rating">A rating.</param>
    /// <param name="Range">A range slider.</param>
    /// <param name="Tree">A tree view.</param>
    /// <param name="Tabs">A tab view.</param>
    /// <param name="Combo">A drop-down.</param>
    /// <param name="Field">A masked field.</param>
    private sealed record Parts(Breadcrumb Trail, ItemSpinner Spinner, Rating Rating, RangeSlider Range, TreeView Tree, TabView Tabs, ComboBox Combo, TextField Field)
    {
        /// <summary>The number of kinds of notice.</summary>
        private const int NoticeKinds = 4;

        /// <summary>A list that cannot be used, with a row chosen.</summary>
        private readonly ListView _list = new() { Items = ["Item"], SelectedIndex = 0, IsEnabled = false, Height = 60 };

        /// <summary>An avatar with a picture that changes.</summary>
        private readonly Avatar _avatar = new() { Text = "A B" };

        /// <summary>A canvas that may take the keyboard.</summary>
        private readonly Canvas _canvas = new() { Height = 20 };

        /// <summary>A progress bar that cannot be used.</summary>
        private readonly ProgressBar _progress = new() { IsEnabled = false, Value = 0.5 };

        /// <summary>A grid of rows with some cells hidden.</summary>
        private readonly Grid _grid = new() { Columns = 2 };

        /// <summary>A group holding a tag.</summary>
        private readonly Group _group = new();

        /// <summary>A number field typed into.</summary>
        private readonly NumberBox _number = new();

        /// <summary>A view with a pane of pages.</summary>
        private readonly NavigationView _navigation = new() { Height = 100 };

        /// <summary>Puts the controls in a column.</summary>
        /// <param name="column">The column.</param>
        /// <param name="items">How many items they hold.</param>
        /// <param name="first">The first setting.</param>
        /// <param name="second">The second setting.</param>
        /// <returns>The controls.</returns>
        internal static Parts Add(Column column, int items, bool first, bool second)
        {
            string[] names = [.. Enumerable.Repeat("Item", items)];
            var parts = new Parts(
                new() { Items = names },
                new() { Items = names },
                new() { IsReadOnly = first },
                new() { IsEnabled = second },
                new() { Roots = [new("Root", [new("Hidden")])] },
                new(),
                new() { Items = names },
                new() { Mask = first ? "00" : string.Empty, Text = second ? null! : "12" });
            for (var i = 0; i < items; i++)
            {
                parts.Tabs.Add(new TabPage { Header = "Page", IsClosable = first });
            }

            parts._canvas.IsFocusable = first;
            parts._grid.Add(new Label { Text = "Hidden", IsVisible = false });
            parts._grid.Add(new Label { Text = "Shown" });
            parts.Tabs.IsEnabled = first || second;
            parts.Spinner.IsWrapping = second;
            parts.Tree.Expand(parts.Tree.Roots[0], first);
            IElement[] all =
            [
                parts.Trail, parts.Spinner, parts.Rating, parts.Range, parts.Tree, parts.Tabs, parts.Combo, parts.Field,
                parts._list, parts._avatar, parts._canvas, parts._progress, parts._grid, parts._group, parts._navigation, parts._number,
            ];
            parts._group.Add(new Tag { Text = "Grouped" });
            parts._navigation.Add(new Label { Text = "First page" });
            parts._navigation.Add(new Label { Text = "Second page" });
            if (second)
            {
                parts.Tabs.Add(new Label { Text = "Not a page" });
            }

            foreach (var element in all)
            {
                column.Add(element);
            }

            return parts;
        }

        /// <summary>Keys, types, hovers and presses on the controls.</summary>
        /// <param name="ui">The running tree.</param>
        /// <param name="key">The key.</param>
        /// <param name="x">The pointer's x.</param>
        /// <param name="y">The pointer's y.</param>
        internal void Use(UiWindow ui, Key key, int x, int y)
        {
            var look = ui.Host.Look;
            _ = ElementBreadcrumbs.Key(Trail, key);
            _ = ElementChoices.Type(Spinner, new('i'));
            _ = ElementChoices.Hover(look, Rating, x);
            _ = ElementChoices.Hover(look, Rating, x);
            ElementRangeSliders.Press(look, Range, x);
            _ = Tree.RowOf(Tree.Roots[0].Children[0]);
            _ = Tree.RowOf(Tree.Roots[0]);
            _ = ElementChoices.Type(Rating, new('i'));
            Field.IsEnabled = x % (1 + 1) == 0;
            Field.Edit("34", 1);
            Field.IsEnabled = true;
            ElementSuggestions.Take(ui.Host, Field);
            _avatar.Image = ImagePixels.FromDecoded(HyperCodecs.Images.RedGreenBlueAlphaImage.CopyFrom(new(1, 1), [0, 0, 0, byte.MaxValue], CancellationToken.None), CancellationToken.None);
            ui.Host.ShowToast("Note", (InfoKind)(y % NoticeKinds));
            _ = ElementInput.Handle(ui.Host, new(WindowEventKind.PointerDown, (int)_canvas.Bounds.X, (int)_canvas.Bounds.Y, (uint)PointerButtons.Left, 0));
            _ = ElementInput.Handle(ui.Host, new(WindowEventKind.PointerDown, (int)_canvas.Bounds.X, (int)_canvas.Bounds.Y, (uint)PointerButtons.Left, 0));
            _ = ElementShortcuts.ValueOf(new ShortcutField());
            _ = ElementShortcuts.ValueOf(Field);
            Spinner.Step(x - y);
            ui.Host.Focused = Tree;
            _ = ElementInput.Handle(ui.Host, new(WindowEventKind.KeyDown, 0, 0, (uint)Key.Right, 0));
            ui.Host.Focused = Combo;
            _ = ElementInput.Handle(ui.Host, new(WindowEventKind.KeyDown, 0, 0, (uint)Key.Down, (uint)KeyModifiers.Alt));
            var names = Combo.Items;
            if (ui.Host.OpenList is { } open)
            {
                // The pointer over the list's edges and rows lights a row or none.
                var list = ElementLayout.ListOf(ui.Host, open);
                for (var down = (int)list.Y; down < list.Bottom; down++)
                {
                    _ = ElementInput.Handle(ui.Host, new(WindowEventKind.PointerMoved, (int)list.X + 1, down, 0, 0));
                }
            }

            Combo.Items = [];
            _ = ElementInput.Handle(ui.Host, new(WindowEventKind.KeyDown, 0, 0, (uint)Key.Down, 0));
            Combo.Items = names;
            new Slider { IsEnabled = false }.Change(x);
            ElementDates.Open(ui.Host, new() { IsEnabled = false });
            ElementDates.Open(ui.Host, new() { Date = x % (1 + 1) == 0 ? new DateOnly(1, 1, 1) : null });
            ui.Draw();
            ui.Host.CloseAllPopups();
            ui.Host.Focused = _number;
            const string Typed = "0-+.,' a";
            _ = ElementInput.Handle(ui.Host, new(WindowEventKind.TextInput, 0, 0, Typed[y % Typed.Length], 0));
            ui.Host.Focused = _navigation.Pane;
            _ = ElementInput.Handle(ui.Host, new(WindowEventKind.KeyDown, 0, 0, (uint)Key.Down, 0));
            Tabs.RequestClose(Tabs.Children.Count - 1);
            using var renderer = new SheetRenderer(new CpuSurfaceFactory());
            using var view = new SheetView { Renderer = x % (1 + 1) == 0 ? renderer : null };
            _ = TabStrip.Key(Tabs, key);
            Tabs.RequestClose((x % (MostItems + MostItems)) - 1);
            _ = Field.SelectedText;
            ui.Host.Focused = Combo;
            _ = ElementInput.Handle(ui.Host, new(WindowEventKind.KeyDown, 0, 0, (uint)Key.Down, (uint)KeyModifiers.Alt));
            _ = ElementInput.Handle(ui.Host, new(WindowEventKind.KeyDown, 0, 0, (uint)key, 0));
            _ = ElementInput.Handle(ui.Host, new(WindowEventKind.PointerDown, x, y, (uint)PointerButtons.Left, 0));
            _ = ElementInput.Handle(ui.Host, new(WindowEventKind.PointerUp, x, y, (uint)PointerButtons.Left, 0));
        }
    }
}
