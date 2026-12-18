// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Text.Json.Nodes;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Writes what a property's validation and display attributes say into the layout schema and the element reference.</summary>
internal static class LayoutLimits
{
    /// <summary>The least value's keyword.</summary>
    private const string Minimum = "minimum";

    /// <summary>The most value's keyword.</summary>
    private const string Maximum = "maximum";

    /// <summary>The keyword for a match any of which will do.</summary>
    private const string AnyOfKey = "anyOf";

    /// <summary>The keyword for a list of values.</summary>
    private const string EnumKey = "enum";

    /// <summary>The keyword for a pattern.</summary>
    private const string PatternKey = "pattern";

    /// <summary>The words for a range with both ends.</summary>
    private const string From = "from";

    /// <summary>Gets whether a layout must give a property a value.</summary>
    /// <param name="property">The property.</param>
    /// <returns><see langword="true"/> when it is marked required.</returns>
    internal static bool IsRequired(IPropertySymbol property) => DeclaredLimits.Find(property, "RequiredAttribute") is not null;

    /// <summary>Gets the name a property is displayed by.</summary>
    /// <param name="property">The property.</param>
    /// <returns>The name, or <see langword="null"/> when it declares none.</returns>
    internal static string? Title(IPropertySymbol property) => Display(property, "Name");

    /// <summary>Adds the description a property is displayed with to its documentation.</summary>
    /// <param name="property">The property.</param>
    /// <param name="documentation">The documentation.</param>
    /// <returns>The description.</returns>
    internal static string Description(IPropertySymbol property, string documentation) =>
        Display(property, nameof(Description)) is { } more ? $"{documentation} {more}".TrimStart() : documentation;

    /// <summary>Adds the keywords a property's attributes come to, beside the schema of its values.</summary>
    /// <param name="property">The property.</param>
    /// <param name="value">The schema of its values.</param>
    internal static void Apply(IPropertySymbol property, JsonObject value)
    {
        // Only texts and collections have lengths, so anything else with one is a list.
        var list = property.Type.SpecialType != SpecialType.System_String;
        foreach (var attribute in property.GetAttributes())
        {
            switch (DeclaredLimits.NameOf(attribute))
            {
                case "RangeAttribute":
                    {
                        Range(attribute, value);
                        break;
                    }

                case "StringLengthAttribute":
                    {
                        Length(value, false, DeclaredLimits.Named(attribute, "MinimumLength") as int?, Number(attribute, 0));
                        break;
                    }

                case "MinLengthAttribute":
                    {
                        Length(value, list, Number(attribute, 0), null);
                        break;
                    }

                case "MaxLengthAttribute":
                    {
                        Length(value, list, null, Number(attribute, 0));
                        break;
                    }

                case "LengthAttribute":
                    {
                        Length(value, list, Number(attribute, 0), Number(attribute, 1));
                        break;
                    }

                case { } name:
                    {
                        Text(name, attribute, value);
                        break;
                    }
            }
        }
    }

    /// <summary>Says in words what a property's attributes ask of a value.</summary>
    /// <param name="property">The property.</param>
    /// <returns>The words, each starting with "; ", or an empty string.</returns>
    internal static string Words(IPropertySymbol property) =>
        string.Concat(property.GetAttributes().Select(static attribute => DeclaredLimits.NameOf(attribute) is { } name ? Words(name, attribute) : null)
            .Where(static words => words is not null)
            .Select(static words => $"; {words}"));

    /// <summary>Says in words what one attribute asks.</summary>
    /// <param name="name">The attribute's name.</param>
    /// <param name="attribute">The attribute.</param>
    /// <returns>The words, or <see langword="null"/> for an attribute that asks nothing of a value.</returns>
    private static string? Words(string name, AttributeData attribute) => name switch
    {
        "RequiredAttribute" => "required",
        "RangeAttribute" => RangeWords(attribute),
        "StringLengthAttribute" => $"at most {Number(attribute, 0)} long{(DeclaredLimits.Named(attribute, "MinimumLength") is int least ? $", at least {least}" : string.Empty)}",
        "MinLengthAttribute" => $"at least {Number(attribute, 0)} long",
        "MaxLengthAttribute" => Number(attribute, 0) is { } most ? $"at most {most} long" : null,
        "LengthAttribute" => $"{From} {Number(attribute, 0)} to {Number(attribute, 1)} long",
        "AllowedValuesAttribute" => $"one of {Listed(attribute)}",
        "DeniedValuesAttribute" => $"not {Listed(attribute)}",
        _ => TextWords(name, attribute),
    };

    /// <summary>Says in words what one attribute about a text asks.</summary>
    /// <param name="name">The attribute's name.</param>
    /// <param name="attribute">The attribute.</param>
    /// <returns>The words, or <see langword="null"/>.</returns>
    private static string? TextWords(string name, AttributeData attribute) => name switch
    {
        "RegularExpressionAttribute" => $"matches `{DeclaredLimits.Only(attribute)}`".Replace("|", "\\|", StringComparison.Ordinal),
        "EnumDataTypeAttribute" => $"a member of {((ITypeSymbol)DeclaredLimits.Only(attribute)!).Name}",
        "CompareAttribute" => $"equal to `{Names.Camel((string)DeclaredLimits.Only(attribute)!)}`",
        "UrlAttribute" => "an http, https or ftp address",
        "EmailAddressAttribute" => "an email address",
        "PhoneAttribute" => "a phone number",
        "CreditCardAttribute" => "a card number",
        "Base64StringAttribute" => "Base64 text",
        "FileExtensionsAttribute" => $"a file name ending in {string.Join(", ", Extensions(attribute))}",
        _ => null,
    };

    /// <summary>Adds the keywords of an attribute that describes a text or lists values.</summary>
    /// <param name="name">The attribute's name.</param>
    /// <param name="attribute">The attribute.</param>
    /// <param name="value">The schema.</param>
    private static void Text(string name, AttributeData attribute, JsonObject value)
    {
        switch (name)
        {
            case "RequiredAttribute" when DeclaredLimits.Named(attribute, "AllowEmptyStrings") is not true:
                {
                    value["minLength"] = 1;
                    break;
                }

            case "AllowedValuesAttribute":
                {
                    Choices(value, Array(attribute));
                    break;
                }

            case "DeniedValuesAttribute":
                {
                    value["not"] = new JsonObject { [EnumKey] = Array(attribute) };
                    break;
                }

            case "EnumDataTypeAttribute":
                {
                    var members = EnumNames.Members((ITypeSymbol)DeclaredLimits.Only(attribute)!);
                    Choices(value, [.. members.Select(static field => (JsonNode)JsonValue.Create(field.Name))]);
                    break;
                }

            default:
                {
                    Format(name, attribute, value);
                    break;
                }
        }
    }

    /// <summary>Adds the keywords of an attribute that describes how a text is written.</summary>
    /// <param name="name">The attribute's name.</param>
    /// <param name="attribute">The attribute.</param>
    /// <param name="value">The schema.</param>
    private static void Format(string name, AttributeData attribute, JsonObject value)
    {
        switch (name)
        {
            case "RegularExpressionAttribute":
                {
                    value[PatternKey] = $"^(?:{DeclaredLimits.Only(attribute)})$";
                    break;
                }

            case "UrlAttribute":
                {
                    value["format"] = "uri";
                    value[PatternKey] = "^([hH][tT][tT][pP][sS]?|[fF][tT][pP])://";
                    break;
                }

            case "EmailAddressAttribute":
                {
                    value["format"] = "email";
                    value[PatternKey] = "^[^@\\r\\n]+@[^@\\r\\n]+$";
                    break;
                }

            case "Base64StringAttribute":
                {
                    value["contentEncoding"] = "base64";
                    break;
                }

            case "FileExtensionsAttribute":
                {
                    var endings = Extensions(attribute).Select(static extension => string.Concat(extension[1..].Select(AnyCase)));
                    value[PatternKey] = $"\\.({string.Join('|', endings)})$";
                    break;
                }
        }
    }

    /// <summary>Writes a character so a pattern takes it in either case.</summary>
    /// <param name="character">The character.</param>
    /// <returns>The pattern.</returns>
    private static string AnyCase(char character) =>
        char.IsLetter(character) ? $"[{character}{char.ToUpperInvariant(character)}]" : character.ToString();

    /// <summary>Limits a literal to some values, leaving a binding free.</summary>
    /// <param name="value">The schema.</param>
    /// <param name="values">The values.</param>
    private static void Choices(JsonObject value, JsonArray values) =>
        value[AnyOfKey] = new JsonArray(new JsonObject { [EnumKey] = values }, new JsonObject { ["$ref"] = "#/$defs/binding" });

    /// <summary>Adds a range's ends.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <param name="value">The schema.</param>
    private static void Range(AttributeData attribute, JsonObject value)
    {
        if (Ends(attribute) is not [var least, var most])
        {
            return;
        }

        value[DeclaredLimits.Named(attribute, "MinimumIsExclusive") is true ? "exclusiveMinimum" : Minimum] = least;
        if (most < int.MaxValue)
        {
            value[DeclaredLimits.Named(attribute, "MaximumIsExclusive") is true ? "exclusiveMaximum" : Maximum] = most;
        }
    }

    /// <summary>Gets a range's ends where it gives them as numbers.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <returns>The ends, or none for a range of texts.</returns>
    private static double[] Ends(AttributeData attribute) => attribute.ConstructorArguments is [var least, var most]
        ? [Convert.ToDouble(least.Value, CultureInfo.InvariantCulture), Convert.ToDouble(most.Value, CultureInfo.InvariantCulture)]
        : [];

    /// <summary>Says a range in words.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <returns>The words.</returns>
    private static string RangeWords(AttributeData attribute)
    {
        var arguments = attribute.ConstructorArguments;
        var least = Convert.ToString(arguments[arguments.Length - 1 - 1].Value, CultureInfo.InvariantCulture)!;
        var most = Convert.ToString(arguments[^1].Value, CultureInfo.InvariantCulture)!;
        var over = DeclaredLimits.Named(attribute, "MinimumIsExclusive") is true ? "above" : "at least";
        var under = DeclaredLimits.Named(attribute, "MaximumIsExclusive") is true ? "below" : "at most";
        return Ends(attribute) is [_, >= int.MaxValue] ? $"{over} {least}" : $"{over} {least}, {under} {most}";
    }

    /// <summary>Adds the shortest and longest of a text or a list.</summary>
    /// <param name="value">The schema.</param>
    /// <param name="list">Whether the value is a list.</param>
    /// <param name="least">The least, or <see langword="null"/>.</param>
    /// <param name="most">The most, or <see langword="null"/>.</param>
    private static void Length(JsonObject value, bool list, int? least, int? most)
    {
        if (least is not null)
        {
            value[list ? "minItems" : "minLength"] = least;
        }

        if (most is not null and >= 0)
        {
            value[list ? "maxItems" : "maxLength"] = most;
        }
    }

    /// <summary>Gets a whole number argument of an attribute.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <param name="index">The argument's place.</param>
    /// <returns>The number, or <see langword="null"/> when it is not written.</returns>
    private static int? Number(AttributeData attribute, int index) =>
        index < attribute.ConstructorArguments.Length ? (int)attribute.ConstructorArguments[index].Value! : null;

    /// <summary>Gets the values a list attribute gives, as JSON, an enum's by the names a layout writes.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <returns>The values.</returns>
    private static JsonArray Array(AttributeData attribute) => [.. attribute.ConstructorArguments[0].Values.Select(Json)];

    /// <summary>Gets a constant as a layout writes it.</summary>
    /// <param name="constant">The constant.</param>
    /// <returns>The JSON.</returns>
    private static JsonNode? Json(TypedConstant constant) => constant.Kind == TypedConstantKind.Enum
        ? JsonValue.Create(Names.Camel(constant.Type!.GetMembers().OfType<IFieldSymbol>().First(field => Equals(field.ConstantValue, constant.Value)).Name))
        : DeclaredLimits.Normalize(constant.Value) switch
        {
            string text => JsonValue.Create(text),
            bool flag => JsonValue.Create(flag),
            double number => JsonValue.Create(number),
            _ => null,
        };

    /// <summary>Gets a list attribute's values in words.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <returns>The words.</returns>
    private static string Listed(AttributeData attribute) =>
        string.Join(", ", Array(attribute).Select(static value => $"`{value?.ToString() ?? "null"}`"));

    /// <summary>Gets the extensions a file name attribute allows.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <returns>The extensions.</returns>
    private static string[] Extensions(AttributeData attribute) => TextFormats.Extensions(DeclaredLimits.Named(attribute, nameof(Extensions)) as string);

    /// <summary>Gets a member of a property's display attribute.</summary>
    /// <param name="property">The property.</param>
    /// <param name="name">The member.</param>
    /// <returns>The text, or <see langword="null"/>.</returns>
    private static string? Display(IPropertySymbol property, string name) =>
        DeclaredLimits.Find(property, "DisplayAttribute") is { } attribute ? DeclaredLimits.Named(attribute, name) as string : null;
}
