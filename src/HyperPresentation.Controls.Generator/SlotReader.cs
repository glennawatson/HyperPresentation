// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Text.Json;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// Reads a member of a control that holds other elements, found from the property's type alone: a settable property of an element type
/// takes one element, and a read-only panel or collection of elements takes a list.
/// </summary>
internal static class SlotReader
{
    /// <summary>The element member that names its type, which tells an element from a binding.</summary>
    private const string TypeKey = "type";

    /// <summary>The property of a panel that its own <c>children</c> fills.</summary>
    private const string ChildrenName = "Children";

    /// <summary>Gets the type of the elements a property holds.</summary>
    /// <param name="symbols">The known types.</param>
    /// <param name="property">The property.</param>
    /// <returns>The type, or <see langword="null"/> when a layout cannot put elements in the property.</returns>
    internal static ITypeSymbol? Held(KnownSymbols symbols, IPropertySymbol property)
    {
        if (property.SetMethod is { DeclaredAccessibility: Accessibility.Public })
        {
            return symbols.IsElement(property.Type) ? property.Type : null;
        }

        if (!IsAddedTo(property))
        {
            return null;
        }

        return symbols.TakesChildren(property.Type) ? symbols.Element : CollectedIn(property.Type, symbols.IsElement);
    }

    /// <summary>
    /// Gets whether a property can be one that elements are added to: it is always there and always the same, so it has no setter and is
    /// never null. A property such as a view's current page is not one.
    /// </summary>
    /// <param name="property">The property.</param>
    /// <returns><see langword="true"/> when it can.</returns>
    internal static bool IsAddedTo(IPropertySymbol property) =>
        property is { SetMethod: null, Type.NullableAnnotation: not NullableAnnotation.Annotated } && property.Name != ChildrenName && !FrameworkMetadata.IsForCode(property);

    /// <summary>Reads a member into the elements it holds.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The view's plan.</param>
    /// <param name="element">The element that has the property.</param>
    /// <param name="property">The property.</param>
    /// <param name="json">The stream, on the value's first token; left on its last when the member was read.</param>
    /// <returns><see langword="true"/> when the member held elements; a binding of the property is left to be read as one.</returns>
    internal static bool Read(LayoutContext context, ViewPlan plan, ElementPlan element, IPropertySymbol property, LayoutStream json)
    {
        if (Held(context.Symbols, property) is not { } held)
        {
            return false;
        }

        var slot = new ElementSlot(element.Index, property.Name, IsAddedTo(property));
        if (!slot.Adds)
        {
            if (json.Token != JsonTokenType.StartObject || json.FirstMemberName() != TypeKey)
            {
                return false;
            }

            ReadOne(context, plan, slot, held, json);
            return true;
        }

        if (json.Token != JsonTokenType.StartArray)
        {
            context.Report(Diagnostics.WrongValue, json.Span, $"\"{Names.Camel(property.Name)}\" is an array of elements");
            json.Skip();
            return true;
        }

        while (json.NextItem())
        {
            ReadOne(context, plan, slot, held, json);
        }

        return true;
    }

    /// <summary>Gets the type of element a collection takes.</summary>
    /// <param name="type">The collection's type.</param>
    /// <param name="isElement">Tells whether a type is an element.</param>
    /// <returns>The element type, or <see langword="null"/> when it is no collection that elements can be added to.</returns>
    internal static ITypeSymbol? CollectedIn(ITypeSymbol type, Func<ITypeSymbol, bool> isElement)
    {
        if (type is not INamedTypeSymbol named)
        {
            return null;
        }

        if (Item(named) is { } own && isElement(own))
        {
            return own;
        }

        foreach (var face in type.AllInterfaces)
        {
            if (Item(face) is { } item && isElement(item))
            {
                return item;
            }
        }

        return null;
    }

    /// <summary>Reads one element into a slot.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The view's plan.</param>
    /// <param name="slot">The slot.</param>
    /// <param name="held">The type of element the slot takes.</param>
    /// <param name="json">The stream, on the element's first token; left on its last.</param>
    private static void ReadOne(LayoutContext context, ViewPlan plan, in ElementSlot slot, ITypeSymbol held, LayoutStream json)
    {
        var span = json.Span;
        var index = plan.Elements.Count;
        if (ElementReader.Read(context, plan, json, -1) is not { } type)
        {
            return;
        }

        plan.Elements[index].Slot = slot;
        if (!Takes(context.Symbols, held, type))
        {
            context.Report(Diagnostics.WrongValue, span, $"\"{Names.Camel(slot.Member)}\" takes {held.ToDisplayString()}, not {type.ToDisplayString()}");
        }
    }

    /// <summary>Gets whether a slot takes a type of element. A class that asks for its element members implements the interface only once built.</summary>
    /// <param name="symbols">The known types.</param>
    /// <param name="held">The type the slot takes.</param>
    /// <param name="type">The element's type.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    private static bool Takes(KnownSymbols symbols, ITypeSymbol held, ITypeSymbol type) =>
        SymbolEqualityComparer.Default.Equals(held, symbols.Element)
        || (SymbolEqualityComparer.Default.Equals(held, symbols.Panel) ? symbols.IsPanel(type) : symbols.Converts(type, held));

    /// <summary>Gets what an <c>ICollection&lt;T&gt;</c> holds.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The item type, or <see langword="null"/> for any other type.</returns>
    private static ITypeSymbol? Item(INamedTypeSymbol type) =>
        type.OriginalDefinition.SpecialType == SpecialType.System_Collections_Generic_ICollection_T ? type.TypeArguments[0] : null;
}
