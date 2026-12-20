// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator;

/// <summary>Finds a view model's own public methods that a layout names, such as the one a list runs with each row the user opens.</summary>
internal static class InstanceMethods
{
    /// <summary>Finds a public instance method of a type or its bases that takes one value the input converts to.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="type">The type that has the method.</param>
    /// <param name="name">The method's name.</param>
    /// <param name="input">The type of the value given to it.</param>
    /// <returns>The method, or <see langword="null"/> when there is none.</returns>
    internal static IMethodSymbol? Find(LayoutContext context, ITypeSymbol type, string name, ITypeSymbol input)
    {
        for (var current = type; current is not null; current = current.BaseType)
        {
            foreach (var member in current.GetMembers(name))
            {
                if (member is IMethodSymbol { IsStatic: false } found
                    && IsReachable(context, found)
                    && TakesByValue(found)
                    && context.Symbols.Converts(input, found.Parameters[0].Type))
                {
                    return found;
                }
            }
        }

        return null;
    }

    /// <summary>Gets whether a method can be called by writing its name and one value: not generic, with one parameter that is not <c>ref</c> or <c>out</c>.</summary>
    /// <param name="method">The method.</param>
    /// <returns><see langword="true"/> when it can.</returns>
    internal static bool TakesByValue(IMethodSymbol method) =>
        !method.IsGenericMethod && method.Parameters.Length == 1 && method.Parameters[0].RefKind is not (RefKind.Ref or RefKind.Out);

    /// <summary>Gets whether a method is public, or reached from the control's own class.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="method">The method.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    private static bool IsReachable(LayoutContext context, IMethodSymbol method) =>
        method.DeclaredAccessibility == Accessibility.Public
        || (context.Within is INamedTypeSymbol && context.Symbols.Compilation.IsSymbolAccessibleWithin(method, context.Within));
}
