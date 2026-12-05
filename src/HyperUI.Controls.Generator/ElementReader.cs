// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperUI.Controls.Generator.Json;
using Microsoft.CodeAnalysis;

namespace HyperUI.Controls.Generator;

/// <summary>Reads one element of a layout and everything in it.</summary>
internal static class ElementReader
{
    /// <summary>The element member that names its type.</summary>
    private const string TypeKey = "type";

    /// <summary>The element member that names it.</summary>
    private const string NameKey = "name";

    /// <summary>The element member that holds a panel's children.</summary>
    private const string ChildrenKey = "children";

    /// <summary>Reads an element into the plan.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The plan.</param>
    /// <param name="node">The element object.</param>
    /// <param name="parent">The place of the panel that holds it, or -1 for the root.</param>
    internal static void Read(LayoutContext context, ViewPlan plan, JsonNode node, int parent)
    {
        if (node.Kind != JsonKind.Object)
        {
            context.Report(Diagnostics.WrongValue, node.Span, "An element is a JSON object with a \"type\"");
            return;
        }

        var type = TypeOf(context, node);
        if (type is null)
        {
            return;
        }

        var element = new ElementPlan(plan.Elements.Count, type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat), parent);
        plan.Elements.Add(element);
        foreach (var member in node.Members)
        {
            switch (member.Name)
            {
                case TypeKey:
                {
                    break;
                }

                case NameKey:
                {
                    ReadName(context, element, member);
                    break;
                }

                case ChildrenKey:
                {
                    ReadChildren(context, plan, element, type, member);
                    break;
                }

                default:
                {
                    MemberReader.Read(context, plan, element, type, member);
                    break;
                }
            }
        }
    }

    /// <summary>Resolves an element's type and checks it can be built.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="node">The element object.</param>
    /// <returns>The type, or <see langword="null"/> when it is unknown or cannot be built.</returns>
    private static INamedTypeSymbol? TypeOf(LayoutContext context, JsonNode node)
    {
        var member = node.Member(TypeKey);
        var name = member?.Value.Kind == JsonKind.String ? member.Value.Text : string.Empty;
        var span = member?.Value.Span ?? new(node.Span.Start, 1);
        var type = Resolve(context, name);
        if (type is null || !KnownSymbols.DerivesFrom(type, context.Symbols.Element))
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

    /// <summary>Looks up an element type: a bare name in HyperUI.Controls.Elements, a dotted name as written.</summary>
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

    /// <summary>Reads a panel's children.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The plan.</param>
    /// <param name="element">The panel.</param>
    /// <param name="type">The panel's type.</param>
    /// <param name="member">The children member.</param>
    private static void ReadChildren(LayoutContext context, ViewPlan plan, ElementPlan element, INamedTypeSymbol type, JsonMember member)
    {
        if (!KnownSymbols.DerivesFrom(type, context.Symbols.Panel))
        {
            context.Report(Diagnostics.ChildrenNotAllowed, member.NameSpan, type.ToDisplayString());
            return;
        }

        if (member.Value.Kind != JsonKind.Array)
        {
            context.Report(Diagnostics.WrongValue, member.Value.Span, "\"children\" is an array of elements");
            return;
        }

        foreach (var child in member.Value.Items)
        {
            Read(context, plan, child, element.Index);
        }
    }
}
