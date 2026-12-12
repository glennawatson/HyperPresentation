// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using HyperPresentation.Controls.Generator.Json;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// Lists the views the layouts of a compilation build, read from each layout's <c>class</c> and <c>viewModel</c> alone and from the
/// text only, so the list is cached until a layout's head changes and a layout can show other layouts' views before any is
/// generated. A layout that cannot be read is left out; reading it in full reports its problems.
/// </summary>
internal static class LayoutCatalog
{
    /// <summary>The layout member that names the class.</summary>
    private const string ClassKey = "class";

    /// <summary>The layout member that names the view model.</summary>
    private const string ViewModelKey = "viewModel";

    /// <summary>Reads the head of one layout.</summary>
    /// <param name="file">The layout file.</param>
    /// <returns>The view, or <see langword="null"/> when the layout cannot be read or names no class.</returns>
    internal static LayoutView? Read(LayoutFile file)
    {
        var className = string.Empty;
        var viewModel = string.Empty;
        try
        {
            var json = JsonParser.Open(file.Text);
            if (json.PeekValue() != '{')
            {
                return null;
            }

            _ = json.StartObject();
            for (var first = true; json.NextMember(first, out var name, out _); first = false)
            {
                var value = json.ReadValue();
                var written = value.Kind == JsonKind.String ? value.Text : string.Empty;
                className = name == ClassKey ? written : className;
                viewModel = name == ViewModelKey ? written : viewModel;
            }
        }
        catch (FormatException)
        {
            return null;
        }

        return className.Length == 0 ? null : new LayoutView(file.Path, className, viewModel);
    }

    /// <summary>Gathers the heads read, in file order.</summary>
    /// <param name="views">The heads, with <see langword="null"/> for a layout that could not be read.</param>
    /// <returns>The catalogue.</returns>
    internal static EquatableArray<LayoutView> Gather(ImmutableArray<LayoutView?> views)
    {
        var list = new List<LayoutView>(views.Length);
        foreach (var view in views)
        {
            if (view is not null)
            {
                list.Add(view);
            }
        }

        return EquatableArray<LayoutView>.From(list);
    }

    /// <summary>Gets whether an earlier layout in the catalogue builds the same class as a file.</summary>
    /// <param name="catalog">The catalogue.</param>
    /// <param name="path">The file's path.</param>
    /// <param name="className">The class the file builds.</param>
    /// <returns><see langword="true"/> when the file repeats an earlier layout's class.</returns>
    internal static bool Repeats(EquatableArray<LayoutView> catalog, string path, string className)
    {
        foreach (var view in catalog)
        {
            if (view.Path == path)
            {
                return false;
            }

            if (view.ClassName == className)
            {
                return true;
            }
        }

        return false;
    }
}
