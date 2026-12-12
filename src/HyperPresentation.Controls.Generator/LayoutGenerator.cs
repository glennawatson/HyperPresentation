// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// Turns every <c>*.ui.json</c> additional file into a partial class that builds its element tree and binds it to a view model.
/// Layouts are checked against the compilation, so an unknown element, property or view model member is an error at its place in
/// the layout, not a failure when the app runs; the generated code uses no reflection and is trim and Native AOT safe.
/// </summary>
/// <remarks>
/// Every value that moves between pipeline steps is plain and compared by value: the files, the catalogue of layout heads, and
/// each layout's frozen <see cref="LayoutResult"/>. Symbols are used only inside the step that reads one layout, so an edit
/// elsewhere in the project rereads layouts but writes nothing unless a layout's result changed.
/// </remarks>
[Generator(LanguageNames.CSharp)]
public sealed class LayoutGenerator : IIncrementalGenerator
{
    /// <summary>The ending of a layout file's name.</summary>
    internal const string LayoutSuffix = ".ui.json";

    /// <inheritdoc/>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var files = context.AdditionalTextsProvider
            .Where(static text => text.Path.EndsWith(LayoutSuffix, StringComparison.OrdinalIgnoreCase))
            .Select(static (text, token) => new LayoutFile(text.Path, text.GetText(token)?.ToString() ?? string.Empty))
            .WithTrackingName("Layouts");

        var catalog = files
            .Select(static (file, _) => LayoutCatalog.Read(file))
            .Collect()
            .Select(static (views, _) => LayoutCatalog.Gather(views))
            .WithTrackingName(nameof(LayoutCatalog));

        var results = files
            .Combine(catalog)
            .Combine(context.CompilationProvider)
            .Select(static (input, token) =>
            {
                token.ThrowIfCancellationRequested();
                return LayoutReader.Read(input.Left.Left, KnownSymbols.From(input.Right), input.Left.Right);
            })
            .WithTrackingName("LayoutResults");

        context.RegisterSourceOutput(results, static (output, result) => Emit(in output, result));
    }

    /// <summary>Reports a layout's problems and writes its class when it has one.</summary>
    /// <param name="output">Where the source and problems go.</param>
    /// <param name="result">The layout's result.</param>
    private static void Emit(in SourceProductionContext output, LayoutResult result)
    {
        foreach (var problem in result.Problems)
        {
            output.ReportDiagnostic(problem.ToDiagnostic());
        }

        if (result.Spec is { } spec)
        {
            output.AddSource($"{spec.FullName}.ui.g.cs", SourceText.From(LayoutEmitter.Emit(spec), Encoding.UTF8));
        }
    }
}
