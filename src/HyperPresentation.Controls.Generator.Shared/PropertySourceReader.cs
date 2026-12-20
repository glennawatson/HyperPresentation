// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Threading;
using HyperPresentation.Controls.Generator.CodeGeneration;
using HyperPresentation.Controls.Generator.Pooling;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator;

/// <summary>Finds which types of object a property grid can be given, and which of their properties it shows.</summary>
internal static class PropertySourceReader
{
    /// <summary>The place of a property that asks for none, as <c>DisplayAttribute.Order</c> has it.</summary>
    private const int UsualOrder = 10_000;

    /// <summary>Gets whether a property is the one a property grid takes its object from.</summary>
    /// <param name="property">The property.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    internal static bool IsTarget(ISymbol? property) =>
        property is { Name: "Target", ContainingType: { Name: "PropertyGrid", ContainingNamespace: { } space } } && $"{space.ToDisplayString()}." == KnownSymbols.ElementsNamespace;

    /// <summary>Reads the properties of a type and of every type in the project derived from it, as an object of any of them may be given.</summary>
    /// <param name="type">The type the object is held as.</param>
    /// <param name="compilation">The compilation.</param>
    /// <param name="token">Cancels the read.</param>
    /// <returns>The types' properties; none for a type that says nothing of the object, such as <see cref="object"/>.</returns>
    internal static PropertySourceSpec[] Read(ITypeSymbol? type, Compilation compilation, CancellationToken token)
    {
        if (type is not INamedTypeSymbol { TypeKind: TypeKind.Class or TypeKind.Interface } named || named.SpecialType != SpecialType.None)
        {
            return [];
        }

        using var found = new ArrayBuilder<PropertySourceSpec>();
        Add(found, named, compilation);
        if (!named.IsSealed)
        {
            AddDerived(found, compilation.Assembly.GlobalNamespace, named, compilation, token);
        }

        return found.ToArray();
    }

    /// <summary>Adds the types of a namespace or type derived from another.</summary>
    /// <param name="found">The types so far.</param>
    /// <param name="container">The namespace or type.</param>
    /// <param name="type">The type they derive from.</param>
    /// <param name="compilation">The compilation.</param>
    /// <param name="token">Cancels the read.</param>
    private static void AddDerived(ArrayBuilder<PropertySourceSpec> found, INamespaceOrTypeSymbol container, INamedTypeSymbol type, Compilation compilation, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        foreach (var member in container.GetMembers())
        {
            if (member is not INamespaceOrTypeSymbol inner)
            {
                continue;
            }

            if (inner is INamedTypeSymbol { TypeKind: TypeKind.Class } candidate
                && !SymbolEqualityComparer.Default.Equals(candidate, type)
                && compilation.ClassifyCommonConversion(candidate, type).IsImplicit)
            {
                Add(found, candidate, compilation);
            }

            AddDerived(found, inner, type, compilation, token);
        }
    }

    /// <summary>Adds a type an object can be of.</summary>
    /// <param name="found">The types so far.</param>
    /// <param name="type">The type.</param>
    /// <param name="compilation">The compilation.</param>
    private static void Add(ArrayBuilder<PropertySourceSpec> found, INamedTypeSymbol type, Compilation compilation)
    {
        if (type.TypeKind != TypeKind.Class || type.IsAbstract || type.IsUnboundGenericType || HasOpenParts(type) || !compilation.IsSymbolAccessibleWithin(type, compilation.Assembly))
        {
            return;
        }

        var properties = Properties(type, compilation);
        using var items = new SourceWriter();
        foreach (var property in properties)
        {
            PropertyItemWriter.Append(items, property, compilation);
        }

        found.Add(new(Names.Type(type), items.ToString()));
    }

    /// <summary>Gets whether a type, or one it is nested in, has a type argument that is not known yet.</summary>
    /// <param name="type">The type.</param>
    /// <returns><see langword="true"/> when it has.</returns>
    private static bool HasOpenParts(INamedTypeSymbol type)
    {
        for (var each = type; each is not null; each = each.ContainingType)
        {
            foreach (var argument in each.TypeArguments)
            {
                if (argument.TypeKind == TypeKind.TypeParameter)
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Gets the properties a grid shows of a type: those of the types it derives from first, each in the order it is declared unless it asks for another place.</summary>
    /// <param name="type">The type.</param>
    /// <param name="compilation">The compilation.</param>
    /// <returns>The properties.</returns>
    private static IPropertySymbol[] Properties(INamedTypeSymbol type, Compilation compilation)
    {
        var line = new Stack<INamedTypeSymbol>();
        for (var each = type; each is not null; each = each.BaseType)
        {
            line.Push(each);
        }

        // A property a derived type declares again keeps its first place and takes the derived type's attributes.
        var places = new Dictionary<string, int>(StringComparer.Ordinal);
        var shown = new List<IPropertySymbol>();
        foreach (var each in line)
        {
            foreach (var member in each.GetMembers())
            {
                if (member is not IPropertySymbol property || !IsReadable(property, compilation))
                {
                    continue;
                }

                if (places.TryGetValue(property.Name, out var place))
                {
                    shown[place] = property;
                    continue;
                }

                places.Add(property.Name, shown.Count);
                shown.Add(property);
            }
        }

        _ = shown.RemoveAll(IsHidden);
        var ordered = shown.ToArray();
        var keys = new long[ordered.Length];
        for (var i = 0; i < keys.Length; i++)
        {
            keys[i] = ((long)OrderOf(ordered[i]) * int.MaxValue) + i;
        }

        Array.Sort(keys, ordered);
        return ordered;
    }

    /// <summary>Gets whether a property has a value a grid can show.</summary>
    /// <param name="property">The property.</param>
    /// <param name="compilation">The compilation.</param>
    /// <returns><see langword="true"/> when it has.</returns>
    private static bool IsReadable(IPropertySymbol property, Compilation compilation) =>
        property is { DeclaredAccessibility: Accessibility.Public, IsStatic: false, IsIndexer: false, GetMethod.DeclaredAccessibility: Accessibility.Public }
        && !property.Type.IsRefLikeType
        && property.Type.TypeKind is not (TypeKind.Error or TypeKind.Delegate or TypeKind.Pointer or TypeKind.FunctionPointer or TypeKind.Dynamic)
        && SymbolQueries.ArgumentOf(property.Type, compilation.GetTypeByMetadataName("System.IObservable`1")) is null
        && !SymbolQueries.Implements(property.Type, compilation.GetTypeByMetadataName("System.Windows.Input.ICommand"));

    /// <summary>Gets whether a property is kept from property grids, with <c>Browsable(false)</c> or <c>Display(AutoGenerateField = false)</c>.</summary>
    /// <param name="property">The property.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    private static bool IsHidden(IPropertySymbol property) =>
        PropertyAttributes.Argument(property, "BrowsableAttribute") is false || PropertyAttributes.Named(property, "DisplayAttribute", "AutoGenerateField") is false;

    /// <summary>Gets the place a property asks for with <c>Display(Order = …)</c>.</summary>
    /// <param name="property">The property.</param>
    /// <returns>The place.</returns>
    private static int OrderOf(IPropertySymbol property) => PropertyAttributes.Named(property, "DisplayAttribute", "Order") as int? ?? UsualOrder;
}
