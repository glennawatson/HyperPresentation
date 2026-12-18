// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>
/// Lists the built-in elements and their layout members from the controls library's symbols, with the generator's own rules for
/// what a layout can name, so the schema and the element reference keep no list of their own.
/// </summary>
internal static class LayoutElements
{
    /// <summary>Gets the elements a layout can name without a namespace, in name order.</summary>
    /// <returns>The elements.</returns>
    internal static LayoutElement[] All()
    {
        var compilation = GeneratorRun.Compile();
        var symbols = KnownSymbols.From(compilation)!;
        var space = symbols.Element.ContainingNamespace;
        var elements = new List<LayoutElement>();
        foreach (var type in space.GetTypeMembers())
        {
            if (type is { DeclaredAccessibility: Accessibility.Public, TypeKind: TypeKind.Class, IsAbstract: false, IsStatic: false, IsGenericType: false }
                && symbols.IsElement(type)
                && type.InstanceConstructors.Any(static constructor => constructor.Parameters.IsEmpty && constructor.DeclaredAccessibility == Accessibility.Public))
            {
                elements.Add(new(type, symbols, Members(symbols, type)));
            }
        }

        elements.Sort(static (left, right) => string.CompareOrdinal(left.Type.Name, right.Type.Name));
        return [.. elements];
    }

    /// <summary>Gets the properties and signals of an element, apart from its name and context menu, which every element has.</summary>
    /// <param name="symbols">The known types.</param>
    /// <param name="type">The element.</param>
    /// <returns>The members, in name order.</returns>
    private static LayoutMember[] Members(KnownSymbols symbols, INamedTypeSymbol type)
    {
        var members = new List<LayoutMember>();
        foreach (var name in MemberReader.Offered(symbols, type))
        {
            if (name is "name" or "contextMenu")
            {
                continue;
            }

            var property = MemberReader.FindProperty(type, Names.Pascal(name))!;
            var signal = property.SetMethod is { DeclaredAccessibility: Accessibility.Public } ? null : symbols.ObservedBy(property.Type);
            members.Add(new(name, property, signal));
        }

        return [.. members];
    }
}
