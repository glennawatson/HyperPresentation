// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Text;
using HyperPresentation.App.Description;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace HyperPresentation.Controls.Generator;

/// <summary>Reads layout files and writes the classes made from them.</summary>
internal static class LayoutSources
{
    /// <summary>Gets whether a file is a layout: every <c>*.ui.json</c> but the app's description.</summary>
    /// <param name="path">The file.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    internal static bool IsLayout(string path) =>
        path.EndsWith(LayoutGenerator.LayoutSuffix, StringComparison.OrdinalIgnoreCase) && !AppDescriptionReader.IsDescriptionFile(path);

    /// <summary>Reads a file the generators are given; one with no text is empty.</summary>
    /// <param name="text">The file.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>Its path and text.</returns>
    internal static LayoutFile ReadFile(AdditionalText text, System.Threading.CancellationToken cancellationToken) =>
        new(text.Path, text.GetText(cancellationToken)?.ToString() ?? string.Empty);

    /// <summary>Writes the declaration and element members of each control the layouts declare.</summary>
    /// <param name="output">Where the source goes.</param>
    /// <param name="controls">The controls.</param>
    /// <param name="compilation">The project's compilation.</param>
    internal static void Declare(in SourceProductionContext output, ControlDeclaration[] controls, Compilation compilation)
    {
        // Without the controls library there is nothing to declare a control against, which the layouts report.
        if (compilation.GetTypeByMetadataName($"{KnownSymbols.ElementsNamespace}IElement") is null)
        {
            return;
        }

        var written = new HashSet<string>(StringComparer.Ordinal);
        foreach (var control in controls)
        {
            if (!written.Add(control.FullName))
            {
                continue;
            }

            output.AddSource(ControlWriter.HintName(control), SourceText.From(ControlWriter.Write(control, compilation), Encoding.UTF8));
            output.AddSource($"{control.FullName}.Element.cs", SourceText.From(ElementWriter.Write(ControlWriter.Element(control)), Encoding.UTF8));
        }
    }

    /// <summary>Writes a layout's class, unless the layout has an error, and reports the problems the analyzer's would hide.</summary>
    /// <param name="output">Where the source goes.</param>
    /// <param name="result">What reading the layout gave.</param>
    internal static void Emit(in SourceProductionContext output, LayoutResult result)
    {
        foreach (var problem in result.Problems)
        {
            output.ReportDiagnostic(problem);
        }

        if (result.Spec is not { } spec)
        {
            return;
        }

        output.AddSource($"{spec.FullName}.ui.g.cs", SourceText.From(LayoutEmitter.Emit(spec), Encoding.UTF8));
        if (spec.Properties.Length == 0)
        {
            return;
        }

        output.AddSource($"{spec.FullName}.Properties.g.cs", SourceText.From(PropertyItemWriter.Write(spec.Properties), Encoding.UTF8));
    }
}
