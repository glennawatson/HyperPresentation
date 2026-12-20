// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// Decides from a property's type and attributes how a layout writes its value, so the generator and every tool that describes
/// layouts, such as the one that writes the layout schema, agree. Nothing here names an element or a property.
/// </summary>
internal static class LiteralShapes
{
    /// <summary>The shape name of a value only a binding can give.</summary>
    private const string BindingShape = "binding";

    /// <summary>The shape name of a value written as an object or text.</summary>
    private const string ObjectShape = "object";

    /// <summary>The mark after an item's shape name that makes it the shape of a list of them.</summary>
    private const string ListMark = "[]";

    /// <summary>The name of the static method that reads a type from text.</summary>
    private const string ParseName = "Parse";

    /// <summary>
    /// Gets whether a property or parameter holds colours. A <see cref="uint"/>, or a list of them, always holds colours written as
    /// 0xAARRGGBB; a count or an index is an <see cref="int"/>.
    /// </summary>
    /// <param name="symbol">The property or parameter.</param>
    /// <returns><see langword="true"/> when a <see cref="uint"/> in it is written as a colour.</returns>
    internal static bool IsColor(ISymbol symbol) => symbol switch
    {
        IPropertySymbol property => HoldsColors(property.Type),
        IParameterSymbol parameter => HoldsColors(parameter.Type),
        IFieldSymbol field => HoldsColors(field.Type),
        _ => false,
    };

    /// <summary>Gets the constructor a JSON object is written to: the public one of a class or struct that takes the most parameters.</summary>
    /// <param name="type">The type, not nullable.</param>
    /// <returns>The constructor, or <see langword="null"/> for a type a JSON object cannot make.</returns>
    internal static IMethodSymbol? FullConstructor(ITypeSymbol type)
    {
        if (type is not INamedTypeSymbol { SpecialType: SpecialType.None, TypeKind: TypeKind.Class or TypeKind.Struct, IsAbstract: false } named)
        {
            return null;
        }

        IMethodSymbol? fullest = null;
        foreach (var constructor in named.InstanceConstructors)
        {
            if (constructor.DeclaredAccessibility == Accessibility.Public && AllPlain(constructor) && constructor.Parameters.Length > (fullest?.Parameters.Length ?? 0))
            {
                fullest = constructor;
            }
        }

        return fullest;
    }

    /// <summary>Gets the type of a list's items: an array's, or that of a read-only or plain list interface an array fits.</summary>
    /// <param name="type">The type, not nullable.</param>
    /// <returns>The items' type, or <see langword="null"/> for a type that is not a list.</returns>
    internal static ITypeSymbol? ItemOf(ITypeSymbol type) => type switch
    {
        IArrayTypeSymbol { Rank: 1 } array => array.ElementType,
        INamedTypeSymbol
        {
            OriginalDefinition.SpecialType: SpecialType.System_Collections_Generic_IEnumerable_T
                or SpecialType.System_Collections_Generic_IList_T
                or SpecialType.System_Collections_Generic_ICollection_T
                or SpecialType.System_Collections_Generic_IReadOnlyList_T
                or SpecialType.System_Collections_Generic_IReadOnlyCollection_T,
        } list => list.TypeArguments[0],

        // An array converts to memory, so a list writes the bytes of a picture.
        INamedTypeSymbol { Arity: 1, Name: "ReadOnlyMemory" or "Memory", ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } } memory => memory.TypeArguments[0],
        _ => null,
    };

    /// <summary>
    /// Gets the properties a JSON object sets on a type that has no constructor with parameters: its public instance properties with a
    /// public setter or init accessor, when the type is a class or struct that can be made with no arguments.
    /// </summary>
    /// <param name="type">The type, not nullable.</param>
    /// <returns>The properties in declaration order, or <see langword="null"/> for a type a JSON object cannot make this way.</returns>
    internal static IPropertySymbol[]? SettableMembers(ITypeSymbol type)
    {
        if (type is not INamedTypeSymbol { SpecialType: SpecialType.None, TypeKind: TypeKind.Class or TypeKind.Struct, IsAbstract: false } named
            || named.ContainingNamespace.ToDisplayString().StartsWith("System", StringComparison.Ordinal)
            || FullConstructor(named) is not null
            || !CanMakeEmpty(named))
        {
            return null;
        }

        var members = new List<IPropertySymbol>();
        foreach (var member in named.GetMembers())
        {
            if (member is IPropertySymbol { IsStatic: false, IsIndexer: false, DeclaredAccessibility: Accessibility.Public, SetMethod.DeclaredAccessibility: Accessibility.Public } property)
            {
                members.Add(property);
            }
        }

        return members.Count == 0 ? null : members.ToArray();
    }

    /// <summary>Gets the name of the shared schema a value of a type takes, so every tool that describes layouts names a type's literals alike.</summary>
    /// <param name="type">The type.</param>
    /// <param name="color">Whether the property holding it is marked as a colour.</param>
    /// <returns>
    /// A scalar's name (text, flag, number, integer, color, date or time); <c>object</c> for a type written as an object or text; a list's
    /// items' name followed by <c>[]</c>; or <c>binding</c> for a type only a binding can give.
    /// </returns>
    internal static string ShapeOf(ITypeSymbol type, bool color)
    {
        var plain = type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable ? nullable.TypeArguments[0] : type;
        return ScalarShape(plain, color) ?? Composite(plain, color);
    }

    /// <summary>Gets the member that makes a type from one string: a public static <c>Parse</c> method or a public constructor that takes one string.</summary>
    /// <param name="type">The type.</param>
    /// <returns>Its <c>Parse</c> method or constructor, or <see langword="null"/>.</returns>
    internal static IMethodSymbol? TextReader(INamedTypeSymbol type) =>
        type is { SpecialType: SpecialType.None, TypeKind: TypeKind.Class or TypeKind.Struct } ? ParseMethod(type) ?? TextConstructor(type) : null;

    /// <summary>Gets the name of the shared schema of a list, or of a type written as an object or text.</summary>
    /// <param name="type">The type, not nullable.</param>
    /// <param name="color">Whether the property holding it is marked as a colour.</param>
    /// <returns>The name.</returns>
    private static string Composite(ITypeSymbol type, bool color) => ItemOf(type) is { } item ? ListShape(item, color) : ObjectOrBinding(type);

    /// <summary>Gets the name of the shared schema of a list by its items.</summary>
    /// <param name="item">The items' type.</param>
    /// <param name="color">Whether the property holding the list is marked as a colour.</param>
    /// <returns>The items' name followed by the list mark, or the binding name when the items need a binding.</returns>
    private static string ListShape(ITypeSymbol item, bool color)
    {
        var inner = ShapeOf(item, color);
        return inner == BindingShape ? BindingShape : inner + ListMark;
    }

    /// <summary>Gets the name of the shared schema of a type written as an object or text, or the binding name for any other type.</summary>
    /// <param name="type">The type, not nullable.</param>
    /// <returns>The name.</returns>
    private static string ObjectOrBinding(ITypeSymbol type) =>
        FullConstructor(type) is not null || SettableMembers(type) is not null || (type is INamedTypeSymbol named && TextReader(named) is not null) ? ObjectShape : BindingShape;

    /// <summary>Gets the name of the shared schema of a scalar, an enum, a date or a time.</summary>
    /// <param name="type">The type, not nullable.</param>
    /// <param name="color">Whether it is marked as a colour.</param>
    /// <returns>The name, or <see langword="null"/> for a type that is none of these.</returns>
    private static string? ScalarShape(ITypeSymbol type, bool color) => type.TypeKind == TypeKind.Enum ? "text" : type.SpecialType switch
    {
        SpecialType.System_String => "text",
        SpecialType.System_Boolean => "flag",
        SpecialType.System_Double or SpecialType.System_Single or SpecialType.System_Decimal => "number",
        SpecialType.System_UInt32 when color => "color",
        SpecialType.System_Byte or SpecialType.System_Int32 or SpecialType.System_Int64 or SpecialType.System_UInt32 => "integer",
        _ => DateOrTimeShape(type),
    };

    /// <summary>Gets the name of the shared schema of a date or a time.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The name, or <see langword="null"/> for any other type.</returns>
    private static string? DateOrTimeShape(ITypeSymbol type) => type.ToDisplayString() switch
    {
        "System.DateOnly" => "date",
        "System.TimeOnly" => "time",
        _ => null,
    };

    /// <summary>Gets whether a type can be made with no arguments: a struct, or a class with a public constructor that takes none.</summary>
    /// <param name="type">The type.</param>
    /// <returns><see langword="true"/> when it can.</returns>
    private static bool CanMakeEmpty(INamedTypeSymbol type)
    {
        if (type.TypeKind == TypeKind.Struct)
        {
            return true;
        }

        foreach (var constructor in type.InstanceConstructors)
        {
            if (constructor.DeclaredAccessibility == Accessibility.Public && constructor.Parameters.IsEmpty)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Gets the public static <c>Parse</c> method of a type that takes one string and gives the type.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The method, or <see langword="null"/>.</returns>
    private static IMethodSymbol? ParseMethod(INamedTypeSymbol type)
    {
        foreach (var member in type.GetMembers(ParseName))
        {
            if (member is IMethodSymbol { IsStatic: true, DeclaredAccessibility: Accessibility.Public } parse
                && TakesOneString(parse)
                && SymbolEqualityComparer.Default.Equals(parse.ReturnType, type))
            {
                return parse;
            }
        }

        return null;
    }

    /// <summary>Gets the public constructor of a type that takes one string.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The constructor, or <see langword="null"/>.</returns>
    private static IMethodSymbol? TextConstructor(INamedTypeSymbol type)
    {
        foreach (var constructor in type.InstanceConstructors)
        {
            if (constructor.DeclaredAccessibility == Accessibility.Public && TakesOneString(constructor) && !type.IsAbstract)
            {
                return constructor;
            }
        }

        return null;
    }

    /// <summary>Gets whether a method takes one string, by value.</summary>
    /// <param name="method">The method.</param>
    /// <returns><see langword="true"/> when its only parameter is a string.</returns>
    private static bool TakesOneString(IMethodSymbol method) =>
        method.Parameters.Length == 1 && method.Parameters[0] is { Type.SpecialType: SpecialType.System_String, RefKind: RefKind.None };

    /// <summary>Gets whether every parameter of a constructor is passed by value.</summary>
    /// <param name="constructor">The constructor.</param>
    /// <returns><see langword="true"/> when none is <c>ref</c>, <c>out</c> or <c>in</c>.</returns>
    private static bool AllPlain(IMethodSymbol constructor)
    {
        foreach (var parameter in constructor.Parameters)
        {
            if (parameter.RefKind != RefKind.None)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Gets whether a type is a <see cref="uint"/>, or a list of them, that a layout writes as colours.</summary>
    /// <param name="type">The type.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    private static bool HoldsColors(ITypeSymbol type)
    {
        var plain = type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable ? nullable.TypeArguments[0] : type;
        return plain.SpecialType == SpecialType.System_UInt32 || ItemOf(plain) is { SpecialType: SpecialType.System_UInt32 };
    }
}
