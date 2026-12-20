// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using HyperPresentation.App.Description;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator;

/// <summary>Finds and opens layout files.</summary>
internal static class LayoutSources
{
    /// <summary>The ending of a layout file's name.</summary>
    private const string LayoutSuffix = ".ui.json";

    /// <summary>Gets whether a file is a layout: every <c>*.ui.json</c> but the app's description.</summary>
    /// <param name="path">The file.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    internal static bool IsLayout(string path) =>
        path.EndsWith(LayoutSuffix, StringComparison.OrdinalIgnoreCase) && !AppDescriptionReader.IsDescriptionFile(path);

    /// <summary>Reads a file the compiler was given; one with no text is empty.</summary>
    /// <param name="text">The file.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>Its path and text.</returns>
    internal static LayoutFile ReadFile(AdditionalText text, System.Threading.CancellationToken cancellationToken) =>
        new(text.Path, text.GetText(cancellationToken)?.ToString() ?? string.Empty);
}
