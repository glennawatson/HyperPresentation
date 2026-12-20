// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using System.Text.Json;
using HyperPresentation.Controls.Generator.Pooling;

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

    /// <summary>The layout member that holds the root element, after the class and view model.</summary>
    private const string RootKey = "root";

    /// <summary>Reads the head of one layout.</summary>
    /// <param name="file">The layout file.</param>
    /// <returns>The view, or <see langword="null"/> when the layout cannot be read or names no class.</returns>
    internal static LayoutView? Read(LayoutFile file)
    {
        var className = string.Empty;
        var viewModel = string.Empty;
        using var json = new LayoutStream(file.Text);
        try
        {
            // The reader throws on text with no JSON value, so the first read always gives a token.
            _ = json.Read();
            if (json.Token != JsonTokenType.StartObject)
            {
                return null;
            }

            // A layout names its class and view model before its root, so the stream stops there.
            while (json.NextMember() && !json.Is(RootKey))
            {
                var isClass = json.Is(ClassKey);
                var isViewModel = json.Is(ViewModelKey);
                _ = json.Read();
                var value = json.Value();
                var written = value.IsString ? value.Text : string.Empty;
                className = isClass ? written : className;
                viewModel = isViewModel ? written : viewModel;
            }
        }
        catch (JsonException)
        {
            return null;
        }

        return className.Length == 0 ? null : new LayoutView(file.Path, className, viewModel);
    }

    /// <summary>Gathers the heads read, in file order.</summary>
    /// <param name="views">The heads, with <see langword="null"/> for a layout that could not be read.</param>
    /// <returns>The catalogue.</returns>
    internal static LayoutView[] Gather(ImmutableArray<LayoutView?> views)
    {
        using var gathered = new ArrayBuilder<LayoutView>();
        foreach (var view in views)
        {
            if (view is not null)
            {
                gathered.Add(view);
            }
        }

        return gathered.ToArray();
    }

    /// <summary>Gets whether the head of a file could be read, so the catalogue lists it.</summary>
    /// <param name="catalog">The catalogue.</param>
    /// <param name="path">The file's path.</param>
    /// <returns><see langword="true"/> when it is listed.</returns>
    internal static bool Lists(LayoutView[] catalog, string path)
    {
        foreach (var view in catalog)
        {
            if (view.Path == path)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Gets whether an earlier layout in the catalogue builds the same class as a file.</summary>
    /// <param name="catalog">The catalogue.</param>
    /// <param name="path">The file's path.</param>
    /// <param name="className">The class the file builds.</param>
    /// <returns><see langword="true"/> when the file repeats an earlier layout's class.</returns>
    internal static bool Repeats(LayoutView[] catalog, string path, string className)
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
