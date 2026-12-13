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
/// The generated code uses no reflection and is trim and Native AOT safe. The generator reports nothing: <see cref="LayoutAnalyzer"/>
/// reads the same layouts and reports each problem at its place, and the generator writes no class for a layout with an error.
/// </summary>
/// <remarks>
/// Every value that moves between pipeline steps is plain and compared by value: the files, the catalogue of layout heads, and
/// each layout's frozen <see cref="ViewSpec"/>, whose arrays are compared item by item. Symbols are used only inside the step that reads one layout, so an edit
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
            .WithComparer(Pooling.ArrayComparer<LayoutView>.Instance)
            .WithTrackingName(nameof(LayoutCatalog));

        var translate = context.AnalyzerConfigOptionsProvider
            .Select(static (options, _) => TranslateReader.ProjectMethod(options))
            .WithTrackingName(nameof(TranslateReader));
        var results = files
            .Combine(catalog)
            .Combine(translate)
            .Combine(context.CompilationProvider)
            .Select(static (input, token) =>
            {
                token.ThrowIfCancellationRequested();
                var layout = input.Left.Left;
                return LayoutReader.Read(layout.Left, KnownSymbols.From(input.Right), layout.Right, input.Left.Right);
            })
            .WithTrackingName("LayoutSpecs");

        context.RegisterSourceOutput(results, static (output, spec) => Emit(in output, spec));
    }

    /// <summary>Writes a layout's class, unless the layout has an error.</summary>
    /// <param name="output">Where the source goes.</param>
    /// <param name="spec">The class to write, or <see langword="null"/>.</param>
    private static void Emit(in SourceProductionContext output, ViewSpec? spec)
    {
        if (spec is not null)
        {
            output.AddSource($"{spec.FullName}.ui.g.cs", SourceText.From(LayoutEmitter.Emit(spec), Encoding.UTF8));
        }
    }
}
