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
            .ForAttributeWithMetadataName(PatternProperties.Attribute, static (node, _) => node is PropertyDeclarationSyntax, Model)
            .Where(static model => model is not null)
            .Select(static (model, _) => model!)
            .WithTrackingName("Patterns");

        context.RegisterSourceOutput(
            models,
            static (output, model) => output.AddSource(HintName(model), SourceText.From(PatternWriter.Write(model, output.CancellationToken), Encoding.UTF8)));
    }

    /// <summary>Reads what the generator needs of a marked property.</summary>
    /// <param name="target">The property.</param>
    /// <param name="token">Cancels the read.</param>
    /// <returns>The model, or <see langword="null"/> for a property that asks for nothing.</returns>
    internal static PatternModel? Model(GeneratorAttributeSyntaxContext target, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (PatternProperties.Pattern(target.TargetSymbol) is not { } pattern)
        {
            return null;
        }

        var declaration = (PropertyDeclarationSyntax)target.TargetNode;
        var types = new Stack<string>();
        for (var parent = declaration.Parent; parent is TypeDeclarationSyntax type; parent = parent.Parent)
        {
            var kind = type is RecordDeclarationSyntax record ? $"record {record.ClassOrStructKeyword.Text}".TrimEnd() : type.Keyword.Text;
            types.Push($"partial {kind} {type.Identifier.Text}{type.TypeParameterList}");
        }

        var space = target.TargetSymbol.ContainingNamespace;
        return new(
            space.IsGlobalNamespace ? string.Empty : space.ToDisplayString(),
            string.Join("\n", types),
            declaration.Modifiers.ToString(),
            declaration.Identifier.Text,
            pattern);
    }

    /// <summary>Names the generated file after the property's full name.</summary>
    /// <param name="model">The property.</param>
    /// <returns>The file name.</returns>
    private static string HintName(PatternModel model)
    {
        var name = new StringBuilder($"{model.Namespace}.{model.Types}.{model.Name}");
        for (var i = 0; i < name.Length; i++)
        {
            name[i] = char.IsLetterOrDigit(name[i]) || name[i] == '.' ? name[i] : '_';
        }

        return $"{name}{PatternProperties.FileSuffix}";
    }
}
