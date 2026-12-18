// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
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
            .CreateSyntaxProvider(static (node, _) => node is ClassDeclarationSyntax { BaseList: not null }, Model)
            .Where(static model => model is not null)
            .Select(static (model, _) => model!)
            .WithTrackingName("Elements");

        context.RegisterSourceOutput(models, static (output, model) => output.AddSource(HintName(model), SourceText.From(ElementWriter.Write(model), Encoding.UTF8)));
    }

    /// <summary>Reads what the generator needs of a class that lists <c>IGenerated</c>.</summary>
    /// <param name="target">The class.</param>
    /// <param name="token">Cancels the read.</param>
    /// <returns>The model, or <see langword="null"/> for a class that declares no shape.</returns>
    internal static ElementModel? Model(GeneratorSyntaxContext target, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var declaration = (ClassDeclarationSyntax)target.Node;
        var symbol = target.SemanticModel.GetDeclaredSymbol(declaration, token)!;

        // The part of a partial class that lists IGenerated is the one that asks for members, so another part adds none.
        var code = GeneratedShapes.Declared(declaration, symbol, target.SemanticModel, token);
        if (code < 0)
        {
            return null;
        }

        var space = symbol.ContainingNamespace;
        return new(space.IsGlobalNamespace ? string.Empty : space.ToDisplayString(), symbol.Name, GeneratedShapes.ElementShapeOf(code), GeneratedShapes.OrientationOf(code), Uses(declaration));
    }

    /// <summary>Finds what a class's own code declares and calls.</summary>
    /// <param name="declaration">The class.</param>
    /// <returns>What it uses.</returns>
    internal static ElementUses Uses(ClassDeclarationSyntax declaration)
    {
        var release = false;
        foreach (var member in declaration.Members)
        {
            release |= member is MethodDeclarationSyntax { Identifier.Text: "Release" };
        }

        var paint = false;
        var layout = false;
        foreach (var node in declaration.DescendantNodes())
        {
            if (node is not InvocationExpressionSyntax { Expression: IdentifierNameSyntax name })
            {
                continue;
            }

            paint |= name.Identifier.Text == "SetPaint";
            layout |= name.Identifier.Text == "SetLayout";
        }

        return new(release, paint, layout, declaration.Modifiers.Any(SyntaxKind.SealedKeyword));
    }

    /// <summary>Names the generated file after the class's full name, so classes of one name in two namespaces do not clash.</summary>
    /// <param name="model">The element.</param>
    /// <returns>The file name.</returns>
    private static string HintName(ElementModel model) =>
        string.IsNullOrEmpty(model.Namespace) ? $"{model.Name}.Element.cs" : $"{model.Namespace}.{model.Name}.Element.cs";
}
