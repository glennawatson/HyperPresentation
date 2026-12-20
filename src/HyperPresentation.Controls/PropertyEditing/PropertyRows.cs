// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives.Disposables;

namespace HyperPresentation.Controls.PropertyEditing;

/// <summary>Makes a <see cref="PropertyGrid"/>'s child: one grid of names and editors, so every editor lines up, with a heading row for each category.</summary>
public static class PropertyRows
{
    /// <summary>The columns of the grid: the name of a property and its editor.</summary>
    private const int GridColumns = 2;

    /// <summary>Makes the grid's children again from its properties, in the order their categories first appear.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="edited">Told of each property the user edits.</param>
    /// <param name="links">Takes what keeps the editors and the properties in step.</param>
    public static void Build(PropertyGrid grid, IObserver<IPropertyItem> edited, MultipleDisposable links)
    {
        ArgumentNullException.ThrowIfNull(grid);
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
            if (!done.Add(category))
            {
                continue;
            }

            if (category.Length > 0)
            {
                rows.Add(new Label { Text = category, Kind = Painting.LabelKind.Heading });
                rows.Add(new Spacer());
            }

            AddCategory(grid, rows, category, edited, links);
        }

        grid.Add(rows);
    }

    /// <summary>Adds a row for each property of a category.</summary>
    /// <param name="grid">The property grid.</param>
    /// <param name="rows">The grid of names and editors.</param>
    /// <param name="category">The category.</param>
    /// <param name="edited">Told of each property the user edits.</param>
    /// <param name="links">Takes what keeps the editors and the properties in step.</param>
    private static void AddCategory(PropertyGrid grid, Grid rows, string category, IObserver<IPropertyItem> edited, MultipleDisposable links)
    {
        var properties = grid.Properties;
        for (var i = 0; i < properties.Count; i++)
        {
            var property = properties[i];
            if (!string.Equals(property.Category ?? string.Empty, category, StringComparison.Ordinal))
            {
                continue;
            }

            var editor = property.CreateEditor(grid.Editors, edited, links);
            editor.ToolTip = editor.ToolTip.Length == 0 ? property.Description : editor.ToolTip;
            rows.Add(new Label { Text = property.DisplayName, ToolTip = property.Description });
            rows.Add(editor);
        }
    }
}
