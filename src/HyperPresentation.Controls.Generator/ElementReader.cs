// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Generator.Json;
using HyperPresentation.Controls.Generator.Pooling;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace HyperPresentation.Controls.Generator;

/// <summary>Reads one element of a layout and everything in it.</summary>
internal static class ElementReader
{
    /// <summary>The element member that names its type.</summary>
    private const string TypeKey = "type";

    /// <summary>The element member that names it.</summary>
    private const string NameKey = "name";

    /// <summary>The element member that holds a panel's children.</summary>
    private const string ChildrenKey = "children";

    /// <summary>The element member that holds the items of its context menu.</summary>
    private const string ContextMenuKey = "contextMenu";

    /// <summary>The type a context menu is built as.</summary>
    private const string MenuType = "global::HyperPresentation.Controls.Elements.Menu";

    /// <summary>
    /// Reads an element into the plan forward, as it streams. Its type is found first, which is one member ahead when the element
    /// begins with it, then its members are read in order and its children are read as they come, each before the next.
    /// </summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The plan.</param>
    /// <param name="json">The reader, before the element.</param>
    /// <param name="parent">The place of the panel that holds it, or -1 for the root.</param>
    internal static void Read(LayoutContext context, ViewPlan plan, JsonParser json, int parent)
    {
        if (json.PeekValue() != '{')
        {
            context.Report(Diagnostics.WrongValue, json.ReadValue().Span, "An element is a JSON object with a \"type\"");
            return;
        }

        var start = json.Position;
        var type = TypeOf(context, json);
        json.Position = start;
        if (type is null)
        {
            json.SkipValue();
            return;
        }

        var element = new ElementPlan(plan.Elements.Count, type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat), parent);
        plan.Elements.Add(element);
        _ = json.StartObject();
        using var members = new ArrayBuilder<JsonMember>();
        for (var first = true; json.NextMember(first, out var name, out var nameSpan); first = false)
        {
            if (ReadMember(context, plan, json, element, type, name, nameSpan) is { } kept)
            {
                members.Add(kept);
            }
        }

        // The views of items are bound before the other members, so a signal can hand the view model the item a child shows.
        foreach (var member in members.WrittenSpan)
        {
            if (ViewBindingReader.Owns(member.Name))
            {
                ViewBindingReader.Read(context, plan, element, type, member);
            }
        }

        foreach (var member in members.WrittenSpan)
        {
            if (!ViewBindingReader.Owns(member.Name))
            {
                MemberReader.Read(context, plan, element, type, member);
            }
        }
    }

    /// <summary>Reads one member of an element: its type, name and children at once, and any other member's value for after.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The plan.</param>
    /// <param name="json">The reader, before the member's value.</param>
    /// <param name="element">The element.</param>
    /// <param name="type">The element's type.</param>
    /// <param name="name">The member's name.</param>
    /// <param name="nameSpan">Where the name is.</param>
    /// <returns>The member to read once the element's others are, or <see langword="null"/> when it is read already.</returns>
    private static JsonMember? ReadMember(LayoutContext context, ViewPlan plan, JsonParser json, ElementPlan element, INamedTypeSymbol type, string name, TextSpan nameSpan)
    {
        switch (name)
        {
            case TypeKey:
            {
                json.SkipValue();
                return null;
            }

            case NameKey:
            {
                ReadName(context, element, new(name, nameSpan, json.ReadValue()));
                return null;
            }

            case ChildrenKey:
            {
                element.HasChildren = true;
                ReadChildren(context, plan, json, element, type, nameSpan);
                return null;
            }

            case ContextMenuKey:
            {
                ReadContextMenu(context, plan, json, element);
                return null;
            }

            default:
            {
                return new(name, nameSpan, json.ReadValue());
            }
        }
    }

    /// <summary>Resolves an element's type and checks it can be built, reading only as far as its "type" member.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="json">The reader, before the element; left wherever the type was found.</param>
    /// <returns>The type, or <see langword="null"/> when it is unknown or cannot be built.</returns>
    private static INamedTypeSymbol? TypeOf(LayoutContext context, JsonParser json)
    {
        var start = json.StartObject();
        var value = FindType(json);
        var name = value?.Kind == JsonKind.String ? value.Text : string.Empty;
        var span = value?.Span ?? new(start, 1);
        var type = Resolve(context, name);
        if (type is null || !context.Symbols.IsElement(type))
        {
            context.Report(Diagnostics.UnknownElement, span, name);
            return null;
        }

        if (type.IsAbstract || !HasDefaultConstructor(context, type))
        {
            context.Report(Diagnostics.NotConstructible, span, type.ToDisplayString());
            return null;
        }

        return type;
    }

    /// <summary>Reads an element's members up to its "type", passing over the others.</summary>
    /// <param name="json">The reader, inside the element.</param>
    /// <returns>The type's value, or <see langword="null"/> when the element has none.</returns>
    private static JsonNode? FindType(JsonParser json)
    {
        for (var first = true; json.NextMember(first, out var key, out _); first = false)
        {
            if (key == TypeKey)
            {
                return json.ReadValue();
            }

            json.SkipValue();
        }

        return null;
    }

    /// <summary>Looks up an element type: a bare name in HyperPresentation.Controls.Elements, a dotted name as written.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="name">The name.</param>
    /// <returns>The type, or <see langword="null"/>.</returns>
    private static INamedTypeSymbol? Resolve(LayoutContext context, string name)
    {
        if (string.IsNullOrEmpty(name))
        {
            return null;
        }

        return context.Symbols.Compilation.GetTypeByMetadataName(name.IndexOf('.') < 0 ? $"{KnownSymbols.ElementsNamespace}{name}" : name);
    }

    /// <summary>Gets whether a type has a constructor without parameters the generated code can call.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="type">The type.</param>
    /// <returns><see langword="true"/> when it has.</returns>
    private static bool HasDefaultConstructor(LayoutContext context, INamedTypeSymbol type)
    {
        foreach (var constructor in type.InstanceConstructors)
        {
            if (constructor.Parameters.IsEmpty && context.Symbols.Compilation.IsSymbolAccessibleWithin(constructor, context.Symbols.Compilation.Assembly))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Reads an element's name, which becomes a property of the generated class.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="element">The element.</param>
    /// <param name="member">The name member.</param>
    private static void ReadName(LayoutContext context, ElementPlan element, JsonMember member)
    {
        var name = member.Value.Kind == JsonKind.String ? member.Value.Text : string.Empty;
        var property = Names.Pascal(name);
        if (!Names.IsIdentifier(property) || Names.IsReserved(property))
        {
            context.Report(Diagnostics.InvalidName, member.Value.Span, name);
            return;
        }

        if (!context.Names.Add(property))
        {
            context.Report(Diagnostics.DuplicateName, member.Value.Span, name);
            return;
        }

        element.Property = property;
        element.Initializers.Add($"Name = {Names.Literal(name)}");
    }

    /// <summary>Reads the items of an element's context menu into a menu the element is given, each item whole before the next.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The plan.</param>
    /// <param name="json">The reader, before the items' array.</param>
    /// <param name="element">The element the menu opens on.</param>
    private static void ReadContextMenu(LayoutContext context, ViewPlan plan, JsonParser json, ElementPlan element)
    {
        if (json.PeekValue() != '[')
        {
            context.Report(Diagnostics.WrongValue, json.ReadValue().Span, "\"contextMenu\" is an array of menu items");
            return;
        }

        var menu = new ElementPlan(plan.Elements.Count, MenuType, -1) { MenuOf = element.Index };
        plan.Elements.Add(menu);
        json.StartArray();
        for (var first = true; json.NextItem(first); first = false)
        {
            Read(context, plan, json, menu.Index);
        }
    }

    /// <summary>Reads a panel's children as they stream, each child whole before the next.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The plan.</param>
    /// <param name="json">The reader, before the children's array.</param>
    /// <param name="element">The panel.</param>
    /// <param name="type">The panel's type.</param>
    /// <param name="nameSpan">Where the children member's name is.</param>
    private static void ReadChildren(LayoutContext context, ViewPlan plan, JsonParser json, ElementPlan element, INamedTypeSymbol type, TextSpan nameSpan)
    {
        if (!context.Symbols.IsPanel(type))
        {
            context.Report(Diagnostics.ChildrenNotAllowed, nameSpan, type.ToDisplayString());
            json.SkipValue();
            return;
        }

        if (json.PeekValue() != '[')
        {
            context.Report(Diagnostics.WrongValue, json.ReadValue().Span, "\"children\" is an array of elements");
            return;
        }

        json.StartArray();
        for (var first = true; json.NextItem(first); first = false)
        {
            Read(context, plan, json, element.Index);
        }
    }
}
