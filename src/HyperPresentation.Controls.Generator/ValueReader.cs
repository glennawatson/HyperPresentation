// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Globalization;
using System.Text.Json;
using HyperPresentation.Controls.Generator.Pooling;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator;

/// <summary>Turns a literal JSON value into C# for a property of a given type as it streams, or reports why it does not fit.</summary>
internal static class ValueReader
{
    /// <summary>The metadata name of a date.</summary>
    private const string DateOnlyName = "System.DateOnly";

    /// <summary>The metadata name of a time of day.</summary>
    private const string TimeOnlyName = "System.TimeOnly";

    /// <summary>The metadata name of a tree view's item.</summary>
    private const string TreeNodeName = $"{KnownSymbols.ElementsNamespace}TreeNode";

    /// <summary>The tree item member that holds its text.</summary>
    private const string TextKey = "text";

    /// <summary>The tree item member that holds the items under it.</summary>
    private const string ChildrenKey = "children";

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

    /// <summary>Gets the C# for a literal value as it streams.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="json">The stream, on the value's first token; left on its last.</param>
    /// <param name="type">The property's type.</param>
    /// <returns>The C#, or <see langword="null"/> when the value does not fit.</returns>
    internal static string? Literal(LayoutContext context, LayoutStream json, ITypeSymbol type)
    {
        var kind = json.Token;
        var span = json.Span;
        var code = Value(context, json, type);
        if (code is null)
        {
            context.Report(Diagnostics.WrongValue, span, $"A JSON {Describe(kind)} cannot be written into {type.ToDisplayString()}");
        }

        return code;
    }

    /// <summary>Gets the C# for a literal value already read off the stream, such as a command's parameter.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="value">The value.</param>
    /// <param name="type">The type it goes into.</param>
    /// <returns>The C#, or <see langword="null"/> when the value does not fit.</returns>
    internal static string? Literal(LayoutContext context, WrittenValue value, ITypeSymbol type)
    {
        var code = Scalar(context, value, Underlying(type));
        if (code is null)
        {
            context.Report(Diagnostics.WrongValue, value.Span, $"A JSON {Describe(value.Kind)} cannot be written into {type.ToDisplayString()}");
        }

        return code;
    }

    /// <summary>Gets whether a parsed floating point number can be written.</summary>
    /// <param name="parsed">Whether it parsed; a compiler on .NET Framework fails here for a number too large for the type.</param>
    /// <param name="number">The number; a newer compiler reads one too large for the type as infinity.</param>
    /// <returns>Whether the type holds it.</returns>
    internal static bool Fits(bool parsed, double number) => parsed && !double.IsInfinity(number);

    /// <summary>Gets the C# for a value as it streams, or <see langword="null"/>, reporting only a bad enum name.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="json">The stream, on the value's first token; left on its last.</param>
    /// <param name="type">The type it goes into.</param>
    /// <returns>The C#, or <see langword="null"/>.</returns>
    private static string? Value(LayoutContext context, LayoutStream json, ITypeSymbol type)
    {
        var target = Underlying(type);
        if (json.Token == JsonTokenType.StartArray && ItemOf(context, target) is { } item)
        {
            return List(context, json, item);
        }

        return json.Token == JsonTokenType.StartObject && target.ToDisplayString() == TreeNodeName ? TreeNode(context, json, target) : Scalar(context, json.Value(), target);
    }

    /// <summary>Gets the C# for a value that is no list or tree item.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="value">The value.</param>
    /// <param name="target">The type it goes into, not nullable.</param>
    /// <returns>The C#, or <see langword="null"/>.</returns>
    private static string? Scalar(LayoutContext context, WrittenValue value, ITypeSymbol target) =>
        target.TypeKind == TypeKind.Enum && value.IsString ? EnumValue(context, value, target) : Special(value, target.SpecialType) ?? Typed(value, target);

    /// <summary>Gets the C# for a value of a built-in type.</summary>
    /// <param name="value">The value.</param>
    /// <param name="type">The type.</param>
    /// <returns>The C#, or <see langword="null"/>.</returns>
    private static string? Special(WrittenValue value, SpecialType type) => type switch
    {
        SpecialType.System_String when value.IsString => Names.Literal(value.Text),
        SpecialType.System_Boolean when value.Kind is JsonTokenType.True or JsonTokenType.False => value.Text,
        SpecialType.System_UInt32 => Color(value),
        _ when value.Kind == JsonTokenType.Number => Number(value.Text, type),
        _ => null,
    };

    /// <summary>Gets the C# for a number, refusing one the type cannot hold, which would not compile.</summary>
    /// <param name="text">The number as written.</param>
    /// <param name="type">The type.</param>
    /// <returns>The C#, or <see langword="null"/>.</returns>
    private static string? Number(string text, SpecialType type) => type switch
    {
        SpecialType.System_Double when Fits(double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number), number) => Real(text),
        SpecialType.System_Single when Fits(float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number), number) => $"{text}f",
        SpecialType.System_Decimal when decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out _) => $"{text}m",
        SpecialType.System_Int32 when int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out _) => text,
        SpecialType.System_Int64 when long.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out _) => text,
        _ => null,
    };

    /// <summary>Gets the C# for a number a double holds: whole numbers too large for an integer literal need the suffix.</summary>
    /// <param name="text">The number as written.</param>
    /// <returns>The C#.</returns>
    private static string Real(string text) =>
        IsWhole(text) && !long.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out _) ? $"{text}d" : text;

    /// <summary>Gets the C# for a text of a type the layer knows: a date, a time or a tree item that is a leaf.</summary>
    /// <param name="value">The value.</param>
    /// <param name="type">The type.</param>
    /// <returns>The C#, or <see langword="null"/>.</returns>
    private static string? Typed(WrittenValue value, ITypeSymbol type)
    {
        if (!value.IsString)
        {
            return null;
        }

        var name = type.ToDisplayString();
        if (name == DateOnlyName || name == TimeOnlyName)
        {
            return DateOrTime(name, value.Text);
        }

        return name == TreeNodeName ? $"new {type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)}({Names.Literal(value.Text)})" : null;
    }

    /// <summary>Gets the C# for a list as it streams: an array of its items' type, each written as that type.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="json">The stream, on the array's start; left on its end.</param>
    /// <param name="item">The items' type.</param>
    /// <returns>The C#, or <see langword="null"/> when an item does not fit.</returns>
    private static string? List(LayoutContext context, LayoutStream json, ITypeSymbol item)
    {
        using var code = new PooledStringBuilder();
        _ = code.Append("new ").Append(item.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)).Append("[] { ");
        while (json.NextItem())
        {
            if (Value(context, json, item) is not { } value)
            {
                json.SkipItems();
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

    /// <summary>Gets the C# for a tree item written as an object with its text and children, as it streams.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="json">The stream, on the object's start; left on its end.</param>
    /// <param name="type">The tree item's type.</param>
    /// <returns>The C#, or <see langword="null"/>.</returns>
    private static string? TreeNode(LayoutContext context, LayoutStream json, ITypeSymbol type)
    {
        WrittenValue? text = null;
        var children = string.Empty;
        var fits = true;
        while (json.NextMember())
        {
            var isText = json.Is(TextKey);
            var isChildren = !isText && json.Is(ChildrenKey);
            _ = json.Read();
            if (isChildren)
            {
                var list = json.Token == JsonTokenType.StartArray ? List(context, json, type) : null;
                json.Skip();
                fits &= list is not null;
                children = list ?? string.Empty;
                continue;
            }

            var value = json.Value();
            text = isText ? value : text;
        }

        if (text is not { IsString: true } written || !fits)
        {
            return null;
        }

        var full = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        return children.Length == 0 ? $"new {full}({Names.Literal(written.Text)})" : $"new {full}({Names.Literal(written.Text)}, {children})";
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
    /// <param name="value">The value.</param>
    /// <returns>The C#, or <see langword="null"/>.</returns>
    private static string? Color(WrittenValue value) => value.Kind switch
    {
        JsonTokenType.Number when IsWhole(value.Text) && uint.TryParse(value.Text, NumberStyles.None, CultureInfo.InvariantCulture, out var number) => $"{number}u",
        JsonTokenType.String => HexColor(value.Text),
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
    /// <param name="value">The value.</param>
    /// <param name="type">The enum.</param>
    /// <returns>The C#, or <see langword="null"/> after reporting an unknown name.</returns>
    private static string? EnumValue(LayoutContext context, WrittenValue value, ITypeSymbol type)
    {
        // An enum's only member that is not one of its values is value__, which a name made Pascal case never matches.
        var name = Names.Pascal(value.Text);
        if (!type.GetMembers(name).IsEmpty)
        {
            return $"{type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)}.{name}";
        }

        context.Report(Diagnostics.UnknownEnumMember, value.Span, value.Text, type.ToDisplayString());
        return null;
    }

    /// <summary>Gets whether a JSON number is whole.</summary>
    /// <param name="digits">The number's text.</param>
    /// <returns><see langword="true"/> when it has no fraction or exponent.</returns>
    private static bool IsWhole(string digits) => digits.IndexOf('.') < 0 && digits.IndexOf('e') < 0 && digits.IndexOf('E') < 0;

    /// <summary>Names a JSON value's kind for a message.</summary>
    /// <param name="kind">The value's first token.</param>
    /// <returns>The kind's name.</returns>
    private static string Describe(JsonTokenType kind) => kind switch
    {
        JsonTokenType.StartObject => "object",
        JsonTokenType.StartArray => "array",
        JsonTokenType.String => "string",
        JsonTokenType.Number => "number",
        JsonTokenType.True or JsonTokenType.False => "true or false",
        _ => "null",
    };
}
