// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Types, keys, hovers and presses on controls in generated states, shown in a window.</summary>
public sealed class ElementKeyFuzzTests
{
    /// <summary>The most items or steps.</summary>
    private const int MostItems = 3;

    /// <summary>The side of the window.</summary>
    private const int Side = 200;

    /// <summary>Verifies that keys, letters, hovers and presses on any of these controls are answered, whatever they hold.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyUse_OfAControl_IsAnswered()
    {
        var checkedCases = 0;
        var use = Gen.Select(Gen.Int[0, (int)Key.Other], Gen.Int[0, Side], Gen.Int[0, Side]);
        Gen.Select(Gen.Int[0, MostItems], Gen.Bool, Gen.Bool, use.Array[1, MostItems]).Sample(
            (items, first, second, uses) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var window = new FakeWindow(Side, Side);
                using var column = new Column();
                var parts = Parts.Add(column, items, first, second);
                using var ui = UiWindow.Attach(window, column, new("Keys", Side, Side));
                ui.Draw();
                var answered = true;
                foreach (var (key, x, y) in uses)
                {
                    parts.Use(ui, (Key)key, x, y);
                    ui.Context.Post(static _ => { }, null);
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
        /// <summary>Puts the controls in a column.</summary>
        /// <param name="column">The column.</param>
        /// <param name="items">How many items they hold.</param>
        /// <param name="first">The first setting.</param>
        /// <param name="second">The second setting.</param>
        /// <returns>The controls.</returns>
        internal static Parts Add(Column column, int items, bool first, bool second)
        {
            var names = Enumerable.Repeat("Item", items).ToArray();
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

            IElement[] all = [parts.Trail, parts.Spinner, parts.Rating, parts.Range, parts.Tree, parts.Tabs, parts.Combo, parts.Field];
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
            _ = TabStrip.Key(Tabs, key);
            _ = Field.SelectedText;
            ui.Host.Focused = Combo;
            _ = ElementInput.Handle(ui.Host, new(WindowEventKind.KeyDown, 0, 0, (uint)Key.Down, (uint)KeyModifiers.Alt));
            _ = ElementInput.Handle(ui.Host, new(WindowEventKind.KeyDown, 0, 0, (uint)key, 0));
            _ = ElementInput.Handle(ui.Host, new(WindowEventKind.PointerDown, x, y, (uint)PointerButtons.Left, 0));
            _ = ElementInput.Handle(ui.Host, new(WindowEventKind.PointerUp, x, y, (uint)PointerButtons.Left, 0));
        }
    }
}
