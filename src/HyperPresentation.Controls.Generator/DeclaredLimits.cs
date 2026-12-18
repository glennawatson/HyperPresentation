// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Threading;
using HyperPresentation.Core.Patterns;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// Reads the limits a property or parameter declares with the framework's validation attributes, so the layout analyzer and the
/// C# analyzer refuse what the attribute would refuse at run time, with no list of their own.
/// </summary>
internal static class DeclaredLimits
{
    /// <summary>The namespace of the attributes.</summary>
    internal const string Namespace = "System.ComponentModel.DataAnnotations";

    /// <summary>What a text that must not be empty takes.</summary>
    private const string NotEmpty = "a text that is not empty";

    /// <summary>The named argument that gives the shortest text.</summary>
    private const string ShortestName = "MinimumLength";

    /// <summary>The named argument that lets a required text be empty.</summary>
    private const string AllowEmptyName = "AllowEmptyStrings";

    /// <summary>The named argument that leaves a range's least out of it.</summary>
    private const string LeastOutName = "MinimumIsExclusive";

    /// <summary>The named argument that leaves a range's most out of it.</summary>
    private const string MostOutName = "MaximumIsExclusive";

    /// <summary>The arguments of a range written as two numbers.</summary>
    private const int NumberBounds = 2;

    /// <summary>The arguments of a range written as a type and two texts.</summary>
    private const int TextBounds = 3;

    /// <summary>Gets what a value breaks of the limits on a symbol.</summary>
    /// <param name="symbol">The property or parameter.</param>
    /// <param name="value">
    /// The value: <see langword="null"/>, a <see cref="string"/>, a <see cref="bool"/>, a <see cref="double"/> for any number or enum,
    /// or a <see cref="ListLength"/> for a list.
    /// </param>
    /// <param name="token">Cancels the check of a pattern.</param>
    /// <returns>
    /// The first limit broken; failing that, the first that could not be checked; <see langword="null"/> when the value fits.
    /// </returns>
    internal static LimitFinding? Broken(ISymbol symbol, object? value, CancellationToken token)
    {
        LimitFinding? unjudged = null;
        foreach (var attribute in symbol.GetAttributes())
        {
            if (NameOf(attribute) is not { } name || Found(symbol, name, attribute, value, token) is not { } finding)
            {
                continue;
            }

            if (!finding.IsUnchecked)
            {
                return finding;
            }

            unjudged ??= finding;
        }

        return unjudged;
    }

    /// <summary>Gets the name of a validation attribute.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <returns>Its class name, or <see langword="null"/> for an attribute from anywhere else.</returns>
    internal static string? NameOf(AttributeData attribute) =>
        attribute.AttributeClass is { } type && type.ContainingNamespace.ToDisplayString() == Namespace ? type.Name : null;

    /// <summary>Finds a symbol's validation attribute by name.</summary>
    /// <param name="symbol">The symbol.</param>
    /// <param name="name">The attribute's class name.</param>
    /// <returns>The attribute, or <see langword="null"/>.</returns>
    internal static AttributeData? Find(ISymbol symbol, string name)
    {
        foreach (var attribute in symbol.GetAttributes())
        {
            if (NameOf(attribute) == name)
            {
                return attribute;
            }
        }

        return null;
    }

    /// <summary>Gets an attribute's only argument.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <returns>The argument's value, or <see langword="null"/> when there is not just one.</returns>
    internal static object? Only(AttributeData attribute) =>
        attribute.ConstructorArguments.Length == 1 ? attribute.ConstructorArguments[0].Value : null;

    /// <summary>Gets a named argument of an attribute.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <param name="name">The argument's name.</param>
    /// <returns>Its value, or <see langword="null"/> when it is not written.</returns>
    internal static object? Named(AttributeData attribute, string name)
    {
        foreach (var argument in attribute.NamedArguments)
        {
            if (argument.Key == name)
            {
                return argument.Value.Value;
            }
        }

        return null;
    }

    /// <summary>Gets a constant as the values are compared: every number and enum as a <see cref="double"/>.</summary>
    /// <param name="constant">The constant.</param>
    /// <returns>The value.</returns>
    internal static object? Normalize(object? constant) => constant switch
    {
        null or string or bool => constant,
        char character => character.ToString(),
        _ => Convert.ToDouble(constant, CultureInfo.InvariantCulture),
    };

    /// <summary>Gets what a value breaks of one attribute.</summary>
    /// <param name="name">The attribute's name.</param>
    /// <param name="attribute">The attribute.</param>
    /// <param name="value">The value.</param>
    /// <returns>What it takes instead, or <see langword="null"/>.</returns>
    private static string? Broken(string name, AttributeData attribute, object? value) => name switch
    {
        "RequiredAttribute" => Missing(attribute, value),
        "AllowedValuesAttribute" => Listed(attribute, value, true),
        "DeniedValuesAttribute" => Listed(attribute, value, false),

        // Every other attribute lets a missing value through, as the framework's do.
        _ => value is null ? null : BrokenValue(name, attribute, value),
    };

    /// <summary>Gets what a value breaks of one attribute, or why it could not be checked against it.</summary>
    /// <param name="symbol">The property or parameter.</param>
    /// <param name="name">The attribute's name.</param>
    /// <param name="attribute">The attribute.</param>
    /// <param name="value">The value.</param>
    /// <param name="token">Cancels the check of a pattern.</param>
    /// <returns>The finding, or <see langword="null"/>.</returns>
    private static LimitFinding? Found(ISymbol symbol, string name, AttributeData attribute, object? value, CancellationToken token)
    {
        if (name == "RegularExpressionAttribute")
        {
            return Unmatched(symbol, attribute, value, token);
        }

        return Broken(name, attribute, value) is { } limit ? new(limit, false) : null;
    }

    /// <summary>Gets whether a value fails a pattern. As the attribute does, it passes no value and an empty text.</summary>
    /// <param name="symbol">The property or parameter.</param>
    /// <param name="attribute">The attribute.</param>
    /// <param name="value">The value.</param>
    /// <param name="token">Cancels the match.</param>
    /// <returns>The finding, or <see langword="null"/> when the value matches.</returns>
    private static LimitFinding? Unmatched(ISymbol symbol, AttributeData attribute, object? value, CancellationToken token)
    {
        if (value is null or string { Length: 0 })
        {
            return null;
        }

        // A pattern that is not written is an error of its own, which the compiler reports.
        if (Only(attribute) is not string pattern)
        {
            return null;
        }

        if (WrittenAs(symbol, value) is not { } text)
        {
            return new("the value is not text, a truth value or a whole number", true);
        }

        var result = PatternMatcher.Match(PatternCompiler.Compile(pattern, token), text.AsSpan(), token);
        return result.Outcome switch
        {
            PatternOutcome.Matched => null,
            PatternOutcome.NotMatched => new($"text that matches {pattern}", false),
            _ => new(result.Reason, true),
        };
    }

    /// <summary>Gets the text the attribute would see, where it is the same in every culture.</summary>
    /// <param name="symbol">The property or parameter.</param>
    /// <param name="value">The value.</param>
    /// <returns>The text, or <see langword="null"/> when it cannot be known.</returns>
    private static string? WrittenAs(ISymbol symbol, object value) => value switch
    {
        string text => text,
        bool truth => truth ? bool.TrueString : bool.FalseString,
        double number when IsWhole(symbol) => number.ToString("F0", CultureInfo.InvariantCulture),
        _ => null,
    };

    /// <summary>Gets whether a symbol takes whole numbers.</summary>
    /// <param name="symbol">The property or parameter.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    private static bool IsWhole(ISymbol symbol) =>
        (symbol is IPropertySymbol property ? property.Type : ((IParameterSymbol)symbol).Type).SpecialType
            is >= SpecialType.System_SByte and <= SpecialType.System_UInt64;

    /// <summary>Gets what a value that is there breaks of one attribute.</summary>
    /// <param name="name">The attribute's name.</param>
    /// <param name="attribute">The attribute.</param>
    /// <param name="value">The value.</param>
    /// <returns>What it takes instead, or <see langword="null"/>.</returns>
    private static string? BrokenValue(string name, AttributeData attribute, object value) => name switch
    {
        "RangeAttribute" => OutsideRange(attribute, value),
        "StringLengthAttribute" or "MinLengthAttribute" or "MaxLengthAttribute" or "LengthAttribute" => BrokenLength(name, attribute, value),
        "EnumDataTypeAttribute" => NotOfEnum(attribute, value),
        _ => BrokenText(name, attribute, value),
    };

    /// <summary>Gets what a value breaks of an attribute that limits a length.</summary>
    /// <param name="name">The attribute's name.</param>
    /// <param name="attribute">The attribute.</param>
    /// <param name="value">The value, which is not <see langword="null"/>.</param>
    /// <returns>What it takes instead, or <see langword="null"/>.</returns>
    private static string? BrokenLength(string name, AttributeData attribute, object value) => name switch
    {
        "MinLengthAttribute" => WrongLength(LengthOf(value), Argument(attribute, 0), int.MaxValue),
        "MaxLengthAttribute" => WrongLength(LengthOf(value), 0, Longest(attribute)),
        "LengthAttribute" => WrongLength(LengthOf(value), Argument(attribute, 0), Argument(attribute, 1)),
        _ => value is string text ? WrongLength(text.Length, Shortest(attribute), Argument(attribute, 0)) : null,
    };

    /// <summary>Gets what a value breaks of an attribute that describes a text.</summary>
    /// <param name="name">The attribute's name.</param>
    /// <param name="attribute">The attribute.</param>
    /// <param name="value">The value, which is not <see langword="null"/>.</param>
    /// <returns>What it takes instead, or <see langword="null"/>.</returns>
    private static string? BrokenText(string name, AttributeData attribute, object value) => name switch
    {
        "UrlAttribute" => value is string url && TextFormats.IsUrl(url) ? null : "an http, https or ftp address",
        "EmailAddressAttribute" => value is string mail && TextFormats.IsEmail(mail) ? null : "an email address",
        "PhoneAttribute" => value is string phone && TextFormats.IsPhone(phone) ? null : "a phone number",
        _ => BrokenData(name, attribute, value),
    };

    /// <summary>Gets what a value breaks of an attribute that describes data written as text.</summary>
    /// <param name="name">The attribute's name.</param>
    /// <param name="attribute">The attribute.</param>
    /// <param name="value">The value, which is not <see langword="null"/>.</param>
    /// <returns>What it takes instead, or <see langword="null"/>.</returns>
    private static string? BrokenData(string name, AttributeData attribute, object value) => name switch
    {
        "CreditCardAttribute" => value is string card && TextFormats.IsCreditCard(card) ? null : "a card number",
        "Base64StringAttribute" => value is string data && TextFormats.IsBase64(data) ? null : "Base64 text",
        "FileExtensionsAttribute" => WrongExtension(attribute, value),
        _ => null,
    };

    /// <summary>Gets what a required value lacks.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <param name="value">The value.</param>
    /// <returns>What it takes, or <see langword="null"/>.</returns>
    private static string? Missing(AttributeData attribute, object? value) => value switch
    {
        null => "a value",
        string text when Named(attribute, AllowEmptyName) is not true && string.IsNullOrWhiteSpace(text) => NotEmpty,
        _ => null,
    };

    /// <summary>Gets what a value breaks of a list of allowed or denied values.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <param name="value">The value.</param>
    /// <param name="allowed">Whether the list is of allowed values.</param>
    /// <returns>What it takes, or <see langword="null"/>.</returns>
    private static string? Listed(AttributeData attribute, object? value, bool allowed)
    {
        if (value is ListLength)
        {
            return null;
        }

        var listed = Values(attribute);
        var found = false;
        var words = new List<string>(listed.Length);
        foreach (var constant in listed)
        {
            var item = Normalize(constant.Value);
            found |= Equals(item, value);
            words.Add(constant.Value is null ? "null" : Convert.ToString(constant.Value, CultureInfo.InvariantCulture)!);
        }

        if (found == allowed)
        {
            return null;
        }

        return $"{(allowed ? "one of " : "any value but ")}{string.Join(", ", words)}";
    }

    /// <summary>Gets the values a list attribute is given.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <returns>The values; empty when the list is written as <see langword="null"/>.</returns>
    private static ImmutableArray<TypedConstant> Values(AttributeData attribute) =>
        attribute.ConstructorArguments.Length == 1 && attribute.ConstructorArguments[0] is { Kind: TypedConstantKind.Array, IsNull: false } list ? list.Values : [];

    /// <summary>Gets the range a value is outside. A <c>NaN</c> is left alone: where it is allowed, it asks for the default.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <param name="value">The value.</param>
    /// <returns>The range in words, or <see langword="null"/>.</returns>
    private static string? OutsideRange(AttributeData attribute, object value)
    {
        if (value is bool or ListLength || value is string { Length: 0 } || BoundsOf(attribute) is not { } bounds)
        {
            return null;
        }

        var (low, high) = bounds;
        if (Position(value) is not { } at || Position(low) is not { } least || Position(high) is not { } most)
        {
            return null;
        }

        return IsPast(attribute, at - least, LeastOutName) || IsPast(attribute, most - at, MostOutName) ? Words(low, high, most) : null;
    }

    /// <summary>Gets whether a value is past one end of a range.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <param name="room">How far inside the end the value is; below zero when it is outside.</param>
    /// <param name="leftOut">The argument that leaves the end itself out of the range.</param>
    /// <returns><see langword="true"/> when the value is past the end.</returns>
    private static bool IsPast(AttributeData attribute, double room, string leftOut) => Named(attribute, leftOut) is true ? room <= 0 : room < 0;

    /// <summary>Gets the ends of a range, written as two numbers or as a type and two texts.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <returns>The ends, or <see langword="null"/> for an attribute that is written as neither.</returns>
    private static RangeBounds? BoundsOf(AttributeData attribute)
    {
        var arguments = attribute.ConstructorArguments;
        if (arguments.Length is not (NumberBounds or TextBounds))
        {
            return null;
        }

        var first = arguments.Length - NumberBounds;
        return new(Convert.ToString(arguments[first].Value, CultureInfo.InvariantCulture)!, Convert.ToString(arguments[first + 1].Value, CultureInfo.InvariantCulture)!);
    }

    /// <summary>Gets where a number, a date or a time sits on a line, so two can be compared.</summary>
    /// <param name="value">The number, or its text.</param>
    /// <returns>The place, or <see langword="null"/> for a value that is none of these.</returns>
    private static double? Position(object value)
    {
        if (value is double number)
        {
            return number;
        }

        var text = (string)value;
        if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed))
        {
            return parsed;
        }

        return DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date.Ticks : null;
    }

    /// <summary>Puts a range into words, leaving out an end that nothing can pass.</summary>
    /// <param name="least">The least, as written.</param>
    /// <param name="most">The most, as written.</param>
    /// <param name="top">The most as a number.</param>
    /// <returns>The words.</returns>
    private static string Words(string least, string most, double top) =>
        top >= int.MaxValue ? $"a number of at least {least}" : $"a number from {least} to {most}";

    /// <summary>Gets an attribute's whole number argument.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <param name="index">The argument's place.</param>
    /// <returns>The number; 0 when it is not written.</returns>
    private static int Argument(AttributeData attribute, int index) =>
        index < attribute.ConstructorArguments.Length ? Convert.ToInt32(attribute.ConstructorArguments[index].Value, CultureInfo.InvariantCulture) : 0;

    /// <summary>Gets the shortest text a length attribute allows.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <returns>The length; 0 when it sets none.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int Shortest(AttributeData attribute) => Convert.ToInt32(Named(attribute, ShortestName) ?? 0, CultureInfo.InvariantCulture);

    /// <summary>Gets the most a maximum length attribute allows, which is unbounded when it names none.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <returns>The length.</returns>
    private static int Longest(AttributeData attribute) =>
        attribute.ConstructorArguments.IsEmpty || Argument(attribute, 0) < 0 ? int.MaxValue : Argument(attribute, 0);

    /// <summary>Gets the length of a text or a list.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The length, or <see langword="null"/> for a value that has none.</returns>
    private static int? LengthOf(object value) => value switch
    {
        string text => text.Length,
        ListLength list => list.Count,
        _ => null,
    };

    /// <summary>Says what length a text or list takes when its own is outside it.</summary>
    /// <param name="length">The length, or <see langword="null"/> for a value that has none.</param>
    /// <param name="least">The least.</param>
    /// <param name="most">The most.</param>
    /// <returns>The words, or <see langword="null"/>.</returns>
    private static string? WrongLength(int? length, int least, int most)
    {
        if (length is not { } has || (has >= least && has <= most))
        {
            return null;
        }

        if (most == int.MaxValue)
        {
            return least == 1 ? "a text or list that is not empty" : $"a length of at least {least}";
        }

        return least == 0 ? $"a length of at most {most}" : $"a length from {least} to {most}";
    }

    /// <summary>Gets what a file name breaks of the extensions allowed.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <param name="value">The value.</param>
    /// <returns>What it takes, or <see langword="null"/>.</returns>
    private static string? WrongExtension(AttributeData attribute, object value)
    {
        var extensions = TextFormats.Extensions(Named(attribute, "Extensions") as string);
        return value is string path && TextFormats.HasExtension(path, extensions) ? null : $"a file name ending in {string.Join(", ", extensions)}";
    }

    /// <summary>Gets what a value breaks of the enum it must belong to.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <param name="value">The value.</param>
    /// <returns>What it takes, or <see langword="null"/>.</returns>
    private static string? NotOfEnum(AttributeData attribute, object value)
    {
        if (Only(attribute) is not INamedTypeSymbol { TypeKind: TypeKind.Enum } type || value is string { Length: 0 })
        {
            return null;
        }

        var fits = value is string text ? EnumNames.AllNamed(type, text) : value is double number && EnumNames.IsDefined(type, number);
        return fits ? null : $"a member of {type.ToDisplayString()}";
    }
}
