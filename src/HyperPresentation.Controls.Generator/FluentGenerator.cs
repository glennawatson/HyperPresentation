// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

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
            .CreateSyntaxProvider(static (node, _) => node is TypeDeclarationSyntax { BaseList: not null }, FluentModels.Model)
            .Where(static model => model is not null)
            .Select(static (model, _) => model!)
            .Collect()
            .WithTrackingName("Fluent");
        context.RegisterSourceOutput(declared, static (output, models) => FluentModels.Add(in output, models.ToArray()));

        var controls = context.AdditionalTextsProvider
            .Where(static text => LayoutSources.IsLayout(text.Path))
            .Select(static (text, token) => ControlReader.Read(new(text.Path, text.GetText(token)?.ToString() ?? string.Empty), null))
            .Where(static control => control is not null)
            .Select(static (control, _) => control!)
            .Collect()
            .Select(static (found, _) => found.ToArray())
            .WithComparer(Pooling.ArrayComparer<ControlDeclaration>.Instance)
            .Combine(context.CompilationProvider)
            .Select(static (input, token) => FluentModels.Controls(input.Left, input.Right, token))
            .WithComparer(Pooling.ArrayComparer<FluentModel>.Instance)
            .WithTrackingName("FluentControls");
        context.RegisterSourceOutput(controls, static (output, models) => FluentModels.Add(in output, models));
    }
}
