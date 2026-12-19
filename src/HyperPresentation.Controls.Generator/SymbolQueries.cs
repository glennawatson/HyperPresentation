// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator;

/// <summary>Asks what a symbol implements and how it is marked.</summary>
internal static class SymbolQueries
{
    /// <summary>Gets whether a type implements an interface, or is that interface.</summary>
    /// <param name="type">The type.</param>
    /// <param name="face">The interface, or <see langword="null"/> for one that is not referenced, which nothing implements.</param>
    /// <returns><see langword="true"/> when it is or implements it.</returns>
    internal static bool Implements(ITypeSymbol type, ITypeSymbol? face)
    {
        if (SymbolEqualityComparer.Default.Equals(type, face))
        {
            return true;
        }

        foreach (var implemented in type.AllInterfaces)
        {
            if (SymbolEqualityComparer.Default.Equals(implemented, face))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Gets the property of the part of a control that takes the children a layout gives it.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The property, or empty when the control names none.</returns>
    internal static string ContentPartOf(ITypeSymbol type)
    {
        foreach (var attribute in type.GetAttributes())
        {
            if (attribute.AttributeClass!.Name == "ContentElementAttribute" && attribute.ConstructorArguments.Length == 1 && attribute.ConstructorArguments[0].Value is string property)
            {
                return property;
            }
        }

        return string.Empty;
    }

    /// <summary>Gets the type argument of a generic interface a type is or implements.</summary>
    /// <param name="type">The type.</param>
    /// <param name="generic">The generic interface.</param>
    /// <returns>The argument, or <see langword="null"/>.</returns>
    internal static ITypeSymbol? ArgumentOf(ITypeSymbol type, INamedTypeSymbol? generic)
    {
        if (generic is null)
        {
            return null;
        }

        if (type is INamedTypeSymbol named && SymbolEqualityComparer.Default.Equals(named.OriginalDefinition, generic))
        {
            return named.TypeArguments[0];
        }

        foreach (var face in type.AllInterfaces)
        {
            if (SymbolEqualityComparer.Default.Equals(face.OriginalDefinition, generic))
            {
                return face.TypeArguments[0];
            }
        }

        return null;
    }
}
