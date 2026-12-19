// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// Writes the element members of every partial class that lists <c>IGenerated</c>: the settings every element has,
/// kept in an <c>ElementState</c>, and the children of a panel or the rows of a row view. The members forward to the static helpers
/// <c>ElementChanges</c> and <c>Panels</c>, so a control holds its own state and shares behaviour without a base class.
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class ElementGenerator : IIncrementalGenerator
{
    /// <inheritdoc/>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        // Only a class that lists a base type or interface can list IGenerated, so the cheap syntax test keeps the rest out.
        var models = context.SyntaxProvider
            .CreateSyntaxProvider(static (node, _) => node is ClassDeclarationSyntax { BaseList: not null }, ElementModels.Model)
            .Where(static model => model is not null)
            .Select(static (model, _) => model!)
            .WithTrackingName("Elements");

        context.RegisterSourceOutput(models, static (output, model) => output.AddSource(ElementModels.HintName(model), SourceText.From(ElementWriter.Write(model), Encoding.UTF8)));
    }
}
