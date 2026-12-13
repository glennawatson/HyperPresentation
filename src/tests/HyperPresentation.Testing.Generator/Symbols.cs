// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Threading;
using HyperPresentation.Controls.Generator.Pooling;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Testing.Generator;

/// <summary>Reads what the generators need from symbols: the types a library exports, how types relate and how to write them in C#.</summary>
internal static class Symbols
{
    /// <summary>The namespace of the types every program has.</summary>
    private const string SystemSpace = "System";

    /// <summary>Writes a type as C# names it from anywhere: with <c>global::</c>, its namespace and the keywords of the built-in types.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The name.</returns>
    internal static string Full(ITypeSymbol type) => type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

    /// <summary>Writes a member as an error message names it, such as <c>TextStyle.With(int, string)</c>.</summary>
    /// <param name="symbol">The member.</param>
    /// <returns>The name.</returns>
    internal static string Display(ISymbol symbol) => symbol.ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat);

    /// <summary>Writes text as a C# string literal.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The literal, with its quotes.</returns>
    internal static string Literal(string text)
    {
        using var literal = new PooledStringBuilder();
        _ = literal.Append('"');
        foreach (var character in text)
        {
            _ = character switch
            {
                '"' => literal.Append("\\\""),
                '\\' => literal.Append("\\\\"),
                '\n' => literal.Append("\\n"),
                '\r' => literal.Append("\\r"),
                '\t' => literal.Append("\\t"),
                _ when character < ' ' => literal.Append("\\u").Append(((int)character).ToString("x4", System.Globalization.CultureInfo.InvariantCulture)),
                _ => literal.Append(character),
            };
        }

        return literal.Append('"').ToStringAndReturn();
    }

    /// <summary>Gets whether a value of one type can be used where another is asked for, through identity, a base class or an interface.</summary>
    /// <param name="type">The type of the value.</param>
    /// <param name="target">The type asked for.</param>
    /// <returns><see langword="true"/> when it can.</returns>
    internal static bool IsAssignableTo(ITypeSymbol type, ITypeSymbol target)
    {
        for (var current = type; current is not null; current = current.BaseType)
        {
            if (SameDefinition(current, target))
            {
                return true;
            }
        }

        foreach (var face in type.AllInterfaces)
        {
            if (SameDefinition(face, target))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Gets whether two types are the same, or the same generic type whatever its arguments.</summary>
    /// <param name="type">One type.</param>
    /// <param name="other">The other type.</param>
    /// <returns><see langword="true"/> when they match.</returns>
    internal static bool SameDefinition(ITypeSymbol type, ITypeSymbol other) =>
        SymbolEqualityComparer.Default.Equals(type, other) || SymbolEqualityComparer.Default.Equals(type.OriginalDefinition, other.OriginalDefinition);

    /// <summary>Gets whether a type is a <c>System</c> type of a metadata name, such as <c>Span`1</c>.</summary>
    /// <param name="type">The type.</param>
    /// <param name="metadataName">The metadata name.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    internal static bool IsSystem(ITypeSymbol type, string metadataName) =>
        type.MetadataName == metadataName && type.ContainingNamespace is { ContainingNamespace.IsGlobalNamespace: true, Name: SystemSpace };

    /// <summary>Gets whether a type derives from a <c>System</c> class of a metadata name.</summary>
    /// <param name="type">The type.</param>
    /// <param name="metadataName">The class's metadata name, such as <c>Attribute</c>.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    internal static bool DerivesFromSystem(ITypeSymbol type, string metadataName)
    {
        for (var current = type.BaseType; current is not null; current = current.BaseType)
        {
            if (IsSystem(current, metadataName))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Gets whether a type is generic, or sits inside a generic type, so naming it needs type arguments.</summary>
    /// <param name="type">The type.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    internal static bool IsGenericAnywhere(INamedTypeSymbol type)
    {
        for (var current = type; current is not null; current = current.ContainingType)
        {
            if (current.Arity > 0)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Gets whether a type, or one around it, still has type parameters to fill in.</summary>
    /// <param name="type">The type.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    internal static bool HasTypeParameters(INamedTypeSymbol type)
    {
        for (var current = type; current is not null; current = current.ContainingType)
        {
            foreach (var argument in current.TypeArguments)
            {
                if (argument.TypeKind == TypeKind.TypeParameter)
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Gets whether a type is a delegate or an attribute, neither of which has code of its own to fuzz.</summary>
    /// <param name="type">The type.</param>
    /// <returns><see langword="true"/> when it has none.</returns>
    internal static bool HasNoCode(INamedTypeSymbol type) => type.TypeKind == TypeKind.Delegate || DerivesFromSystem(type, nameof(Attribute));

    /// <summary>Gets every public type of a library, nested ones included, ordered by full name.</summary>
    /// <param name="library">The library.</param>
    /// <param name="cancellationToken">Stops the walk.</param>
    /// <returns>The types.</returns>
    internal static INamedTypeSymbol[] Exported(IAssemblySymbol library, CancellationToken cancellationToken) => Walk(library, true, cancellationToken);

    /// <summary>Gets every type of a library, whatever its accessibility, nested ones included, ordered by full name.</summary>
    /// <param name="library">The library.</param>
    /// <param name="cancellationToken">Stops the walk.</param>
    /// <returns>The types.</returns>
    internal static INamedTypeSymbol[] All(IAssemblySymbol library, CancellationToken cancellationToken) => Walk(library, false, cancellationToken);

    /// <summary>Gets the attributes of a symbol with a metadata name.</summary>
    /// <param name="symbol">The symbol.</param>
    /// <param name="metadataName">The attribute's full metadata name.</param>
    /// <returns>The attributes.</returns>
    internal static AttributeData[] Attributes(ISymbol symbol, string metadataName)
    {
        using var found = new ArrayBuilder<AttributeData>();
        foreach (var attribute in symbol.GetAttributes())
        {
            if (attribute.AttributeClass is { } kind && kind.ToDisplayString() == metadataName)
            {
                found.Add(attribute);
            }
        }

        return found.ToArray();
    }

    /// <summary>Gets the types the attributes of a name give as their first argument.</summary>
    /// <param name="symbol">The symbol.</param>
    /// <param name="metadataName">The attribute's full metadata name.</param>
    /// <returns>The types.</returns>
    internal static ITypeSymbol[] TypeArguments(ISymbol symbol, string metadataName)
    {
        using var types = new ArrayBuilder<ITypeSymbol>();
        foreach (var attribute in Attributes(symbol, metadataName))
        {
            if (TypeArgument(attribute, 0) is { } type)
            {
                types.Add(type);
            }
        }

        return types.ToArray();
    }

    /// <summary>Gets the type an attribute gives as one of its constructor arguments.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <param name="index">The argument's place.</param>
    /// <returns>The type, or <see langword="null"/> when there is no such argument or it is not a type.</returns>
    internal static ITypeSymbol? TypeArgument(AttributeData attribute, int index) =>
        index < attribute.ConstructorArguments.Length ? attribute.ConstructorArguments[index].Value as ITypeSymbol : null;

    /// <summary>Gets the texts the attributes of a name give as their first argument.</summary>
    /// <param name="symbol">The symbol.</param>
    /// <param name="metadataName">The attribute's full metadata name.</param>
    /// <returns>The texts.</returns>
    internal static HashSet<string> TextArguments(ISymbol symbol, string metadataName)
    {
        var texts = new HashSet<string>(StringComparer.Ordinal);
        foreach (var attribute in Attributes(symbol, metadataName))
        {
            if (!attribute.ConstructorArguments.IsEmpty && attribute.ConstructorArguments[0].Value is string text)
            {
                _ = texts.Add(text);
            }
        }

        return texts;
    }

    /// <summary>Gets whether a type is assignable to any of a list of types.</summary>
    /// <param name="type">The type.</param>
    /// <param name="targets">The types.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    internal static bool IsAssignableToAny(ITypeSymbol type, ITypeSymbol[] targets)
    {
        foreach (var target in targets)
        {
            if (IsAssignableTo(type, target))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Gets whether a list of types holds one with the same definition as a type.</summary>
    /// <param name="types">The types.</param>
    /// <param name="type">The type.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    internal static bool ContainsDefinition(ITypeSymbol[] types, ITypeSymbol type)
    {
        foreach (var candidate in types)
        {
            if (SameDefinition(candidate, type))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Gets an enumeration's member names in the order of their values.</summary>
    /// <param name="type">The enumeration.</param>
    /// <returns>The names, or none when the type is not an enumeration.</returns>
    internal static string[] EnumNamesByValue(ITypeSymbol type)
    {
        if (type.TypeKind != TypeKind.Enum)
        {
            return [];
        }

        using var names = new ArrayBuilder<string>();
        using var values = new ArrayBuilder<decimal>();
        foreach (var member in type.GetMembers())
        {
            if (member is not IFieldSymbol { HasConstantValue: true } field)
            {
                continue;
            }

            names.Add(field.Name);
            values.Add(Convert.ToDecimal(field.ConstantValue, System.Globalization.CultureInfo.InvariantCulture));
        }

        var sorted = names.ToArray();
        Array.Sort(values.ToArray(), sorted);
        return sorted;
    }

    /// <summary>Writes a name as a C# identifier, escaping a keyword.</summary>
    /// <param name="name">The name.</param>
    /// <returns>The identifier.</returns>
    internal static string Identifier(string name) =>
        Microsoft.CodeAnalysis.CSharp.SyntaxFacts.GetKeywordKind(name) == Microsoft.CodeAnalysis.CSharp.SyntaxKind.None ? name : $"@{name}";

    /// <summary>Gets a library's types, nested ones included, ordered by full name.</summary>
    /// <param name="library">The library.</param>
    /// <param name="publicOnly">Whether to keep only the public types.</param>
    /// <param name="cancellationToken">Stops the walk.</param>
    /// <returns>The types.</returns>
    private static INamedTypeSymbol[] Walk(IAssemblySymbol library, bool publicOnly, CancellationToken cancellationToken)
    {
        using var types = new ArrayBuilder<INamedTypeSymbol>();
        AddNamespace(library.GlobalNamespace, types, publicOnly, cancellationToken);
        var all = types.ToArray();
        var names = new string[all.Length];
        for (var i = 0; i < all.Length; i++)
        {
            names[i] = Full(all[i]);
        }

        Array.Sort(names, all, StringComparer.Ordinal);
        return all;
    }

    /// <summary>Adds a namespace's types, and those of the namespaces in it.</summary>
    /// <param name="space">The namespace.</param>
    /// <param name="types">The types found so far.</param>
    /// <param name="publicOnly">Whether to keep only the public types.</param>
    /// <param name="cancellationToken">Stops the walk.</param>
    private static void AddNamespace(INamespaceSymbol space, ArrayBuilder<INamedTypeSymbol> types, bool publicOnly, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        foreach (var type in space.GetTypeMembers())
        {
            AddType(type, types, publicOnly);
        }

        foreach (var inner in space.GetNamespaceMembers())
        {
            AddNamespace(inner, types, publicOnly, cancellationToken);
        }
    }

    /// <summary>Adds a type, with the types nested in it, leaving out compiler-made types and, when asked, any type that is not public.</summary>
    /// <param name="type">The type.</param>
    /// <param name="types">The types found so far.</param>
    /// <param name="publicOnly">Whether to keep only the public types.</param>
    private static void AddType(INamedTypeSymbol type, ArrayBuilder<INamedTypeSymbol> types, bool publicOnly)
    {
        if ((publicOnly && type.DeclaredAccessibility != Accessibility.Public) || type.Name.StartsWith("<", StringComparison.Ordinal))
        {
            return;
        }

        types.Add(type);
        foreach (var nested in type.GetTypeMembers())
        {
            AddType(nested, types, publicOnly);
        }
    }
}
