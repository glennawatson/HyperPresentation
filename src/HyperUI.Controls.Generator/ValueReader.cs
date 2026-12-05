// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using HyperUI.Controls.Generator.Json;
using Microsoft.CodeAnalysis;

namespace HyperUI.Controls.Generator;

/// <summary>Turns a literal JSON value into C# for a property of a given type, or reports why it does not fit.</summary>
internal static class ValueReader
{
    /// <summary>Gets the C# for a literal value.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="node">The value.</param>
    /// <param name="type">The property's type.</param>
    /// <returns>The C#, or <see langword="null"/> when the value does not fit.</returns>
    internal static string? Literal(LayoutContext context, JsonNode node, ITypeSymbol type)
    {
        if (type.TypeKind == TypeKind.Enum && node.Kind == JsonKind.String)
        {
            return EnumValue(context, node, type);
        }

        var code = Special(node, type.SpecialType) ?? StringList(context, node, type);
        if (code is null)
        {
            context.Report(Diagnostics.WrongValue, node.Span, $"A JSON {Describe(node)} cannot be written into {type.ToDisplayString()}");
        }

        return code;
    }

    /// <summary>Gets the C# for a value of a built-in type.</summary>
    /// <param name="node">The value.</param>
    /// <param name="type">The type.</param>
    /// <returns>The C#, or <see langword="null"/> when it does not fit.</returns>
    private static string? Special(JsonNode node, SpecialType type) => type switch
    {
        SpecialType.System_String when node.Kind == JsonKind.String => Names.Literal(node.Text),
        SpecialType.System_Boolean when node.Kind is JsonKind.True or JsonKind.False => node.Kind == JsonKind.True ? "true" : "false",
        SpecialType.System_Double when node.Kind == JsonKind.Number => node.Text,
        SpecialType.System_Single when node.Kind == JsonKind.Number => $"{node.Text}f",
        SpecialType.System_Decimal when node.Kind == JsonKind.Number => $"{node.Text}m",
        SpecialType.System_Int32 or SpecialType.System_Int64 when node.Kind == JsonKind.Number && IsWhole(node.Text) => node.Text,
        _ => null,
    };

    /// <summary>Gets the C# for an enum member written by name.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="node">The value.</param>
    /// <param name="type">The enum type.</param>
    /// <returns>The C#, or <see langword="null"/> when the name is not a member.</returns>
    private static string? EnumValue(LayoutContext context, JsonNode node, ITypeSymbol type)
    {
        var name = Names.Pascal(node.Text);
        foreach (var member in type.GetMembers(name))
        {
            if (member is IFieldSymbol { HasConstantValue: true })
            {
                return $"{type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)}.{name}";
            }
        }

        context.Report(Diagnostics.UnknownEnumMember, node.Span, node.Text, type.ToDisplayString());
        return null;
    }

    /// <summary>Gets the C# for an array of strings, for a property a string array converts to.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="node">The value.</param>
    /// <param name="type">The type.</param>
    /// <returns>The C#, or <see langword="null"/> when it does not fit.</returns>
    private static string? StringList(LayoutContext context, JsonNode node, ITypeSymbol type)
    {
        if (node.Kind != JsonKind.Array || !context.Symbols.Converts(context.Symbols.StringArray, type))
        {
            return null;
        }

        var code = new StringBuilder("new string[] { ");
        foreach (var item in node.Items)
        {
            if (item.Kind != JsonKind.String)
            {
                return null;
            }

            _ = code.Append(Names.Literal(item.Text)).Append(", ");
        }

        return code.Append('}').ToString();
    }

    /// <summary>Gets whether a number is written without a fraction or exponent.</summary>
    /// <param name="digits">The number as written.</param>
    /// <returns><see langword="true"/> when it is whole.</returns>
    private static bool IsWhole(string digits) => digits.IndexOf('.') < 0 && digits.IndexOf('e') < 0 && digits.IndexOf('E') < 0;

    /// <summary>Names the kind of a JSON value for a message.</summary>
    /// <param name="node">The value.</param>
    /// <returns>The name.</returns>
    private static string Describe(JsonNode node) => node.Kind switch
    {
        JsonKind.Object => "object",
        JsonKind.Array => "array",
        JsonKind.String => "string",
        JsonKind.Number => "number",
        JsonKind.Null => "null",
        _ => "true or false",
    };
}
