// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Linq;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// Turns every <c>*.ui.json</c> additional file into a partial class that builds its element tree and binds it to a view model.
/// The generated code uses no reflection and is trim and Native AOT safe. The generator reports nothing: <c>LayoutAnalyzer</c>, in
/// an assembly of its own, reads the same layouts and reports each problem at its place. A layout with an error gets its class
/// declared and no more, since code that cannot be declared stops the compiler before it shows what analyzers report.
/// </summary>
/// <remarks>
/// Every value that moves between pipeline steps is plain and compared by value: the files, the catalogue of layout heads, and
/// each layout's frozen <see cref="ViewSpec"/>, whose arrays are compared item by item. Symbols are used only inside the step that reads one layout, so an edit
/// elsewhere in the project rereads layouts but writes nothing unless a layout's result changed.
/// </remarks>
[Generator(LanguageNames.CSharp)]
public sealed class LayoutGenerator : IIncrementalGenerator
{
    /// <inheritdoc/>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var files = context.AdditionalTextsProvider
            .Where(static text => LayoutSources.IsLayout(text.Path))
            .Select(LayoutSources.ReadFile)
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
        context.RegisterSourceOutput(controls.Combine(context.CompilationProvider), static (output, input) => LayoutOutput.Declare(in output, input.Left, input.Right));
        var results = files
            .Combine(catalog)
            .Combine(translate)
            .Combine(compilation)
            .Select(static (input, token) =>
            {
                token.ThrowIfCancellationRequested();
                var layout = input.Left.Left;
                return LayoutReader.Read(layout.Left, KnownSymbols.From(input.Right), layout.Right, input.Left.Right, token);
            })
            .WithTrackingName("LayoutSpecs");

        context.RegisterSourceOutput(results, static (output, result) => LayoutOutput.Emit(in output, result));
    }
}
