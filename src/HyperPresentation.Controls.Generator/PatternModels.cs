// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using System.Threading;
using HyperPresentation.Controls.Generator.CodeGeneration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace HyperPresentation.Controls.Generator;

/// <summary>Reads what a pattern is generated from.</summary>
internal static class PatternModels
{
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
        return new(
            ((TypeDeclarationSyntax)declaration.Parent!).DescribePartial(target.TargetSymbol),
            declaration.Modifiers.ToString(),
            declaration.Identifier.Text,
            pattern);
    }

    /// <summary>Names the generated file after the property's full name.</summary>
    /// <param name="model">The property.</param>
    /// <returns>The file name.</returns>
    internal static string HintName(PatternModel model)
    {
        var name = new StringBuilder($"{model.Declaration.Namespace}.{string.Join("_", model.Declaration.TypeHeaders)}.{model.Name}");
        for (var i = 0; i < name.Length; i++)
        {
            name[i] = char.IsLetterOrDigit(name[i]) || name[i] == '.' ? name[i] : '_';
        }

        return $"{name}{PatternProperties.FileSuffix}";
    }
}
