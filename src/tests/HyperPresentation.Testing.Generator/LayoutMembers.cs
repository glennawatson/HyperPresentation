// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using HyperPresentation.Controls.Generator.Pooling;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Testing.Generator;

/// <summary>
/// Describes the members of an element a layout can set, bind or wire: each public settable property, and each observable a layout
/// wires as a signal, with what it takes and where its documentation is.
/// </summary>
internal static class LayoutMembers
{
    /// <summary>The name of the read-only list's single type argument, as the shapes compare it.</summary>
    private const string TreeNode = "TreeNode";

    /// <summary>Writes the members of an element type as an array of layout members.</summary>
    /// <param name="type">The element type.</param>
    /// <returns>The C# array expression.</returns>
    internal static string Write(INamedTypeSymbol type)
    {
        var members = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var property in Properties(type))
        {
            var settable = property.SetMethod is { DeclaredAccessibility: Accessibility.Public };
            var signal = Signal(property.Type);
            if (property.Name is "Name" or "ContextMenu" || (!settable && signal is null))
            {
                continue;
            }

            var json = $"{char.ToLowerInvariant(property.Name[0])}{property.Name.Substring(1)}";
            members[json] = Member(json, property, signal);
        }

        using var array = new PooledStringBuilder(PooledStringBuilder.SourceCapacity);
        _ = array.Append("new ").Append(TestingNames.LayoutMember).Append("[]\n            {\n");
        foreach (var member in members.Values)
        {
            _ = array.Append("                ").Append(member).Append(",\n");
        }

        return array.Append("            }").ToStringAndReturn();
    }

    /// <summary>Gets the public instance properties of a type and the types it derives from, a derived one hiding a base one of its name.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The properties.</returns>
    internal static IPropertySymbol[] Properties(INamedTypeSymbol type)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        using var properties = new ArrayBuilder<IPropertySymbol>();
        for (var current = type; current is not null && current.SpecialType != SpecialType.System_Object; current = current.BaseType)
        {
            foreach (var member in current.GetMembers())
            {
                if (member is IPropertySymbol { IsStatic: false, IsIndexer: false, DeclaredAccessibility: Accessibility.Public } property && seen.Add(property.Name))
                {
                    properties.Add(property);
                }
            }
        }

        return properties.ToArray();
    }

    /// <summary>Writes one layout member.</summary>
    /// <param name="json">The member's JSON name.</param>
    /// <param name="property">The property.</param>
    /// <param name="signal">The name of the value a signal carries, or <see langword="null"/>.</param>
    /// <returns>The C# construction.</returns>
    private static string Member(string json, IPropertySymbol property, string? signal)
    {
        var plain = property.Type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable ? nullable.TypeArguments[0] : property.Type;
        return $"new {TestingNames.LayoutMember}({Symbols.Literal(json)}, {Texts(DocumentationIds(property))}, {(signal is null ? "null" : Symbols.Literal(signal))}, "
            + $"{Texts(Symbols.EnumNamesByValue(plain))},{Symbols.Literal(Shape(plain))}, {Symbols.Literal(NameOf(plain))})";
    }

    /// <summary>Gets the documentation ids to look a property's summary up under: its own, then those of the interfaces that declare it.</summary>
    /// <param name="property">The property.</param>
    /// <returns>The ids.</returns>
    private static string[] DocumentationIds(IPropertySymbol property)
    {
        using var ids = new ArrayBuilder<string>();
        ids.Add(property.GetDocumentationCommentId() ?? string.Empty);
        foreach (var face in property.ContainingType.AllInterfaces)
        {
            foreach (var member in face.GetMembers(property.Name))
            {
                if (member is not IPropertySymbol declared || declared.GetDocumentationCommentId() is not { } id)
                {
                    continue;
                }

                ids.Add(id);
            }
        }

        return ids.ToArray();
    }

    /// <summary>Gets the name of the value an observable carries.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The name, or <see langword="null"/> when the type is not an observable.</returns>
    private static string? Signal(ITypeSymbol type) =>
        type is INamedTypeSymbol { Arity: 1 } named && Symbols.IsSystem(named.OriginalDefinition, "IObservable`1")
            ? NameOf(named.TypeArguments[0])
            : null;

    /// <summary>Names the shared schema a plain type's values take.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The shared schema's name.</returns>
    private static string Shape(ITypeSymbol type) => type.SpecialType switch
    {
        SpecialType.System_String => "text",
        SpecialType.System_Boolean => "flag",
        SpecialType.System_Double or SpecialType.System_Single => "number",
        SpecialType.System_Int32 => "integer",
        SpecialType.System_UInt32 => "color",
        _ => OtherShape(type),
    };

    /// <summary>Names the shared schema of a date, a time or a list.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The shared schema's name.</returns>
    private static string OtherShape(ITypeSymbol type)
    {
        if (Symbols.IsSystem(type, "DateOnly"))
        {
            return "date";
        }

        if (Symbols.IsSystem(type, "TimeOnly"))
        {
            return "time";
        }

        return type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Collections_Generic_IReadOnlyList_T } list ? ListShape(list.TypeArguments[0]) : "binding";
    }

    /// <summary>Names the shared schema of a read-only list by its items.</summary>
    /// <param name="item">The item type.</param>
    /// <returns>The shared schema's name.</returns>
    private static string ListShape(ITypeSymbol item) => item.SpecialType switch
    {
        SpecialType.System_String => "strings",
        SpecialType.System_UInt32 => "colors",
        _ when item is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Collections_Generic_IReadOnlyList_T } inner
            && inner.TypeArguments[0].SpecialType == SpecialType.System_String => "rows",
        _ when item.Name == TreeNode => "treeNodes",
        _ => "binding",
    };

    /// <summary>Names a type as the layout reference writes it: C# keywords for the common types, generic arguments in angle brackets.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The name.</returns>
    private static string NameOf(ITypeSymbol type)
    {
        if (type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable)
        {
            return $"{NameOf(nullable.TypeArguments[0])}?";
        }

        if (type is INamedTypeSymbol { Arity: > 0 } generic)
        {
            var arguments = new string[generic.Arity];
            for (var i = 0; i < arguments.Length; i++)
            {
                arguments[i] = NameOf(generic.TypeArguments[i]);
            }

            return $"{generic.Name}<{string.Join(", ", arguments)}>";
        }

        return type switch
        {
            { SpecialType: SpecialType.System_String } => "string",
            { SpecialType: SpecialType.System_Boolean } => "bool",
            { SpecialType: SpecialType.System_Int32 } => "int",
            { SpecialType: SpecialType.System_UInt32 } => "uint",
            { SpecialType: SpecialType.System_Double } => "double",
            IArrayTypeSymbol array => $"{array.ElementType.MetadataName}[]",
            _ => type.MetadataName,
        };
    }

    /// <summary>Writes texts as a C# string array.</summary>
    /// <param name="texts">The texts.</param>
    /// <returns>The array expression.</returns>
    private static string Texts(string[] texts)
    {
        var literals = new string[texts.Length];
        for (var i = 0; i < texts.Length; i++)
        {
            literals[i] = Symbols.Literal(texts[i]);
        }

        return $"new string[] {{ {string.Join(", ", literals)} }}";
    }
}
