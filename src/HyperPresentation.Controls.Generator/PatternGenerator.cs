// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// Writes the body of every static partial <c>TextPattern</c> property marked <c>RegularExpression</c>: the pattern compiled
/// ahead, with every state of its table, so a program compiles nothing when it runs.
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class PatternGenerator : IIncrementalGenerator
{
    /// <inheritdoc/>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var models = context.SyntaxProvider
            .ForAttributeWithMetadataName(PatternProperties.Attribute, static (node, _) => node is PropertyDeclarationSyntax, PatternModels.Model)
            .Where(static model => model is not null)
            .Select(static (model, _) => model!)
            .WithTrackingName("Patterns");

        context.RegisterSourceOutput(
            models,
            static (output, model) => output.AddSource(PatternModels.HintName(model), SourceText.From(PatternWriter.Write(model, output.CancellationToken), Encoding.UTF8)));
    }
}
