// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Threading;
using HyperPresentation.Controls.Generator.CodeGeneration;
using HyperPresentation.Controls.Generator.Models;
using HyperPresentation.Controls.Generator.Pooling;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace HyperPresentation.Controls.Generator;

/// <summary>Finds the observables a class declares for the build to write: <c>public partial IObservable&lt;T&gt; Name { get; }</c>.</summary>
internal static class ObservablePropertyReader
{
    /// <summary>The end of the name of each file written.</summary>
    private const string HintSuffix = ".Observables.g.cs";

    /// <summary>Gets whether a class may declare one, from its syntax alone, which keeps every other class out cheaply.</summary>
    /// <param name="node">The syntax.</param>
    /// <returns><see langword="true"/> for a class with a partial property that has only a getter and no body.</returns>
    internal static bool IsCandidate(SyntaxNode node)
    {
        if (node is not ClassDeclarationSyntax declaration)
        {
            return false;
        }

        foreach (var member in declaration.Members)
        {
            if (member is PropertyDeclarationSyntax
                {
                    ExpressionBody: null,
                    AccessorList.Accessors: { Count: 1 } accessors,
                } property
                && accessors[0] is { RawKind: (int)SyntaxKind.GetAccessorDeclaration, Body: null, ExpressionBody: null }
                && property.Modifiers.Any(SyntaxKind.PartialKeyword))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Reads the observables of a class.</summary>
    /// <param name="context">The class.</param>
    /// <param name="token">Cancels the read.</param>
    /// <returns>The class, or <see langword="null"/> when it declares none, or another part of it declares the first.</returns>
    internal static ObservableClassInfo? Read(GeneratorSyntaxContext context, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var declaration = (ClassDeclarationSyntax)context.Node;
        var type = context.SemanticModel.GetDeclaredSymbol(declaration, token)!;
        using var properties = new ArrayBuilder<ObservablePropertyInfo>();
        foreach (var member in type.GetMembers())
        {
            if (!IsWritten(member))
            {
                continue;
            }

            var syntax = (PropertyDeclarationSyntax)member.DeclaringSyntaxReferences[0].GetSyntax(token);
            if (properties.Count == 0 && syntax.Parent != declaration)
            {
                return null;
            }

            var value = ((INamedTypeSymbol)((IPropertySymbol)member).Type).TypeArguments[0];
            properties.Add(new(syntax.Modifiers.ToString(), Names.Annotated(value), member.Name));
        }

        return properties.Count == 0 ? null : new(declaration.DescribePartial(type), HintName(type), properties.ToArray());
    }

    /// <summary>Gets whether a class declares any.</summary>
    /// <param name="type">The class, or <see langword="null"/> for one the project has not written.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    internal static bool Any(INamedTypeSymbol? type)
    {
        if (type is null)
        {
            return false;
        }

        foreach (var member in type.GetMembers())
        {
            if (IsWritten(member))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Gets whether a member is an observable the build writes.</summary>
    /// <param name="member">The member.</param>
    /// <returns><see langword="true"/> for an instance's partial observable with only a getter, and no other half but the one the build wrote.</returns>
    private static bool IsWritten(ISymbol member) =>
        member is IPropertySymbol { IsStatic: false, IsPartialDefinition: true, SetMethod: null } property
        && property.Type is INamedTypeSymbol { MetadataName: "IObservable`1", ContainingNamespace: { Name: nameof(System), ContainingNamespace.IsGlobalNamespace: true } }
        && (property.PartialImplementationPart is not { } half || half.Locations[0].SourceTree!.FilePath.EndsWith(HintSuffix, StringComparison.Ordinal));

    /// <summary>Names the file of a class after its full name, with the brackets of its type parameters as a file name can have them.</summary>
    /// <param name="type">The class.</param>
    /// <returns>The name.</returns>
    private static string HintName(INamedTypeSymbol type) =>
        $"{type.ToDisplayString().Replace('<', '[').Replace('>', ']').Replace(" ", string.Empty)}{HintSuffix}";
}
