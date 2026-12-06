// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// Turns every <c>*.ui.json</c> additional file into a partial class that builds its element tree and binds it to a view model.
/// Layouts are checked against the compilation, so an unknown element, property or view model member is an error at its place in
/// the layout, not a failure when the app runs; the generated code uses no reflection and is trim and Native AOT safe.
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class LayoutGenerator : IIncrementalGenerator
{
    /// <summary>The ending of a layout file's name.</summary>
    internal const string LayoutSuffix = ".ui.json";

    /// <inheritdoc/>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var layouts = context.AdditionalTextsProvider
            .Where(static text => text.Path.EndsWith(LayoutSuffix, StringComparison.OrdinalIgnoreCase))
            .Select(static (text, token) => new LayoutFile(text.Path, text.GetText(token)?.ToString() ?? string.Empty))
            .WithTrackingName("Layouts")
            .Collect();

        context.RegisterSourceOutput(layouts.Combine(context.CompilationProvider), static (output, all) => Generate(in output, all.Left, all.Right));
    }

    /// <summary>Reads every layout and writes the classes of those without errors.</summary>
    /// <param name="output">Where the source and problems go.</param>
    /// <param name="files">The layout files.</param>
    /// <param name="compilation">The compilation.</param>
    private static void Generate(in SourceProductionContext output, ImmutableArray<LayoutFile> files, Compilation compilation)
    {
        if (files.IsDefaultOrEmpty)
        {
            return;
        }

        var symbols = KnownSymbols.From(compilation);
        var classes = new HashSet<string>(StringComparer.Ordinal);
        foreach (var file in files)
        {
            output.CancellationToken.ThrowIfCancellationRequested();
            var result = LayoutReader.Read(file, symbols);
            foreach (var problem in result.Problems)
            {
                output.ReportDiagnostic(problem);
            }

            if (result.Plan is not { Elements.Count: > 0 } plan)
            {
                continue;
            }

            var full = plan.Namespace.Length == 0 ? plan.ClassName : $"{plan.Namespace}.{plan.ClassName}";
            if (!classes.Add(full))
            {
                output.ReportDiagnostic(Diagnostic.Create(Diagnostics.DuplicateClass, Location.Create(file.Path, default, default), full));
                continue;
            }

            output.AddSource($"{full}.ui.g.cs", SourceText.From(LayoutEmitter.Emit(plan), Encoding.UTF8));
        }
    }
}
