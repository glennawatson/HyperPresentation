// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Generator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace HyperPresentation.Controls.Analyzers;

/// <summary>Checks the properties a view binds.</summary>
internal static class BindChecks
{
    /// <summary>The name of the generated method.</summary>
    private const string BindName = "Bind";

    /// <summary>Checks one call.</summary>
    /// <param name="context">The call.</param>
    /// <param name="view">The interface of views that bind a view model.</param>
    internal static void Check(in SyntaxNodeAnalysisContext context, INamedTypeSymbol view)
    {
        var call = (InvocationExpressionSyntax)context.Node;

        // A conditional call, such as view?.Bind(model), is dropped when the whole conditional access is.
        var whole = call.Parent is ConditionalAccessExpressionSyntax conditional && conditional.WhenNotNull == call ? conditional.Parent : call.Parent;
        if (whole is not ExpressionStatementSyntax || NameOf(call.Expression) != BindName)
        {
            return;
        }

        if (context.SemanticModel.GetSymbolInfo(call, context.CancellationToken).Symbol is not IMethodSymbol { Name: BindName } method
            || !IsView(method.ContainingType, view))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(Diagnostics.BindDiscarded, call.GetLocation(), method.ContainingType.Name));
    }

    /// <summary>Gets the name a call's target ends in.</summary>
    /// <param name="expression">The target.</param>
    /// <returns>The name, or empty.</returns>
    internal static string NameOf(ExpressionSyntax expression) => expression switch
    {
        MemberAccessExpressionSyntax access => access.Name.Identifier.ValueText,
        MemberBindingExpressionSyntax binding => binding.Name.Identifier.ValueText,
        IdentifierNameSyntax identifier => identifier.Identifier.ValueText,
        _ => string.Empty,
    };

    /// <summary>Gets whether a type is a view that binds a view model: it implements <c>IView&lt;T&gt;</c>.</summary>
    /// <param name="type">The type.</param>
    /// <param name="view">The open generic view interface.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    private static bool IsView(INamedTypeSymbol type, INamedTypeSymbol view)
    {
        foreach (var face in type.AllInterfaces)
        {
            if (SymbolEqualityComparer.Default.Equals(face.OriginalDefinition, view))
            {
                return true;
            }
        }

        return false;
    }
}
