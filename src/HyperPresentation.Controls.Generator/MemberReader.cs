// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// Reads one member of an element: a literal value for a settable property, a binding object for a property, or the view model
/// member a signal reaches. A member is named in camel case after the property or signal it sets.
/// </summary>
internal static class MemberReader
{
    /// <summary>The binding member that names the view model member.</summary>
    internal const string BindKey = "bind";

    /// <summary>The property that lists an element's items.</summary>
    private const string ItemsName = "Items";

    /// <summary>Reads a member into the element's plan.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The view's plan.</param>
    /// <param name="element">The element.</param>
    /// <param name="type">The element's type.</param>
    /// <param name="member">The member's name.</param>
    /// <param name="json">The stream, on the value's first token; left on its last.</param>
    internal static void Read(LayoutContext context, ViewPlan plan, ElementPlan element, INamedTypeSymbol type, MemberName member, LayoutStream json)
    {
        var property = FindProperty(type, Names.Pascal(member.Name));
        if (property is null)
        {
            ReportUnknown(context, type, member);
            json.Skip();
            return;
        }

        if (SlotReader.Read(context, plan, element, property, json))
        {
            return;
        }

        if (!IsSettable(property))
        {
            ReadSignal(context, plan, element, type, property, member, json);
            return;
        }

        if (json.Token == JsonTokenType.StartObject && ObjectLiterals.IsBinding(json, property.Type))
        {
            BindingReader.Read(context, plan, element, type, property, json);
            return;
        }

        var written = LayoutRules.Capture(json);
        context.ListCount = -1;
        if (ValueReader.Literal(context, json, property.Type, LiteralShapes.IsColor(property)) is not { } code)
        {
            return;
        }

        if (LayoutRules.Check(context, property, property.Type, property.Name, written) is { } literal)
        {
            element.Literals[property.Name] = literal;
        }

        if (property.Name == ItemsName)
        {
            element.ItemCount = context.ListCount;
        }

        var target = property.SetMethod!.IsInitOnly ? element.Initializers : element.Assignments;
        target.Add($"{property.Name} = {code}");
        TranslateReader.Read(context, plan, element, property, code);
    }

    /// <summary>Finds a public instance property of a type or its bases.</summary>
    /// <param name="type">The type.</param>
    /// <param name="name">The property's name.</param>
    /// <returns>The property, or <see langword="null"/>.</returns>
    internal static IPropertySymbol? FindProperty(ITypeSymbol type, string name)
    {
        foreach (var at in Declaring(type))
        {
            foreach (var symbol in at.GetMembers(name))
            {
                if (symbol is IPropertySymbol { IsStatic: false, IsIndexer: false, DeclaredAccessibility: Accessibility.Public } property)
                {
                    return property;
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Reports a member that names no settable property or signal of an element, with the names the element's type does offer. The
    /// names come from the type's public API, so a property added to a control is listed with no change here.
    /// </summary>
    /// <param name="context">The reading.</param>
    /// <param name="type">The element's type.</param>
    /// <param name="member">The member.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void ReportUnknown(LayoutContext context, INamedTypeSymbol type, MemberName member) =>
        context.Report(Diagnostics.UnknownProperty, member.Span, member.Name, type.ToDisplayString(), string.Join(", ", Offered(context.Symbols, type)));

    /// <summary>
    /// Lists the members a layout is offered for an element: its settable properties, its signals and the properties that hold elements,
    /// in camel case, apart from those marked <c>Browsable(false)</c>.
    /// </summary>
    /// <param name="symbols">The known types.</param>
    /// <param name="type">The element's type.</param>
    /// <returns>The names, in order, each once.</returns>
    internal static string[] Offered(KnownSymbols symbols, INamedTypeSymbol type)
    {
        var names = new List<string>();
        foreach (var at in Declaring(type))
        {
            foreach (var symbol in at.GetMembers())
            {
                if (symbol is IPropertySymbol { IsStatic: false, IsIndexer: false, DeclaredAccessibility: Accessibility.Public } property
                    && (IsSettable(property) || symbols.ObservedBy(property.Type) is not null || SlotReader.Held(symbols, property) is not null)
                    && !FrameworkMetadata.IsForCode(property))
                {
                    names.Add(Names.Camel(property.Name));
                }
            }
        }

        names.Sort(StringComparer.Ordinal);
        for (var i = names.Count - 1; i > 0; i--)
        {
            if (names[i] == names[i - 1])
            {
                names.RemoveAt(i);
            }
        }

        return [.. names];
    }

    /// <summary>Reads a member that names a read-only property: a signal when the property is observable.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The view's plan.</param>
    /// <param name="element">The element.</param>
    /// <param name="type">The element's type.</param>
    /// <param name="property">The property.</param>
    /// <param name="member">The member's name.</param>
    /// <param name="json">The stream, on the value's first token; left on its last.</param>
    private static void ReadSignal(LayoutContext context, ViewPlan plan, ElementPlan element, INamedTypeSymbol type, IPropertySymbol property, MemberName member, LayoutStream json)
    {
        if (context.Symbols.ObservedBy(property.Type) is not { } value)
        {
            ReportUnknown(context, type, member);
            json.Skip();
            return;
        }

        SignalReader.Read(context, plan, element, property, value, json);
    }

    /// <summary>Gets whether a property has a public setter or init accessor.</summary>
    /// <param name="property">The property.</param>
    /// <returns><see langword="true"/> when the generated code can set it.</returns>
    private static bool IsSettable(IPropertySymbol property) => property.SetMethod is { DeclaredAccessibility: Accessibility.Public };

    /// <summary>
    /// Gets the types whose members a layout can name on a type: itself and its bases, then, for a class that asks for element
    /// members, the element interfaces it lists. A generator does not see what another writes, so in the project that declares
    /// such a class those members are found on the interfaces.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <returns>The types, the class first.</returns>
    private static IEnumerable<ITypeSymbol> Declaring(ITypeSymbol type)
    {
        for (var at = type; at is not null; at = at.BaseType)
        {
            yield return at;
        }

        if (GeneratedShapes.Of(type) == GeneratedShapes.None)
        {
            yield break;
        }

        foreach (var face in type.AllInterfaces)
        {
            yield return face;
        }
    }
}
