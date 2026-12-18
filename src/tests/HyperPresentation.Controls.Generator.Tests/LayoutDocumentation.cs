// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Reads the summaries of the controls library's documentation file as plain sentences.</summary>
/// <param name="summaries">The summaries, by documentation id.</param>
internal sealed partial class LayoutDocumentation(Dictionary<string, string> summaries)
{
    /// <summary>Loads the documentation the project reference copies beside the tests.</summary>
    /// <returns>The documentation.</returns>
    internal static LayoutDocumentation Load()
    {
        var found = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var member in XDocument.Load(Path.Combine(AppContext.BaseDirectory, "HyperPresentation.Controls.xml")).Descendants("member"))
        {
            if (member.Attribute("name")?.Value is { } id && member.Element("summary") is { } summary)
            {
                found[id] = Plain(summary);
            }
        }

        return new(found);
    }

    /// <summary>Gets a type's summary.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The summary, or empty.</returns>
    internal string Of(INamedTypeSymbol type) => Summary(type);

    /// <summary>
    /// Gets a property's summary without its "Gets or sets" opening. A generated member documents itself with inheritdoc,
    /// so the text is that of the interface member it implements.
    /// </summary>
    /// <param name="type">The element's type.</param>
    /// <param name="property">The property.</param>
    /// <returns>The summary, or empty.</returns>
    internal string Of(INamedTypeSymbol type, IPropertySymbol property)
    {
        var text = Summary(property);
        foreach (var face in type.AllInterfaces)
        {
            if (text.Length > 0)
            {
                break;
            }

            foreach (var member in face.GetMembers(property.Name))
            {
                text = Summary(member);
            }
        }

        var trimmed = Opening().Replace(text, string.Empty);
        return trimmed.Length == 0 ? text : char.ToUpperInvariant(trimmed[0]) + trimmed[1..];
    }

    /// <summary>Turns a summary's XML into plain text: references become their names, and runs of space become one.</summary>
    /// <param name="summary">The summary.</param>
    /// <returns>The text.</returns>
    private static string Plain(XElement summary)
    {
        var copy = new XElement(summary);
        while (copy.Descendants("see").FirstOrDefault() is { } see)
        {
            var named = see.Attribute("cref")?.Value ?? see.Attribute("langword")?.Value ?? string.Empty;

            // A method's id ends with its parameter types, whose dots are not the member's own.
            var parameters = named.IndexOf('(', StringComparison.Ordinal);
            named = parameters < 0 ? named : named[..parameters];
            see.ReplaceWith(named[(named.LastIndexOf('.') + 1)..]);
        }

        return Space().Replace(copy.Value, " ").Trim();
    }

    /// <summary>Matches the opening of a property summary.</summary>
    /// <returns>The pattern.</returns>
    [GeneratedRegex("^Gets (or sets )?(a value indicating )?")]
    private static partial Regex Opening();

    /// <summary>Matches a run of white space.</summary>
    /// <returns>The pattern.</returns>
    [GeneratedRegex("\\s+")]
    private static partial Regex Space();

    /// <summary>Gets the summary of a symbol.</summary>
    /// <param name="symbol">The symbol.</param>
    /// <returns>The summary, or empty.</returns>
    private string Summary(ISymbol symbol) => summaries.GetValueOrDefault(symbol.GetDocumentationCommentId() ?? string.Empty, string.Empty);
}
