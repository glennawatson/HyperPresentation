// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Generates menus and turns the generated items into elements.</summary>
internal static class MenuGen
{
    /// <summary>The most items of one menu.</summary>
    private const int MostItems = 4;

    /// <summary>The most menus inside a menu.</summary>
    private const int Depth = 2;

    /// <summary>The settings an item's choice holds.</summary>
    private const int Choices = 256;

    /// <summary>The bit for a separator in place of an item.</summary>
    private const int Divides = 1;

    /// <summary>The bit for an item that is off.</summary>
    private const int Disabled = 2;

    /// <summary>The bit for an item that is hidden.</summary>
    private const int Hidden = 4;

    /// <summary>The bit for an item that ticks.</summary>
    private const int Ticks = 8;

    /// <summary>The bit for an item with a shortcut.</summary>
    private const int Shortcut = 16;

    /// <summary>The bit for a written shortcut.</summary>
    private const int Written = 32;

    /// <summary>The labels items are given.</summary>
    private static readonly string[] Labels = ["_File", "_Edit", "_View", "Cu_t", "_Copy", "Paste __ as", string.Empty, "A very long label that will not fit in a narrow window at all", "Ünicode _ß"];

    /// <summary>Gets the menus of a menu bar, often none.</summary>
    internal static Gen<MenuSpec[]> Bar { get; } = Gen.Frequency((1, Gen.Const(Array.Empty<MenuSpec>())), (1, Item(Depth).Array[1, MostItems]));

    /// <summary>Gets the items of the menu opened on some elements, often none.</summary>
    internal static Gen<MenuSpec[]> Targets { get; } = Gen.Frequency((1, Gen.Const(Array.Empty<MenuSpec>())), (1, Item(Depth - 1).Array[1, MostItems]));

    /// <summary>Builds a menu bar.</summary>
    /// <param name="specs">Its menus.</param>
    /// <returns>The bar.</returns>
    internal static MenuBar BuildBar(MenuSpec[] specs)
    {
        var bar = new MenuBar { Wrap = (specs[0].Choice & Divides) != 0 };
        foreach (var spec in specs)
        {
            bar.Add(Build(spec));
        }

        return bar;
    }

    /// <summary>Builds a button that opens a menu.</summary>
    /// <param name="specs">Its items.</param>
    /// <returns>The button.</returns>
    internal static MenuButton BuildButton(MenuSpec[] specs)
    {
        var button = new MenuButton { Text = specs[0].Text, IsSplit = (specs[0].Choice & Disabled) != 0 };
        foreach (var spec in specs[0].Nested)
        {
            button.Add(Build(spec));
        }

        return button;
    }

    /// <summary>Builds a context menu.</summary>
    /// <param name="specs">Its items.</param>
    /// <returns>The menu.</returns>
    internal static Menu BuildMenu(MenuSpec[] specs)
    {
        var menu = new Menu();
        foreach (var spec in specs)
        {
            menu.Add((spec.Choice & Divides) != 0 ? new Separator() : Build(spec));
        }

        return menu;
    }

    /// <summary>Gets one item and its submenu.</summary>
    /// <param name="depth">How many more menus may be inside it.</param>
    /// <returns>The generator.</returns>
    private static Gen<MenuSpec> Item(int depth) => Gen.Select(
        Gen.OneOf(Labels),
        Gen.Int[0, Choices - 1],
        depth == 0 ? Gen.Const(Array.Empty<MenuSpec>()) : Gen.Frequency((1 + 1, Gen.Const(Array.Empty<MenuSpec>())), (1, Gen.Int[1, MostItems].SelectMany(count => Item(depth - 1).Array[count]))),
        static (text, choice, nested) => new MenuSpec(text, choice, nested));

    /// <summary>Builds a menu item.</summary>
    /// <param name="spec">What was generated.</param>
    /// <returns>The item with its submenu.</returns>
    private static MenuItem Build(MenuSpec spec)
    {
        var item = new MenuItem { Text = spec.Text, IsCheckable = (spec.Choice & Ticks) != 0 };
        item.IsEnabled = (spec.Choice & Disabled) == 0;
        item.IsVisible = (spec.Choice & Hidden) == 0;
        if ((spec.Choice & Shortcut) != 0)
        {
            item.ShortcutKey = Core.Input.Key.Enter;
            item.ShortcutModifiers = Core.Input.KeyModifiers.Control;
        }

        if ((spec.Choice & Written) != 0)
        {
            item.Shortcut = "Ctrl+Shift+Y";
        }

        foreach (var nested in spec.Nested)
        {
            item.Add((nested.Choice & Divides) != 0 ? new Separator() : Build(nested));
        }

        return item;
    }
}
