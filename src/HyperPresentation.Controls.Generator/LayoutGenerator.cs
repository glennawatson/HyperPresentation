// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using HyperPresentation.App.Description;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// Turns every <c>*.ui.json</c> additional file into a partial class that builds its element tree and binds it to a view model.
/// The generated code uses no reflection and is trim and Native AOT safe. <see cref="LayoutAnalyzer"/> reads the same layouts and
/// reports each problem at its place, and the generator writes no class for a layout with an error. Where the missing class would
/// make other code fail to compile, which hides what analyzers report, the generator reports the layout's problems too.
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
            .Where(static text => IsLayout(text.Path))
            .Select(ReadFile)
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
        var controls = files
            .Select(static (file, _) => ControlReader.Read(file, null))
            .Where(static control => control is not null)
            .Select(static (control, _) => control!)
            .Collect()
            .Select(static (declared, _) => declared.ToArray())
            .WithComparer(Pooling.ArrayComparer<ControlDeclaration>.Instance)
            .WithTrackingName("Controls");
        var compilation = context.CompilationProvider
            .Combine(controls)
            .Select(static (input, token) => ControlCompilation.With(input.Left, input.Right, token));
        context.RegisterSourceOutput(controls.Combine(context.CompilationProvider), static (output, input) => Declare(in output, input.Left, input.Right));
        var results = files
            .Combine(catalog)
            .Combine(translate)
            .Combine(compilation)
            .Select(static (input, token) =>
            {
                token.ThrowIfCancellationRequested();
                var layout = input.Left.Left;
                return HiddenProblems.Read(layout.Left, KnownSymbols.From(input.Right), layout.Right, input.Left.Right, token);
            })
            .WithTrackingName("LayoutSpecs");

        context.RegisterSourceOutput(results, static (output, result) => Emit(in output, result));
    }

    /// <summary>Gets whether a file is a layout: every <c>*.ui.json</c> but the app's description.</summary>
    /// <param name="path">The file.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    internal static bool IsLayout(string path) =>
        path.EndsWith(LayoutSuffix, StringComparison.OrdinalIgnoreCase) && !AppDescriptionReader.IsDescriptionFile(path);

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
    private static void Declare(in SourceProductionContext output, ControlDeclaration[] controls, Compilation compilation)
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
    private static void Emit(in SourceProductionContext output, LayoutResult result)
    {
        foreach (var problem in result.Problems)
        {
            output.ReportDiagnostic(problem);
        }

        if (result.Spec is { } spec)
        {
            output.AddSource($"{spec.FullName}.ui.g.cs", SourceText.From(LayoutEmitter.Emit(spec), Encoding.UTF8));
        }
    }
}
