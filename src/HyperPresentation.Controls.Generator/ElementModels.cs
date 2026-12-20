// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace HyperPresentation.Controls.Generator;

/// <summary>Reads what an element is generated from.</summary>
internal static class ElementModels
{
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
        return new(
            space.IsGlobalNamespace ? string.Empty : space.ToDisplayString(),
            symbol.Name,
            GeneratedShapes.ElementShapeOf(code),
            GeneratedShapes.OrientationOf(code),
            Uses(declaration, ObservablePropertyReader.Any(symbol)),
            ObservableWriter.Members(symbol));
    }

    /// <summary>Finds what a class's own code declares and calls.</summary>
    /// <param name="declaration">The class.</param>
    /// <param name="observes">Whether it declares observables for the build to write.</param>
    /// <returns>What it uses.</returns>
    internal static ElementUses Uses(ClassDeclarationSyntax declaration, bool observes)
    {
        var release = false;
        foreach (var member in declaration.Members)
        {
            release |= member is MethodDeclarationSyntax { Identifier.Text: "Release" };
        }

        var paint = false;
        var layout = false;
        var value = false;
        foreach (var node in declaration.DescendantNodes())
        {
            if (node is not InvocationExpressionSyntax { Expression: IdentifierNameSyntax name })
            {
                continue;
            }

            paint |= name.Identifier.Text == "SetPaint";
            layout |= name.Identifier.Text == "SetLayout";
            value |= name.Identifier.Text == "SetValue";
        }

        return new(release, paint, layout, value, observes, declaration.Modifiers.Any(SyntaxKind.SealedKeyword));
    }

    /// <summary>Names the generated file after the class's full name, so classes of one name in two namespaces do not clash.</summary>
    /// <param name="model">The element.</param>
    /// <returns>The file name.</returns>
    internal static string HintName(ElementModel model) =>
        string.IsNullOrEmpty(model.Namespace) ? $"{model.Name}.Element.cs" : $"{model.Namespace}.{model.Name}.Element.cs";
}
