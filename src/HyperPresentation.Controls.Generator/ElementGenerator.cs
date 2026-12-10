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
/// Writes the element members of every partial class marked with <c>GeneratedElementAttribute</c>: the settings every element has,
/// kept in an <c>ElementState</c>, and the children of a panel or the rows of a row view. The members forward to the static helpers
/// <c>ElementChanges</c> and <c>Panels</c>, so a control holds its own state and shares behaviour without a base class.
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class ElementGenerator : IIncrementalGenerator
{
    /// <summary>The metadata name of the marker attribute.</summary>
    internal const string AttributeName = "HyperPresentation.Controls.Elements.GeneratedElementAttribute";

    /// <inheritdoc/>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var models = context.SyntaxProvider
            .ForAttributeWithMetadataName(AttributeName, static (node, _) => node is ClassDeclarationSyntax, Model)
            .WithTrackingName("Elements");

        context.RegisterSourceOutput(models, static (output, model) => output.AddSource(HintName(model), SourceText.From(ElementWriter.Write(model), Encoding.UTF8)));
    }

    /// <summary>Reads what the generator needs of a marked class.</summary>
    /// <param name="target">The class and its attribute.</param>
    /// <param name="token">Cancels the read.</param>
    /// <returns>The model.</returns>
    internal static ElementModel Model(GeneratorAttributeSyntaxContext target, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var symbol = target.TargetSymbol;
        var arguments = target.Attributes[0].ConstructorArguments;
        var shape = !arguments.IsEmpty && arguments[0].Value is int value ? value : 0;
        var orientation = arguments.Length > 1 && arguments[1].Value is int direction ? direction : 0;
        var space = symbol.ContainingNamespace;
        return new(space.IsGlobalNamespace ? string.Empty : space.ToDisplayString(), symbol.Name, shape, orientation, Uses((ClassDeclarationSyntax)target.TargetNode));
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
