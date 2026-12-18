// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// Writes fluent extension methods for every element the project declares: each element interface, each element class and each
/// control a layout declares. The methods work on the element itself, so building in code makes nothing beyond the elements.
/// A referencing project uses the methods its libraries were built with.
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class FluentGenerator : IIncrementalGenerator
{
    /// <inheritdoc/>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        // Only a type that lists a base type or interface can be an element, so the cheap syntax test keeps the rest out.
        var declared = context.SyntaxProvider
            .CreateSyntaxProvider(static (node, _) => node is TypeDeclarationSyntax { BaseList: not null }, Model)
            .Where(static model => model is not null)
            .Select(static (model, _) => model!)
            .Collect()
            .WithTrackingName("Fluent");
        context.RegisterSourceOutput(declared, static (output, models) => Add(in output, models.ToArray()));

        var controls = context.AdditionalTextsProvider
            .Where(static text => LayoutGenerator.IsLayout(text.Path))
            .Select(static (text, token) => ControlReader.Read(new(text.Path, text.GetText(token)?.ToString() ?? string.Empty), null))
            .Where(static control => control is not null)
            .Select(static (control, _) => control!)
            .Collect()
            .Select(static (found, _) => found.ToArray())
            .WithComparer(Pooling.ArrayComparer<ControlDeclaration>.Instance)
            .Combine(context.CompilationProvider)
            .Select(static (input, token) => Controls(input.Left, input.Right, token))
            .WithComparer(Pooling.ArrayComparer<FluentModel>.Instance)
            .WithTrackingName("FluentControls");
        context.RegisterSourceOutput(controls, static (output, models) => Add(in output, models));
    }

    /// <summary>Adds each element's methods once.</summary>
    /// <param name="output">Where the source goes.</param>
    /// <param name="models">The files.</param>
    private static void Add(in SourceProductionContext output, FluentModel[] models)
    {
        var written = new HashSet<string>(System.StringComparer.Ordinal);
        foreach (var model in models)
        {
            if (written.Add(model.HintName))
            {
                output.AddSource(model.HintName, SourceText.From(model.Source, Encoding.UTF8));
            }
        }
    }

    /// <summary>Writes the methods of one declared type.</summary>
    /// <param name="context">The type's declaration.</param>
    /// <param name="token">Cancels the read.</param>
    /// <returns>The file, or <see langword="null"/> when the type is no element or has nothing to set.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private static FluentModel? Model(GeneratorSyntaxContext context, CancellationToken token) =>
        FluentWriter.Write((INamedTypeSymbol)context.SemanticModel.GetDeclaredSymbol((TypeDeclarationSyntax)context.Node, token)!);

    /// <summary>Writes the methods of the controls the layouts declare, against their declarations.</summary>
    /// <param name="controls">The controls.</param>
    /// <param name="compilation">The project's compilation.</param>
    /// <param name="token">Cancels the read.</param>
    /// <returns>The files.</returns>
    private static FluentModel[] Controls(ControlDeclaration[] controls, Compilation compilation, CancellationToken token)
    {
        var augmented = ControlCompilation.With(compilation, controls, token);
        var models = new List<FluentModel>(controls.Length);
        foreach (var control in controls)
        {
            if (FluentWriter.Write(augmented.GetTypeByMetadataName(control.FullName)!) is { } model)
            {
                models.Add(model);
            }
        }

        return [.. models];
    }
}
