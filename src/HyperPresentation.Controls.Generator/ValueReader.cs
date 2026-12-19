// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using HyperPresentation.Controls.Generator.Pooling;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

namespace HyperPresentation.Controls.Generator;

/// <summary>Turns a literal JSON value into C# for a property of a given type as it streams, or reports why it does not fit.</summary>
internal static class ValueReader
{
    /// <summary>The C# of a JSON <c>null</c>.</summary>
    internal const string NullCode = "null";

    /// <summary>The metadata name of a date.</summary>
    private const string DateOnlyName = "System.DateOnly";

    /// <summary>The metadata name of a time of day.</summary>
    private const string TimeOnlyName = "System.TimeOnly";

    /// <summary>The length of an ISO date, such as 2026-03-15.</summary>
    private const int IsoDateLength = 10;

    /// <summary>The hex digits of a colour with no alpha, such as #3D6FB6.</summary>
    private const int RgbDigits = 6;

    /// <summary>The hex digits of a colour with alpha, such as #FF3D6FB6.</summary>
    private const int ArgbDigits = 8;

    /// <summary>The number of decimal digits, where hex letters start counting.</summary>
    private const int DecimalDigits = 10;

    /// <summary>The bits one hex digit holds.</summary>
    private const int BitsPerHexDigit = 4;

    /// <summary>The alpha of an opaque colour.</summary>
    private const uint Opaque = 0xFF000000;

    /// <summary>Gets the C# for a literal value as it streams.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="json">The stream, on the value's first token; left on its last.</param>
    /// <param name="type">The property's type.</param>
    /// <param name="color">Whether the property holds colours, which a <see cref="uint"/> is written as hex codes for.</param>
    /// <returns>The C#, or <see langword="null"/> when the value does not fit.</returns>
    internal static string? Literal(LayoutContext context, LayoutStream json, ITypeSymbol type, bool color)
    {
        var kind = json.Token;
        var span = json.Span;
        var code = Value(context, json, type, color);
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
    /// <param name="color">Whether the value may be a colour, which a <see cref="uint"/> is written as hex codes for.</param>
    /// <returns>The C#, or <see langword="null"/> when the value does not fit.</returns>
    internal static string? Literal(LayoutContext context, WrittenValue value, ITypeSymbol type, bool color)
    {
        var code = Scalar(context, value, Underlying(type), color);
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
    /// <param name="color">Whether the value goes into a colour.</param>
    /// <returns>The C#, or <see langword="null"/>.</returns>
    private static string? Value(LayoutContext context, LayoutStream json, ITypeSymbol type, bool color)
    {
        if (json.Token == JsonTokenType.Null)
        {
            return TakesNull(type) ? NullCode : null;
        }

        var target = Underlying(type);
        if (json.Token == JsonTokenType.StartArray && LiteralShapes.ItemOf(target) is { } item)
        {
            return List(context, json, item, color);
        }

        if (json.Token != JsonTokenType.StartObject)
        {
            return Scalar(context, json.Value(), target, color);
        }

        if (LiteralShapes.FullConstructor(target) is { } constructor)
        {
            return Constructed(context, json, target, constructor);
        }

        return LiteralShapes.SettableMembers(target) is { } members ? Initialized(context, json, target, members) : Scalar(context, json.Value(), target, color);
    }

    /// <summary>
    /// Gets the C# for a JSON object written as the settable properties of a type made with no arguments, its members named after the
    /// properties, in any casing of the first letter, as it streams. A property left out keeps the value the type gives it.
    /// </summary>
    /// <param name="context">The reading.</param>
    /// <param name="json">The stream, on the object's start; left on its end.</param>
    /// <param name="type">The type, not nullable.</param>
    /// <param name="members">The properties the type lets an object set.</param>
    /// <returns>The C#, or <see langword="null"/> after reporting what does not fit.</returns>
    private static string? Initialized(LayoutContext context, LayoutStream json, ITypeSymbol type, IPropertySymbol[] members)
    {
        var given = new HashSet<string>(StringComparer.Ordinal);
        using var assignments = new PooledStringBuilder();
        var fits = true;
        while (json.NextMember())
        {
            var span = json.Span;
            var name = json.Text();
            _ = json.Read();
            var property = PropertyOf(members, name);
            if (property is null)
            {
                context.Report(Diagnostics.WrongValue, span, $"'{name}' is not a member of {type.ToDisplayString()}; it has: {MemberNames(members)}");
                json.Skip();
                fits = false;
                continue;
            }

            if (!given.Add(property.Name))
            {
                context.Report(Diagnostics.WrongValue, span, $"'{name}' is written twice");
                json.Skip();
                fits = false;
                continue;
            }

            var written = LayoutRules.Capture(json);
            if (Value(context, json, property.Type, LiteralShapes.IsColor(property)) is not { } code)
            {
                context.Report(Diagnostics.WrongValue, span, $"'{name}' does not fit {property.Type.ToDisplayString()}");
                fits = false;
                continue;
            }

            _ = LayoutRules.Check(context, property, property.Type, name, written);

            _ = assignments.Append(ArgumentName(property.Name)).Append(" = ").Append(code).Append(", ");
        }

        var full = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        return fits ? $"new {full} {{ {assignments}}}" : null;
    }

    /// <summary>Gets the property a member name stands for.</summary>
    /// <param name="members">The properties.</param>
    /// <param name="name">The member's name, in any casing of its first letter.</param>
    /// <returns>The property, or <see langword="null"/>.</returns>
    private static IPropertySymbol? PropertyOf(IPropertySymbol[] members, string name)
    {
        foreach (var property in members)
        {
            if (Names.Pascal(property.Name) == Names.Pascal(name))
            {
                return property;
            }
        }

        return null;
    }

    /// <summary>Lists the members an object for a settable type can have, in camel case.</summary>
    /// <param name="members">The properties.</param>
    /// <returns>The names, joined by commas.</returns>
    private static string MemberNames(IPropertySymbol[] members)
    {
        var names = new string[members.Length];
        for (var i = 0; i < names.Length; i++)
        {
            names[i] = Names.Camel(members[i].Name);
        }

        return string.Join(", ", names);
    }

    /// <summary>Gets the C# for a value that is no list or object.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="value">The value.</param>
    /// <param name="target">The type it goes into, not nullable.</param>
    /// <param name="color">Whether the value goes into a colour.</param>
    /// <returns>The C#, or <see langword="null"/>.</returns>
    private static string? Scalar(LayoutContext context, WrittenValue value, ITypeSymbol target, bool color) =>
        target.TypeKind == TypeKind.Enum && value.IsString ? EnumValue(context, value, target) : Special(value, target.SpecialType, color) ?? Typed(value, target);

    /// <summary>Gets the C# for a value of a built-in type.</summary>
    /// <param name="value">The value.</param>
    /// <param name="type">The type.</param>
    /// <param name="color">Whether the value goes into a colour.</param>
    /// <returns>The C#, or <see langword="null"/>.</returns>
    private static string? Special(WrittenValue value, SpecialType type, bool color) => type switch
    {
        SpecialType.System_String when value.IsString => Names.Literal(value.Text),
        SpecialType.System_Boolean when value.Kind is JsonTokenType.True or JsonTokenType.False => value.Text,
        SpecialType.System_UInt32 when color => Color(value),
        SpecialType.System_Double when value.IsString => Unbounded(value.Text, "double"),
        SpecialType.System_Single when value.IsString => Unbounded(value.Text, "float"),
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
        SpecialType.System_Byte when byte.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out _) => text,
        SpecialType.System_Int32 when int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out _) => text,
        SpecialType.System_Int64 when long.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out _) => text,
        SpecialType.System_UInt32 when IsWhole(text) && uint.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out _) => $"{text}u",
        _ => null,
    };

    /// <summary>Gets the C# for a value JSON has no number for, written as text.</summary>
    /// <param name="text">The text.</param>
    /// <param name="keyword">The C# keyword of the type.</param>
    /// <returns>The C#, or <see langword="null"/> for any other text.</returns>
    private static string? Unbounded(string text, string keyword) => text switch
    {
        "NaN" => $"{keyword}.NaN",
        "Infinity" => $"{keyword}.PositiveInfinity",
        "-Infinity" => $"{keyword}.NegativeInfinity",
        _ => null,
    };

    /// <summary>Gets whether a type takes <c>null</c>: a nullable value type, or a reference type not declared as never null.</summary>
    /// <param name="type">The type.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    private static bool TakesNull(ITypeSymbol type) =>
        type.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T || (type.IsReferenceType && type.NullableAnnotation != NullableAnnotation.NotAnnotated);

    /// <summary>Gets the C# for a number a double holds: whole numbers too large for an integer literal need the suffix.</summary>
    /// <param name="text">The number as written.</param>
    /// <returns>The C#.</returns>
    private static string Real(string text) =>
        IsWhole(text) && !long.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out _) ? $"{text}d" : text;

    /// <summary>
    /// Gets the C# for a text written for a type that is no built-in type: a date or a time, checked as it builds; or any type that
    /// reads itself from text, with a public static <c>Parse</c> method or a public constructor that takes one string.
    /// </summary>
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

        if (type is not INamedTypeSymbol named || LiteralShapes.TextReader(named) is not { } reader)
        {
            return null;
        }

        var full = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        return reader.MethodKind == MethodKind.Constructor ? $"new {full}({Names.Literal(value.Text)})" : $"{full}.{reader.Name}({Names.Literal(value.Text)})";
    }

    /// <summary>
    /// Gets the C# for a JSON object written as a type's fullest public constructor, its members named after the constructor's
    /// parameters, in any casing, as it streams. A parameter left out takes its default, an empty list, or null where it can be.
    /// </summary>
    /// <param name="context">The reading.</param>
    /// <param name="json">The stream, on the object's start; left on its end.</param>
    /// <param name="type">The type, not nullable.</param>
    /// <param name="constructor">The constructor.</param>
    /// <returns>The C#, or <see langword="null"/> after reporting what does not fit.</returns>
    private static string? Constructed(LayoutContext context, LayoutStream json, ITypeSymbol type, IMethodSymbol constructor)
    {
        var start = json.Span;
        var given = new HashSet<string>(StringComparer.Ordinal);
        using var arguments = new PooledStringBuilder();
        var fits = true;
        while (json.NextMember())
        {
            var span = json.Span;
            var name = json.Text();
            _ = json.Read();
            if (ParameterOf(constructor, name) is not { } parameter)
            {
                context.Report(Diagnostics.WrongValue, span, $"'{name}' is not a member of {type.ToDisplayString()}; it has: {ParameterNames(constructor)}");
                json.Skip();
                fits = false;
                continue;
            }

            if (!given.Add(parameter.Name))
            {
                context.Report(Diagnostics.WrongValue, span, $"'{name}' is written twice");
                json.Skip();
                fits = false;
                continue;
            }

            var written = LayoutRules.Capture(json);
            if (Value(context, json, parameter.Type, LiteralShapes.IsColor(parameter)) is not { } code)
            {
                context.Report(Diagnostics.WrongValue, span, $"'{name}' does not fit {parameter.Type.ToDisplayString()}");
                fits = false;
                continue;
            }

            CheckArgument(context, type, parameter, name, written);

            _ = arguments.Append(ArgumentName(parameter.Name)).Append(": ").Append(code).Append(", ");
        }

        foreach (var parameter in constructor.Parameters)
        {
            fits &= given.Contains(parameter.Name) || LeftOut(context, parameter, arguments, type, start);
        }

        return fits ? $"new {type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)}({Trimmed(arguments)})" : null;
    }

    /// <summary>
    /// Holds a constructor's argument to the limits on the parameter and on the property of the same name, where a record's
    /// attributes often are.
    /// </summary>
    /// <param name="context">The reading.</param>
    /// <param name="type">The type being made.</param>
    /// <param name="parameter">The parameter.</param>
    /// <param name="name">The member's name in the file.</param>
    /// <param name="written">The value.</param>
    private static void CheckArgument(LayoutContext context, ITypeSymbol type, IParameterSymbol parameter, string name, WrittenValue written)
    {
        _ = LayoutRules.Check(context, parameter, parameter.Type, name, written);
        if (MemberReader.FindProperty(type, Names.Pascal(parameter.Name)) is { } property)
        {
            _ = LayoutRules.Check(context, property, parameter.Type, name, written);
        }
    }

    /// <summary>Writes what a parameter that the object leaves out is given, or reports that it needs a value.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="parameter">The parameter.</param>
    /// <param name="arguments">The arguments so far.</param>
    /// <param name="type">The type being made.</param>
    /// <param name="start">Where the object starts.</param>
    /// <returns><see langword="true"/> when the parameter has what to take.</returns>
    private static bool LeftOut(LayoutContext context, IParameterSymbol parameter, PooledStringBuilder arguments, ITypeSymbol type, TextSpan start)
    {
        if (parameter.HasExplicitDefaultValue)
        {
            return true;
        }

        var kind = parameter.Type;
        string? filler = null;
        if (LiteralShapes.ItemOf(Underlying(kind)) is not null)
        {
            filler = "[]";
        }
        else if (kind.IsValueType && kind.OriginalDefinition.SpecialType != SpecialType.System_Nullable_T)
        {
            filler = "default";
        }
        else if ((!kind.IsValueType && kind.NullableAnnotation != NullableAnnotation.NotAnnotated) || kind.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T)
        {
            filler = "null";
        }

        if (filler is null)
        {
            context.Report(Diagnostics.WrongValue, start, $"{type.ToDisplayString()} needs '{Names.Camel(parameter.Name)}'");
            return false;
        }

        _ = arguments.Append(ArgumentName(parameter.Name)).Append(": ").Append(filler).Append(", ");
        return true;
    }

    /// <summary>Gets the arguments without the comma and space after the last.</summary>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The text.</returns>
    private static string Trimmed(PooledStringBuilder arguments)
    {
        // The constructor has at least one parameter and each one appended its argument, so the text is never empty.
        var text = arguments.ToString();
        return text.Substring(0, text.Length - ", ".Length);
    }

    /// <summary>Gets the parameter a member name stands for.</summary>
    /// <param name="constructor">The constructor.</param>
    /// <param name="name">The member's name, in any casing of its first letter.</param>
    /// <returns>The parameter, or <see langword="null"/>.</returns>
    private static IParameterSymbol? ParameterOf(IMethodSymbol constructor, string name)
    {
        foreach (var parameter in constructor.Parameters)
        {
            if (Names.Pascal(parameter.Name) == Names.Pascal(name))
            {
                return parameter;
            }
        }

        return null;
    }

    /// <summary>Lists the members an object for a constructor can have, in camel case.</summary>
    /// <param name="constructor">The constructor.</param>
    /// <returns>The names, joined by commas.</returns>
    private static string ParameterNames(IMethodSymbol constructor)
    {
        var names = new string[constructor.Parameters.Length];
        for (var i = 0; i < names.Length; i++)
        {
            names[i] = Names.Camel(constructor.Parameters[i].Name);
        }

        return string.Join(", ", names);
    }

    /// <summary>Gets a parameter's name as C# writes it before a colon.</summary>
    /// <param name="name">The name.</param>
    /// <returns>The name, with <c>@</c> before one that is a keyword.</returns>
    private static string ArgumentName(string name) => SyntaxFacts.GetKeywordKind(name) == SyntaxKind.None ? name : $"@{name}";

    /// <summary>Gets the C# for a list as it streams: an array of its items' type, each written as that type.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="json">The stream, on the array's start; left on its end.</param>
    /// <param name="item">The items' type.</param>
    /// <param name="color">Whether the items are colours.</param>
    /// <returns>The C#, or <see langword="null"/> when an item does not fit.</returns>
    private static string? List(LayoutContext context, LayoutStream json, ITypeSymbol item, bool color)
    {
        using var code = new PooledStringBuilder();
        _ = code.Append("new ").Append(item.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)).Append("[] { ");
        var count = 0;
        while (json.NextItem())
        {
            if (Value(context, json, item, color) is not { } value)
            {
                json.SkipItems();
                return null;
            }

            _ = code.Append(value).Append(", ");
            count++;
        }

        // The outermost list finishes last, so its count is the one left.
        context.ListCount = count;
        return code.Append('}').ToString();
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

            argb = (argb << BitsPerHexDigit) | (uint)digit;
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

    /// <summary>Gets the C# for an enum member written by name, in any casing; a flags enum also takes several names separated by commas.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="value">The value.</param>
    /// <param name="type">The enum.</param>
    /// <returns>The C#, or <see langword="null"/> after reporting an unknown name.</returns>
    private static string? EnumValue(LayoutContext context, WrittenValue value, ITypeSymbol type)
    {
        var written = value.Text.IndexOf(',') >= 0 && IsFlags(type) ? CombinedMembers(type, value.Text) : EnumMember(type, value.Text);
        if (written is null)
        {
            context.Report(Diagnostics.UnknownEnumMember, value.Span, value.Text, type.ToDisplayString());
        }

        return written;
    }

    /// <summary>Gets the C# for one enum member written by name.</summary>
    /// <param name="type">The enum.</param>
    /// <param name="text">The name, in any casing.</param>
    /// <returns>The C#, or <see langword="null"/> for an unknown name.</returns>
    private static string? EnumMember(ITypeSymbol type, string text)
    {
        // An enum's only member that is not one of its values is value__, which a name made Pascal case never matches.
        var name = Names.Pascal(text);
        return type.GetMembers(name).IsEmpty ? null : $"{type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)}.{name}";
    }

    /// <summary>Gets the C# that combines the members of a flags enum named in a comma separated list.</summary>
    /// <param name="type">The enum.</param>
    /// <param name="text">The names.</param>
    /// <returns>The C#, or <see langword="null"/> when a name is unknown.</returns>
    private static string? CombinedMembers(ITypeSymbol type, string text)
    {
        var members = text.Split(',');
        for (var i = 0; i < members.Length; i++)
        {
            if (EnumMember(type, members[i].Trim()) is not { } member)
            {
                return null;
            }

            members[i] = member;
        }

        return $"({string.Join(" | ", members)})";
    }

    /// <summary>Gets whether an enum's members can be combined.</summary>
    /// <param name="type">The enum.</param>
    /// <returns><see langword="true"/> when it has <c>[Flags]</c>.</returns>
    private static bool IsFlags(ITypeSymbol type)
    {
        foreach (var attribute in type.GetAttributes())
        {
            if (attribute.AttributeClass is { Name: nameof(FlagsAttribute), ContainingNamespace.Name: nameof(System) })
            {
                return true;
            }
        }

        return false;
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
