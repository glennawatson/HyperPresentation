// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Generic;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator;

/// <summary>Finds the members of a view model the generated code can reach.</summary>
internal static class ViewModelMembers
{
    /// <summary>Finds a property or field of the view model by name.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="name">The name.</param>
    /// <returns>The member, or <see langword="null"/>.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    internal static ISymbol? Value(LayoutContext context, string name) => ValueOf(context, context.Model, name);

    /// <summary>Gets the type of a property or field.</summary>
    /// <param name="member">The member.</param>
    /// <returns>The type.</returns>
    internal static ITypeSymbol TypeOf(ISymbol member) => member is IPropertySymbol property ? property.Type : ((IFieldSymbol)member).Type;

    /// <summary>Gets whether the generated code can assign a property or field.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="member">The member.</param>
    /// <returns><see langword="true"/> when it can.</returns>
    internal static bool IsWritable(LayoutContext context, ISymbol member)
    {
        // A static member is read once, so nothing writes it back.
        if (member.IsStatic)
        {
            return false;
        }

        // A value member that is no property is a field, and an instance field is never a constant.
        return member is IPropertySymbol property
            ? property.SetMethod is { IsInitOnly: false } setter && context.Symbols.Compilation.IsSymbolAccessibleWithin(setter, context.Within)
            : !((IFieldSymbol)member).IsReadOnly;
    }

    /// <summary>
    /// Gets whether a property or field keeps the value it was made with, as a record's properties do, so nothing is missed by reading
    /// it once. Only a text or a value type counts, as what another object holds can still change.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <returns><see langword="true"/> when it cannot change.</returns>
    internal static bool IsFixed(ISymbol member)
    {
        if (TypeOf(member) is not { } type || !(type.IsValueType || type.SpecialType == SpecialType.System_String))
        {
            return false;
        }

        return member switch
        {
            IFieldSymbol field => field.IsReadOnly || field.IsConst,
            IPropertySymbol { SetMethod: { } setter } => setter.IsInitOnly,
            _ => HasOwnField((IPropertySymbol)member),
        };
    }

    /// <summary>Finds a property or field of any type by name, its bases' and interfaces' included.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="type">The type.</param>
    /// <param name="name">The name.</param>
    /// <returns>The member, or <see langword="null"/>.</returns>
    internal static ISymbol? ValueOf(LayoutContext context, ITypeSymbol type, string name)
    {
        foreach (var symbol in Named(context, type, name))
        {
            if (symbol is IPropertySymbol { IsIndexer: false } or IFieldSymbol)
            {
                return symbol;
            }
        }

        return null;
    }

    /// <summary>Finds a static property or field of the view model or one of its bases by name, which a path reads once.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="name">The name.</param>
    /// <returns>The member, or <see langword="null"/>.</returns>
    internal static ISymbol? StaticValue(LayoutContext context, string name)
    {
        var compilation = context.Symbols.Compilation;
        for (ITypeSymbol? at = context.Model; at is not null; at = at.BaseType)
        {
            foreach (var symbol in at.GetMembers(name))
            {
                if (symbol.IsStatic && symbol is IPropertySymbol or IFieldSymbol && compilation.IsSymbolAccessibleWithin(symbol, context.Within))
                {
                    return symbol;
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Writes the C# that reads a member of an object. A member found on an interface goes through a cast to it, because a class that
    /// implements it explicitly does not have it by name.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <param name="source">The C# that names the object.</param>
    /// <returns>The C#.</returns>
    internal static string Access(ISymbol member, string source) =>
        member.ContainingType.TypeKind == TypeKind.Interface ? $"(({Names.Type(member.ContainingType)}){source}).{member.Name}" : $"{source}.{member.Name}";

    /// <summary>Gets the instance members of the view model with a name that the generated code can reach, its bases' and interfaces' included.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="name">The name.</param>
    /// <returns>The members, nearest first.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    internal static IEnumerable<ISymbol> Named(LayoutContext context, string name) => Named(context, context.Model, name);

    /// <summary>Gets the instance members of a type with a name that the generated code can reach, its bases' and interfaces' included.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="model">The type.</param>
    /// <param name="name">The name.</param>
    /// <returns>The members, nearest first.</returns>
    internal static IEnumerable<ISymbol> Named(LayoutContext context, ITypeSymbol model, string name)
    {
        for (ITypeSymbol? at = model; at is not null; at = at.BaseType)
        {
            foreach (var symbol in Reachable(context, at, name))
            {
                yield return symbol;
            }
        }

        foreach (var face in model.AllInterfaces)
        {
            foreach (var symbol in Reachable(context, face, name))
            {
                yield return symbol;
            }
        }
    }

    /// <summary>Gets whether a property without a setter gives a field of its own rather than working its value out.</summary>
    /// <param name="property">The property.</param>
    /// <returns><see langword="true"/> when it has a field; a property of a built assembly does not say, so it has none.</returns>
    private static bool HasOwnField(IPropertySymbol property)
    {
        foreach (var symbol in property.ContainingType.GetMembers())
        {
            if (symbol is IFieldSymbol field && SymbolEqualityComparer.Default.Equals(field.AssociatedSymbol, property))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Gets the reachable instance members of one type with a name.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="type">The type.</param>
    /// <param name="name">The name.</param>
    /// <returns>The members.</returns>
    private static IEnumerable<ISymbol> Reachable(LayoutContext context, ITypeSymbol type, string name)
    {
        foreach (var symbol in type.GetMembers(name))
        {
            if (!symbol.IsStatic && context.Symbols.Compilation.IsSymbolAccessibleWithin(symbol, context.Within))
            {
                yield return symbol;
            }
        }
    }
}
