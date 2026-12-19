// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Generic;
using System.Text;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace HyperPresentation.Controls.Generator;

/// <summary>Reads what the fluent methods are generated from.</summary>
internal static class FluentModels
{
    /// <summary>Adds each element's methods once.</summary>
    /// <param name="output">Where the source goes.</param>
    /// <param name="models">The files.</param>
    internal static void Add(in SourceProductionContext output, FluentModel[] models)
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
    internal static FluentModel? Model(GeneratorSyntaxContext context, CancellationToken token) =>
        FluentWriter.Write((INamedTypeSymbol)context.SemanticModel.GetDeclaredSymbol((TypeDeclarationSyntax)context.Node, token)!);

    /// <summary>Writes the methods of the controls the layouts declare, against their declarations.</summary>
    /// <param name="controls">The controls.</param>
    /// <param name="compilation">The project's compilation.</param>
    /// <param name="token">Cancels the read.</param>
    /// <returns>The files.</returns>
    internal static FluentModel[] Controls(ControlDeclaration[] controls, Compilation compilation, CancellationToken token)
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
