// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Builds the element reference page: each element with its description and members, and what each member takes.</summary>
internal static class LayoutElementReference
{
    /// <summary>Builds the page.</summary>
    /// <returns>The page as Markdown, with a final line break.</returns>
    internal static string Build()
    {
        var docs = LayoutDocumentation.Load();
        var text = new StringBuilder()
            .Append("# Layout elements\n\n")
            .Append("Every element a `*.ui.json` layout can name, with the members it can set, bind or wire. ")
            .Append("A test writes this page from the element types, so it always matches them; see [layouts](layouts.md) for how values, bindings and signals are written.\n");
        foreach (var element in LayoutElements.All())
        {
            _ = text.Append("\n## ").Append(element.Type.Name).Append("\n\n").Append(docs.Of(element.Type)).Append('\n');
            Extras(text, element);
            _ = text.Append("\n| Member | Takes | Description |\n| --- | --- | --- |\n");
            foreach (var member in element.Members)
            {
                _ = text.Append("| `").Append(member.Name).Append("` | ").Append(Takes(member)).Append(LayoutLimits.Words(member.Property)).Append(" | ")
                    .Append(LayoutLimits.Description(member.Property, docs.Of(element.Type, member.Property)).Replace("|", "\\|", StringComparison.Ordinal)).Append(" |\n");
            }
        }

        return text.ToString();
    }

    /// <summary>Writes the members of the layout format an element takes besides its properties.</summary>
    /// <param name="text">The page.</param>
    /// <param name="element">The element.</param>
    private static void Extras(StringBuilder text, LayoutElement element)
    {
        var symbols = element.Symbols;
        _ = text.Append("\n`contextMenu`: ").Append(LayoutSentences.ContextMenu).Append('\n');
        if (symbols.TakesChildren(element.Type))
        {
            _ = text.Append("\n`children`: ").Append(LayoutSentences.Children).Append('\n')
                .Append("\n`itemViews`, `contentView`: ").Append(LayoutSentences.Views).Append('\n');
        }

        if (symbols.ShowsTree(element.Type))
        {
            _ = text.Append("\n`itemTree`: ").Append(LayoutSentences.ItemTree).Append('\n');
        }

        if (symbols.ShowsRows(element.Type))
        {
            _ = text.Append("\n`itemList`: ").Append(symbols.OpensRows(element.Type) ? LayoutSentences.ItemList : LayoutSentences.ItemChoices).Append('\n');
        }

        if (symbols.ShowsCells(element.Type) || symbols.ShowsTiles(element.Type))
        {
            _ = text.Append("\n`itemList`: ").Append(symbols.ShowsCells(element.Type) ? LayoutSentences.ItemCells : LayoutSentences.ItemTiles).Append('\n');
        }

        if (MemberReader.FindProperty(element.Type, IconReader.NameProperty) is not null)
        {
            _ = text.Append("\n`iconSource`: ").Append(LayoutSentences.IconSource).Append('\n');
        }
    }

    /// <summary>Says in words what a member takes.</summary>
    /// <param name="member">The member.</param>
    /// <returns>The words.</returns>
    private static string Takes(LayoutMember member)
    {
        if (member.Signal is { } signal)
        {
            return $"signal of {Named(signal)}";
        }

        var type = member.Property.Type;
        var plain = type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable ? nullable.TypeArguments[0] : type;
        return plain.TypeKind == TypeKind.Enum ? OneOf(plain) : Words(LiteralShapes.ShapeOf(type, LiteralShapes.IsColor(member.Property)), plain);
    }

    /// <summary>Lists an enum's names.</summary>
    /// <param name="type">The enum.</param>
    /// <returns>The names, saying when several can be combined.</returns>
    private static string OneOf(ITypeSymbol type)
    {
        var names = string.Join(", ", type.GetMembers().OfType<IFieldSymbol>().Where(static field => field.HasConstantValue).Select(static field => $"`{Names.Camel(field.Name)}`"));
        return LayoutSchema.IsFlags(type) ? $"{names}; several separated by commas" : names;
    }

    /// <summary>Says in words what a shape takes.</summary>
    /// <param name="shape">The shape's name.</param>
    /// <param name="type">The type.</param>
    /// <returns>The words.</returns>
    private static string Words(string shape, ITypeSymbol type) => shape switch
    {
        "text" => "text",
        "flag" => "true or false",
        "number" => "number",
        "integer" => "whole number",
        "color" => "colour",
        "date" => "ISO date",
        "time" => "time, such as 14:30",
        "object" => $"{Named(type)} as an object of its members, or as text where it reads itself from text",
        "binding" => $"binding to {Named(type)}",
        _ => $"list of {Words(shape[..^"[]".Length], LiteralShapes.ItemOf(type) ?? type)}",
    };

    /// <summary>Gets a type's name as C# writes it, without namespaces.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The name.</returns>
    private static string Named(ITypeSymbol type) =>
        type.WithNullableAnnotation(NullableAnnotation.NotAnnotated).ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat).Replace("|", "\\|", StringComparison.Ordinal);
}
