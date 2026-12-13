// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Generator.Json;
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

    /// <summary>Reads a member into the element's plan.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The view's plan.</param>
    /// <param name="element">The element.</param>
    /// <param name="type">The element's type.</param>
    /// <param name="member">The member.</param>
    internal static void Read(LayoutContext context, ViewPlan plan, ElementPlan element, INamedTypeSymbol type, JsonMember member)
    {
        var property = FindProperty(type, Names.Pascal(member.Name));
        if (property is null)
        {
            context.Report(Diagnostics.UnknownProperty, member.NameSpan, member.Name, type.ToDisplayString());
            return;
        }

        if (!IsSettable(property))
        {
            ReadSignal(context, plan, element, type, property, member);
            return;
        }

        if (member.Value.Kind == JsonKind.Object && member.Value.Member(BindKey) is not null)
        {
            BindingReader.Read(context, plan, element, type, property, member.Value);
            return;
        }

        if (ValueReader.Literal(context, member.Value, property.Type) is not { } code)
        {
            return;
        }

        element.Initializers.Add($"{property.Name} = {code}");
        TranslateReader.Read(context, plan, element, property, member.Value);
    }

    /// <summary>Finds a public instance property of a type or its bases.</summary>
    /// <param name="type">The type.</param>
    /// <param name="name">The property's name.</param>
    /// <returns>The property, or <see langword="null"/>.</returns>
    internal static IPropertySymbol? FindProperty(ITypeSymbol type, string name)
    {
        for (var at = type; at is not null; at = at.BaseType)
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

    /// <summary>Reads a member that names a read-only property: a signal when the property is observable.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The view's plan.</param>
    /// <param name="element">The element.</param>
    /// <param name="type">The element's type.</param>
    /// <param name="property">The property.</param>
    /// <param name="member">The member.</param>
    private static void ReadSignal(LayoutContext context, ViewPlan plan, ElementPlan element, INamedTypeSymbol type, IPropertySymbol property, JsonMember member)
    {
        if (context.Symbols.ObservedBy(property.Type) is not { } value)
        {
            context.Report(Diagnostics.UnknownProperty, member.NameSpan, member.Name, type.ToDisplayString());
            return;
        }

        SignalReader.Read(context, plan, element, property, value, member.Value);
    }

    /// <summary>Gets whether a property has a public setter or init accessor.</summary>
    /// <param name="property">The property.</param>
    /// <returns><see langword="true"/> when the generated code can set it.</returns>
    private static bool IsSettable(IPropertySymbol property) => property.SetMethod is { DeclaredAccessibility: Accessibility.Public };
}
