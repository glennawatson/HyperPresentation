// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Text.Json;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace HyperPresentation.Controls.Generator;

/// <summary>Reads one element of a layout and everything in it, as it streams.</summary>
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
    /// Reads an element into the plan as it streams. Its type is its first member, so every member after it is read against the
    /// type as it comes, and each child is read whole before the next.
    /// </summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The view's plan.</param>
    /// <param name="json">The stream, on the element's first token; left on its last.</param>
    /// <param name="parent">The parent element's index, or -1 for the root and for an element a property holds.</param>
    /// <returns>The element's type, or <see langword="null"/> when it was not read.</returns>
    internal static INamedTypeSymbol? Read(LayoutContext context, ViewPlan plan, LayoutStream json, int parent)
    {
        if (json.Token != JsonTokenType.StartObject)
        {
            context.Report(Diagnostics.WrongValue, json.Span, "An element is a JSON object with a \"type\"");
            json.Skip();
            return null;
        }

        var start = json.Span;
        if (!json.NextMember())
        {
            context.Report(Diagnostics.UnknownElement, start, string.Empty);
            return null;
        }

        if (!json.Is(TypeKey))
        {
            context.Report(Diagnostics.MemberOrder, json.Span, TypeKey, json.Text());
            _ = json.Read();
            json.Skip();
            json.SkipMembers();
            return null;
        }

        _ = json.Read();
        if (TypeOf(context, json.Value()) is not { } type)
        {
            json.SkipMembers();
            return null;
        }

        // The stream is still on the type's name.
        var typeSpan = json.Span;
        var element = new ElementPlan(plan.Elements.Count, type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat), parent) { TypeSpan = typeSpan };
        plan.Elements.Add(element);
        _ = element.Written.Add(TypeKey);
        element.ContentPart = SymbolQueries.ContentPartOf(type);
        while (json.NextMember())
        {
            ReadMember(context, plan, json, element, type);
        }

        LayoutRules.Relations(context, plan, element, type);
        return type;
    }

    /// <summary>Reads one member of an element as it streams.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The view's plan.</param>
    /// <param name="json">The stream, on the member's name; left on the value's last token.</param>
    /// <param name="element">The element.</param>
    /// <param name="type">The element's type.</param>
    private static void ReadMember(LayoutContext context, ViewPlan plan, LayoutStream json, ElementPlan element, INamedTypeSymbol type)
    {
        var nameSpan = json.Span;
        var written = json.Text();
        if (!element.Written.Add(written))
        {
            context.Report(Diagnostics.WrittenTwice, nameSpan, written);
            _ = json.Read();
            json.Skip();
            return;
        }

        if (json.Is(NameKey))
        {
            _ = json.Read();
            ReadName(context, element, json.Value());
            return;
        }

        if (json.Is(ChildrenKey))
        {
            _ = json.Read();
            ReadChildren(context, plan, json, element, type, nameSpan);
            return;
        }

        if (json.Is(ContextMenuKey))
        {
            _ = json.Read();
            if (IsMenuBinding(json) && MemberReader.FindProperty(type, Names.Pascal(ContextMenuKey)) is { } menu)
            {
                BindingReader.Read(context, plan, element, type, menu, json);
                return;
            }

            ReadContextMenu(context, plan, json, element);
            return;
        }

        if (json.Is(IconReader.IconSourceKey) && MemberReader.FindProperty(type, IconReader.NameProperty) is not null)
        {
            _ = json.Read();
            IconReader.ReadInline(context, plan, element, json);
            return;
        }

        _ = json.Read();
        if (ViewBindingReader.Owns(written))
        {
            ViewBindingReader.Read(context, plan, element, type, new(written, nameSpan), json);
        }
        else
        {
            MemberReader.Read(context, plan, element, type, new(written, nameSpan), json);
        }
    }

    /// <summary>Gets whether a context menu is bound: an object that starts with a binding's member rather than an element's type.</summary>
    /// <param name="json">The stream, on the value's first token.</param>
    /// <returns><see langword="true"/> for a binding.</returns>
    private static bool IsMenuBinding(LayoutStream json) =>
        json.Token == JsonTokenType.StartObject && Array.IndexOf(BindingOptions.Keys, json.FirstMemberName()) >= 0;

    /// <summary>Resolves an element's type and checks it can be built.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="value">The <c>type</c> value.</param>
    /// <returns>The type, or <see langword="null"/> after a problem.</returns>
    private static INamedTypeSymbol? TypeOf(LayoutContext context, WrittenValue value)
    {
        var name = value.IsString ? value.Text : string.Empty;
        var type = Resolve(context, name);
        if (type is null || !context.Symbols.IsElement(type))
        {
            context.Report(Diagnostics.UnknownElement, value.Span, name);
            return null;
        }

        if (type.IsAbstract || !HasDefaultConstructor(context, type))
        {
            context.Report(Diagnostics.NotConstructible, value.Span, type.ToDisplayString());
            return null;
        }

        return type;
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
    /// <returns><see langword="true"/> when it has one.</returns>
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
    /// <param name="value">The <c>name</c> value.</param>
    private static void ReadName(LayoutContext context, ElementPlan element, WrittenValue value)
    {
        var name = value.IsString ? value.Text : string.Empty;
        var property = Names.Pascal(name);
        if (!Names.IsIdentifier(property) || Names.IsReserved(property))
        {
            context.Report(Diagnostics.InvalidName, value.Span, name);
            return;
        }

        if (!context.Names.Add(property))
        {
            context.Report(Diagnostics.DuplicateName, value.Span, name);
            return;
        }

        element.Property = property;
        element.Initializers.Add($"Name = {Names.Literal(name)}");
    }

    /// <summary>Reads the items of an element's context menu into a menu the element is given, each item whole before the next.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The view's plan.</param>
    /// <param name="json">The stream, on the value's first token.</param>
    /// <param name="element">The element.</param>
    private static void ReadContextMenu(LayoutContext context, ViewPlan plan, LayoutStream json, ElementPlan element)
    {
        // A Menu written whole can fill itself, such as from itemViews; an array is the items of a plain menu.
        if (json.Token == JsonTokenType.StartObject)
        {
            var start = json.Span;
            var index = plan.Elements.Count;
            if (Read(context, plan, json, -1) is not null && plan.Elements[index].TypeName == MenuType)
            {
                plan.Elements[index].Slot = ElementSlot.MenuOf(element.Index);
                return;
            }

            context.Report(Diagnostics.WrongValue, start, "\"contextMenu\" is an array of menu items or a Menu");
            return;
        }

        if (json.Token != JsonTokenType.StartArray)
        {
            context.Report(Diagnostics.WrongValue, json.Span, "\"contextMenu\" is an array of menu items or a Menu");
            json.Skip();
            return;
        }

        var menu = new ElementPlan(plan.Elements.Count, MenuType, -1) { Slot = ElementSlot.MenuOf(element.Index) };
        plan.Elements.Add(menu);
        while (json.NextItem())
        {
            _ = Read(context, plan, json, menu.Index);
        }
    }

    /// <summary>Reads a panel's children as they stream, each child whole before the next.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The view's plan.</param>
    /// <param name="json">The stream, on the value's first token.</param>
    /// <param name="element">The element.</param>
    /// <param name="type">The element's type.</param>
    /// <param name="nameSpan">The member name's place.</param>
    private static void ReadChildren(LayoutContext context, ViewPlan plan, LayoutStream json, ElementPlan element, INamedTypeSymbol type, TextSpan nameSpan)
    {
        element.HasChildren = true;
        if (!context.Symbols.TakesChildren(type) && element.ContentPart.Length == 0)
        {
            context.Report(Diagnostics.ChildrenNotAllowed, nameSpan, type.ToDisplayString());
            json.Skip();
            return;
        }

        if (element.ViewsMember.Length > 0)
        {
            context.Report(Diagnostics.NotViewHolder, nameSpan, type.ToDisplayString(), element.ViewsMember);
            json.Skip();
            return;
        }

        if (json.Token != JsonTokenType.StartArray)
        {
            context.Report(Diagnostics.WrongValue, json.Span, "\"children\" is an array of elements");
            json.Skip();
            return;
        }

        while (json.NextItem())
        {
            _ = Read(context, plan, json, element.Index);
        }
    }
}
