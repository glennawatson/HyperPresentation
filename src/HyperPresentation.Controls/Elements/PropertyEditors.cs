// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Elements;

/// <summary>Makes a <see cref="PropertyGrid"/>'s child: one grid of names and editors, so every editor lines up, with a heading row for each category.</summary>
public static class PropertyEditors
{
    /// <summary>The columns of the grid: the name of a property and its editor.</summary>
    private const int GridColumns = 2;

    /// <summary>The base of the decimal places a number steps by.</summary>
    private const double Ten = 10;

    /// <summary>The written value of a toggle that is on.</summary>
    private const string On = "true";

    /// <summary>The written value of a toggle that is off.</summary>
    private const string Off = "false";

    /// <summary>Makes the grid's children again from its properties, in the order their categories first appear.</summary>
    /// <param name="grid">The grid.</param>
    public static void Build(PropertyGrid grid)
    {
        EndWatches(grid);
        var children = grid.Children;
        for (var i = children.Count - 1; i >= 0; i--)
        {
            var child = children[i];
            _ = Panels.Remove(grid, child);
            child.Dispose();
        }

        var properties = grid.Properties;
        var rows = new Grid { Columns = GridColumns };
        var done = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < properties.Count; i++)
        {
            var category = properties[i].Category ?? string.Empty;
            if (done.Add(category))
            {
                AddCategory(grid, rows, category);
            }
        }

        grid.Add(rows);
    }

    /// <summary>Ends the watches on a grid's editors.</summary>
    /// <param name="grid">The grid.</param>
    public static void EndWatches(PropertyGrid grid)
    {
        var watches = grid.EditorWatches;
        for (var i = 0; i < watches.Count; i++)
        {
            watches[i].Dispose();
        }

        watches.Clear();
    }

    /// <summary>Gets the decimal places a number is written with, so its editor shows it as given.</summary>
    /// <param name="value">The number as text.</param>
    /// <returns>The places.</returns>
    public static int DecimalsOf(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        var point = value.IndexOf('.', StringComparison.Ordinal);
        return point < 0 ? 0 : Math.Min(value.Length - point - 1, NumberBox.MostDecimals);
    }

    /// <summary>Adds a category's heading row, unless it has none, and a row for each of its properties.</summary>
    /// <param name="grid">The property grid.</param>
    /// <param name="rows">The grid of names and editors.</param>
    /// <param name="category">The category.</param>
    private static void AddCategory(PropertyGrid grid, Grid rows, string category)
    {
        if (category.Length > 0)
        {
            rows.Add(new Label { Text = category, Kind = Painting.LabelKind.Heading });
            rows.Add(new Spacer());
        }

        var properties = grid.Properties;
        for (var i = 0; i < properties.Count; i++)
        {
            var item = properties[i];
            if (!string.Equals(item.Category ?? string.Empty, category, StringComparison.Ordinal))
            {
                continue;
            }

            rows.Add(new Label { Text = item.Name });
            rows.Add(EditorFor(grid, item));
        }
    }

    /// <summary>Makes a property's editor and watches it for the user's edits.</summary>
    /// <param name="grid">The property grid.</param>
    /// <param name="item">The property.</param>
    /// <returns>The editor.</returns>
    private static IElement EditorFor(PropertyGrid grid, PropertyItem item) => item.Kind switch
    {
        PropertyKind.Number => NumberEditor(grid, item),
        PropertyKind.Toggle => ToggleEditor(grid, item),
        PropertyKind.Choice => ChoiceEditor(grid, item),
        _ => TextEditor(grid, item),
    };

    /// <summary>Makes a text field for a text property.</summary>
    /// <param name="grid">The property grid.</param>
    /// <param name="item">The property.</param>
    /// <returns>The editor.</returns>
    private static TextField TextEditor(PropertyGrid grid, PropertyItem item)
    {
        var field = new TextField { Text = item.Value, IsReadOnly = item.IsReadOnly };
        grid.EditorWatches.Add(field.TextChanged.SubscribeSafe(text => grid.Report(new(item.Name, text))));
        return field;
    }

    /// <summary>Makes a number box for a number property, open to any number, showing and stepping by the last decimal place it was given with.</summary>
    /// <param name="grid">The property grid.</param>
    /// <param name="item">The property.</param>
    /// <returns>The editor.</returns>
    private static NumberBox NumberEditor(PropertyGrid grid, PropertyItem item)
    {
        _ = double.TryParse(item.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var value);
        var decimals = DecimalsOf(item.Value);
        var step = Math.Pow(Ten, -decimals);
        var number = new NumberBox { Minimum = double.MinValue, Maximum = double.MaxValue, Decimals = decimals, Step = step, Value = value, IsEnabled = !item.IsReadOnly };
        grid.EditorWatches.Add(number.ValueChanged.SubscribeSafe(changed => grid.Report(new(item.Name, changed.ToString(CultureInfo.InvariantCulture)))));
        return number;
    }

    /// <summary>Makes a switch for a toggle property.</summary>
    /// <param name="grid">The property grid.</param>
    /// <param name="item">The property.</param>
    /// <returns>The editor.</returns>
    private static Switch ToggleEditor(PropertyGrid grid, PropertyItem item)
    {
        var toggle = new Switch { IsOn = string.Equals(item.Value, On, StringComparison.OrdinalIgnoreCase), IsEnabled = !item.IsReadOnly };
        grid.EditorWatches.Add(toggle.IsOnChanged.SubscribeSafe(on => grid.Report(new(item.Name, on ? On : Off))));
        return toggle;
    }

    /// <summary>Makes a combo box for a choice property, with its value chosen.</summary>
    /// <param name="grid">The property grid.</param>
    /// <param name="item">The property.</param>
    /// <returns>The editor.</returns>
    private static ComboBox ChoiceEditor(PropertyGrid grid, PropertyItem item)
    {
        var choices = item.Choices ?? [];
        var chosen = -1;
        for (var i = 0; i < choices.Count && chosen < 0; i++)
        {
            chosen = string.Equals(choices[i], item.Value, StringComparison.Ordinal) ? i : -1;
        }

        var combo = new ComboBox { Items = choices, SelectedIndex = chosen, IsEnabled = !item.IsReadOnly };
        grid.EditorWatches.Add(combo.SelectedIndexChanged.SubscribeSafe(index => grid.Report(new(item.Name, choices[index]))));
        return combo;
    }
}
