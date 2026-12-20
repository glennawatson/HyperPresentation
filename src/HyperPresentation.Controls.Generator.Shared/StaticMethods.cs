// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator;

/// <summary>Finds an app's public static method from the name a layout writes for it, such as <c>MyApp.Shell.OpenLink</c>.</summary>
internal static class StaticMethods
{
    /// <summary>Finds a public, static, non-generic method with one parameter that a value of a type can be passed to.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="name">The type's full name and the method's name, joined by a dot.</param>
    /// <param name="input">The type of the value passed.</param>
    /// <returns>The method, or <see langword="null"/> when there is none.</returns>
    internal static IMethodSymbol? Find(LayoutContext context, string name, ITypeSymbol input)
    {
        var dot = name.LastIndexOf('.');
        if (dot <= 0 || context.Symbols.Compilation.GetTypeByMetadataName(name.Remove(dot)) is not { } type)
        {
            return null;
        }

        foreach (var member in type.GetMembers(name.Remove(0, dot + 1)))
        {
            if (member is IMethodSymbol { IsStatic: true, DeclaredAccessibility: Accessibility.Public } found
                && InstanceMethods.TakesByValue(found)
                && context.Symbols.Converts(input, found.Parameters[0].Type))
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>Gets the C# that names a method, qualified so no using of the generated file can change what it means.</summary>
    /// <param name="method">The method.</param>
    /// <returns>The name.</returns>
    internal static string Qualified(IMethodSymbol method) => $"{Names.Type(method.ContainingType)}.{method.Name}";
}
