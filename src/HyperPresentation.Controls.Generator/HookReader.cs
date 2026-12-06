// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// Finds the partial methods the hand-written half of a view implements to finish its tree or bindings, so the generated half
/// declares them with the same access modifier and calls them. A hook the class does not write is neither declared nor called.
/// </summary>
internal static class HookReader
{
    /// <summary>The hook called once the tree is built.</summary>
    internal const string Built = "OnBuilt";

    /// <summary>The hook called once the bindings are made.</summary>
    internal const string Bound = "OnBound";

    /// <summary>The parameters of the bound hook: the view model and the bindings.</summary>
    private const int BoundParameters = 2;

    /// <summary>Reads the hooks of the class a plan builds.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The plan.</param>
    internal static void Read(LayoutContext context, ViewPlan plan)
    {
        var name = plan.Namespace.Length == 0 ? plan.ClassName : $"{plan.Namespace}.{plan.ClassName}";
        if (context.Symbols.Compilation.GetTypeByMetadataName(name) is not { } type)
        {
            return;
        }

        plan.BuiltHook = Modifier(type, Built, 1);
        plan.BoundHook = Modifier(type, Bound, BoundParameters);
    }

    /// <summary>Gets the access modifier of a partial void method the class writes.</summary>
    /// <param name="type">The class.</param>
    /// <param name="name">The method's name.</param>
    /// <param name="parameters">The method's parameter count.</param>
    /// <returns>The modifier, such as <c>private</c>, or empty when the class does not write the method.</returns>
    private static string Modifier(INamedTypeSymbol type, string name, int parameters)
    {
        foreach (var member in type.GetMembers(name))
        {
            if (member is IMethodSymbol { ReturnsVoid: true } method && method.Parameters.Length == parameters)
            {
                return SyntaxFacts.GetText(method.DeclaredAccessibility);
            }
        }

        return string.Empty;
    }
}
