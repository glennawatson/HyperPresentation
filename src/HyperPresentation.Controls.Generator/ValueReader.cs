// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Globalization;
using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Generator.Json;
using HyperPresentation.Controls.Generator.Pooling;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator;

/// <summary>Turns a literal JSON value into C# for a property of a given type, or reports why it does not fit.</summary>
internal static class ValueReader
{
    /// <summary>The metadata name of a date.</summary>
    private const string DateOnlyName = "System.DateOnly";

    /// <summary>The metadata name of a time of day.</summary>
    private const string TimeOnlyName = "System.TimeOnly";

    /// <summary>The metadata name of a tree view's item.</summary>
    private const string TreeNodeName = $"{KnownSymbols.ElementsNamespace}TreeNode";

    /// <summary>The length of an ISO date, such as 2026-03-15.</summary>
    private const int IsoDateLength = 10;

    /// <summary>The hex digits of a colour with no alpha, such as #3D6FB6.</summary>
    private const int RgbDigits = 6;

    /// <summary>The hex digits of a colour with alpha, such as #FF3D6FB6.</summary>
    private const int ArgbDigits = 8;

    /// <summary>The number of decimal digits, where hex letters start counting.</summary>
    private const int DecimalDigits = 10;

    /// <summary>The alpha of an opaque colour.</summary>
    private const uint Opaque = 0xFF000000;

    /// <summary>The name of each JSON value kind for a message, in the order of <see cref="JsonKind"/>.</summary>
    private static readonly string[] KindNames = ["object", "array", "string", "number", "true or false", "true or false", "null"];

    /// <summary>Gets the C# for a literal value.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="node">The value.</param>
    /// <param name="type">The property's type.</param>
    /// <returns>The C#, or <see langword="null"/> when the value does not fit.</returns>
    internal static string? Literal(LayoutContext context, JsonNode node, ITypeSymbol type)
    {
        var code = Value(context, node, type);
        if (code is null)
        {
            context.Report(Diagnostics.WrongValue, node.Span, $"A JSON {Describe(node)} cannot be written into {type.ToDisplayString()}");
        }

        return code;
    }

    /// <summary>Gets the C# for a value, or <see langword="null"/>, reporting only a bad enum name.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="node">The value.</param>
    /// <param name="type">The type it goes into.</param>
    /// <returns>The C#, or <see langword="null"/>.</returns>
    private static string? Value(LayoutContext context, JsonNode node, ITypeSymbol type)
    {
        var target = Underlying(type);
        return target.TypeKind == TypeKind.Enum && node.Kind == JsonKind.String ? EnumValue(context, node, target) : Special(node, target.SpecialType) ?? Typed(context, node, target);
    }

    /// <summary>Gets the C# for a value of a built-in type.</summary>
    /// <param name="node">The value.</param>
    /// <param name="type">The type.</param>
    /// <returns>The C#, or <see langword="null"/>.</returns>
    private static string? Special(JsonNode node, SpecialType type) => type switch
    {
        SpecialType.System_String when node.Kind == JsonKind.String => Names.Literal(node.Text),
        SpecialType.System_Boolean when node.Kind is JsonKind.True or JsonKind.False => node.Kind == JsonKind.True ? "true" : "false",
        SpecialType.System_Double when node.Kind == JsonKind.Number => node.Text,
        SpecialType.System_Single when node.Kind == JsonKind.Number => $"{node.Text}f",
        SpecialType.System_Decimal when node.Kind == JsonKind.Number => $"{node.Text}m",
        SpecialType.System_Int32 or SpecialType.System_Int64 when node.Kind == JsonKind.Number && IsWhole(node.Text) => node.Text,
        SpecialType.System_UInt32 => Color(node),
        _ => null,
    };

    /// <summary>Gets the C# for a value of a type the layer knows: a date, a tree item, or a list of any value it can write.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="node">The value.</param>
    /// <param name="type">The type.</param>
    /// <returns>The C#, or <see langword="null"/>.</returns>
    private static string? Typed(LayoutContext context, JsonNode node, ITypeSymbol type)
    {
        var name = type.ToDisplayString();
        if (name == DateOnlyName || name == TimeOnlyName)
        {
            return node.Kind == JsonKind.String ? DateOrTime(name, node.Text) : null;
        }

        if (name == TreeNodeName)
        {
            return TreeNode(context, node, type);
        }

        return node.Kind == JsonKind.Array && ItemOf(context, type) is { } item ? List(context, node, item) : null;
    }

    /// <summary>Gets the C# for a list: an array of its items' type, each written as that type.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="node">The array.</param>
    /// <param name="item">The items' type.</param>
    /// <returns>The C#, or <see langword="null"/> when an item does not fit.</returns>
    private static string? List(LayoutContext context, JsonNode node, ITypeSymbol item)
    {
        using var code = new PooledStringBuilder();
        _ = code.Append("new ").Append(item.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)).Append("[] { ");
        foreach (var each in node.Items)
        {
            if (Value(context, each, item) is not { } value)
            {
                return null;
            }

            _ = code.Append(value).Append(", ");
        }

        return code.Append('}').ToString();
    }

    /// <summary>Gets the type of a list's items, when an array of them converts to the list's type.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="type">The list's type.</param>
    /// <returns>The items' type, or <see langword="null"/> for a type that is not a list.</returns>
    private static ITypeSymbol? ItemOf(LayoutContext context, ITypeSymbol type)
    {
        var item = type switch
        {
            IArrayTypeSymbol array => array.ElementType,
            INamedTypeSymbol { IsGenericType: true, TypeArguments.Length: 1 } named => named.TypeArguments[0],
            _ => null,
        };

        return item is not null && context.Symbols.Converts(context.Symbols.Compilation.CreateArrayTypeSymbol(item), type) ? item : null;
    }

    /// <summary>Gets the C# for a tree item: a string for a leaf, or an object with its text and children.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="node">The value.</param>
    /// <param name="type">The tree item's type.</param>
    /// <returns>The C#, or <see langword="null"/>.</returns>
    private static string? TreeNode(LayoutContext context, JsonNode node, ITypeSymbol type)
    {
        var full = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        if (node.Kind == JsonKind.String)
        {
            return $"new {full}({Names.Literal(node.Text)})";
        }

        if (node.Kind != JsonKind.Object || node.Member("text") is not { Value.Kind: JsonKind.String } text)
        {
            return null;
        }

        if (node.Member("children") is not { } children)
        {
            return $"new {full}({Names.Literal(text.Value.Text)})";
        }

        var list = children.Value.Kind == JsonKind.Array ? List(context, children.Value, type) : null;
        return list is null ? null : $"new {full}({Names.Literal(text.Value.Text)}, {list})";
    }

    /// <summary>Gets the C# for a date written as an ISO date, or a time written as 24 hour hours and minutes.</summary>
    /// <param name="name">The type's metadata name.</param>
    /// <param name="text">The text.</param>
    /// <returns>The C#, or <see langword="null"/>.</returns>
    private static string? DateOrTime(string name, string text) => name == DateOnlyName ? Date(text) : Time(text);

    /// <summary>Gets the C# for a time written as 24 hour hours and minutes, such as 14:30.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The C#, or <see langword="null"/> for text that is not a real time.</returns>
    private static string? Time(string text)
    {
        var time = default(DateTime);
        var parsed = DateTime.TryParseExact(text, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out time);
        return parsed ? $"new global::{TimeOnlyName}({time.Hour}, {time.Minute})" : null;
    }

    /// <summary>Gets the C# for a date written as an ISO date, such as 2026-03-15.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The C#, or <see langword="null"/> for text that is not a real date.</returns>
    private static string? Date(string text)
    {
        var date = default(DateTime);
        var parsed = text.Length == IsoDateLength && DateTime.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
        return parsed ? $"new global::{DateOnlyName}({date.Year}, {date.Month}, {date.Day})" : null;
    }

    /// <summary>Gets the C# for a colour: a whole number, or a hex code such as #3D6FB6 or #FF3D6FB6.</summary>
    /// <param name="node">The value.</param>
    /// <returns>The C#, or <see langword="null"/>.</returns>
    private static string? Color(JsonNode node) => node.Kind switch
    {
        JsonKind.Number when IsWhole(node.Text) && uint.TryParse(node.Text, NumberStyles.None, CultureInfo.InvariantCulture, out var number) => $"{number}u",
        JsonKind.String => HexColor(node.Text),
        _ => null,
    };

    /// <summary>Gets the C# for a colour written as a hex code, such as #3D6FB6, opaque, or #FF3D6FB6 with its alpha.</summary>
    /// <param name="text">The code.</param>
    /// <returns>The C#, or <see langword="null"/> for text that is not a code.</returns>
    private static string? HexColor(string text)
    {
        var digits = text.Length - 1;
        if (digits is not (RgbDigits or ArgbDigits) || text[0] != '#')
        {
            return null;
        }

        var argb = 0U;
        for (var i = 1; i < text.Length; i++)
        {
            var digit = HexDigit(text[i]);
            if (digit < 0)
            {
                return null;
            }

            argb = (argb << (1 + 1 + 1 + 1)) | (uint)digit;
        }

        var color = digits == RgbDigits ? argb | Opaque : argb;
        return $"0x{color.ToString("X8", CultureInfo.InvariantCulture)}u";
    }

    /// <summary>Gets a hex digit's value.</summary>
    /// <param name="character">The digit.</param>
    /// <returns>The value, or -1 for a character that is not a hex digit.</returns>
    private static int HexDigit(char character) => character switch
    {
        >= '0' and <= '9' => character - '0',
        >= 'a' and <= 'f' => character - 'a' + DecimalDigits,
        >= 'A' and <= 'F' => character - 'A' + DecimalDigits,
        _ => -1,
    };

    /// <summary>Gets the type a nullable value type holds, or the type itself.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The underlying type.</returns>
    private static ITypeSymbol Underlying(ITypeSymbol type) =>
        type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable ? nullable.TypeArguments[0] : type.WithNullableAnnotation(NullableAnnotation.NotAnnotated);

    /// <summary>Gets the C# for an enum member written by name, in any casing.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="node">The value.</param>
    /// <param name="type">The enum.</param>
    /// <returns>The C#, or <see langword="null"/> after reporting an unknown name.</returns>
    private static string? EnumValue(LayoutContext context, JsonNode node, ITypeSymbol type)
    {
        // An enum's only member that is not one of its values is value__, which a name made Pascal case never matches.
        var name = Names.Pascal(node.Text);
        if (!type.GetMembers(name).IsEmpty)
        {
            return $"{type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)}.{name}";
        }

        context.Report(Diagnostics.UnknownEnumMember, node.Span, node.Text, type.ToDisplayString());
        return null;
    }

    /// <summary>Gets whether a JSON number is whole.</summary>
    /// <param name="digits">The number's text.</param>
    /// <returns><see langword="true"/> when it has no fraction or exponent.</returns>
    private static bool IsWhole(string digits) => digits.IndexOf('.') < 0 && digits.IndexOf('e') < 0 && digits.IndexOf('E') < 0;

    /// <summary>Names a JSON value's kind for a message.</summary>
    /// <param name="node">The value.</param>
    /// <returns>The kind's name.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static string Describe(JsonNode node) => KindNames[(int)node.Kind];
}
