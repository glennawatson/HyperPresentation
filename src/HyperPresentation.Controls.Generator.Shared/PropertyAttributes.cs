// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using HyperPresentation.Controls.Generator.Pooling;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator;

/// <summary>Reads the ComponentModel and DataAnnotations attributes that say how a property is named, grouped and limited.</summary>
internal static class PropertyAttributes
{
    /// <summary>The namespace both sets of attributes are in, or in one below.</summary>
    private const string Namespace = "System.ComponentModel";

    /// <summary>Finds an attribute of a symbol.</summary>
    /// <param name="symbol">The symbol.</param>
    /// <param name="name">The attribute's class name.</param>
    /// <returns>The attribute, or <see langword="null"/>.</returns>
    internal static AttributeData? Find(ISymbol symbol, string name)
    {
        foreach (var attribute in symbol.GetAttributes())
        {
            if (attribute.AttributeClass is { } type && type.Name == name && type.ContainingNamespace.ToDisplayString().StartsWith(Namespace, StringComparison.Ordinal))
            {
                return attribute;
            }
        }

        return null;
    }

    /// <summary>Gets the only argument of an attribute of a symbol.</summary>
    /// <param name="symbol">The symbol.</param>
    /// <param name="name">The attribute's class name.</param>
    /// <returns>The argument's value, or <see langword="null"/> when the symbol has no such attribute.</returns>
    internal static object? Argument(ISymbol symbol, string name) => Find(symbol, name) is { } attribute ? DeclaredLimits.Only(attribute) : null;

    /// <summary>Gets a named argument of an attribute of a symbol.</summary>
    /// <param name="symbol">The symbol.</param>
    /// <param name="name">The attribute's class name.</param>
    /// <param name="argument">The argument's name.</param>
    /// <returns>The argument's value, or <see langword="null"/> when it is not written.</returns>
    internal static object? Named(ISymbol symbol, string name, string argument) => Find(symbol, name) is { } attribute ? DeclaredLimits.Named(attribute, argument) : null;

    /// <summary>
    /// Gets a text a symbol is shown with: the one <c>DisplayAttribute</c> gives, which may name a resource, or the one an older attribute
    /// of its own gives.
    /// </summary>
    /// <param name="symbol">The symbol.</param>
    /// <param name="member">The member of <c>DisplayAttribute</c>.</param>
    /// <param name="plain">The class name of the older attribute.</param>
    /// <returns>C# for the text, or <see langword="null"/> when neither is there.</returns>
    internal static string? Text(ISymbol symbol, string member, string plain)
    {
        if (Named(symbol, "DisplayAttribute", member) is string shown)
        {
            // A text that names no member of the resources is shown as it is written, so it never breaks the build.
            return Named(symbol, "DisplayAttribute", "ResourceType") is ITypeSymbol resources && !resources.GetMembers(shown).IsEmpty ? $"{Names.Type(resources)}.@{shown}" : Names.Literal(shown);
        }

        return Argument(symbol, plain) is string written ? Names.Literal(written) : null;
    }

    /// <summary>Writes a name in code as words, such as "Font size" for <c>FontSize</c>.</summary>
    /// <param name="name">The name.</param>
    /// <returns>The words.</returns>
    internal static string Words(string name)
    {
        using var words = new PooledStringBuilder(name.Length + name.Length);
        for (var i = 0; i < name.Length; i++)
        {
            var letter = name[i];
            var startsWord = i > 0 && char.IsUpper(letter) && (!char.IsUpper(name[i - 1]) || (i < name.Length - 1 && char.IsLower(name[i + 1])));
            if (startsWord)
            {
                _ = words.Append(' ');
            }

            // The first letter of a short form such as URL stays a capital, as the letter after it is one.
            var isShortForm = i < name.Length - 1 && char.IsUpper(name[i + 1]);
            _ = words.Append(startsWord && !isShortForm ? char.ToLowerInvariant(letter) : letter);
        }

        return words.ToString();
    }
}
