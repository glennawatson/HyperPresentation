// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace HyperPresentation.Controls.Generator.Json;

/// <summary>A JSON value and where it is in its file, so a problem with it can be reported at the right place.</summary>
[DebuggerDisplay("JsonNode: {Kind} {Text}")]
internal sealed class JsonNode
{
    /// <summary>Initializes a new instance of the <see cref="JsonNode"/> class.</summary>
    /// <param name="kind">The kind.</param>
    /// <param name="span">Where the value is in the file.</param>
    /// <param name="text">A string's text, a number's digits as written, or empty.</param>
    internal JsonNode(JsonKind kind, TextSpan span, string text)
    {
        Kind = kind;
        Span = span;
        Text = text;
    }

    /// <summary>Initializes a new instance of the <see cref="JsonNode"/> class for an object.</summary>
    /// <param name="span">Where the object is in the file.</param>
    /// <param name="members">The object's members, in file order.</param>
    internal JsonNode(TextSpan span, JsonMember[] members)
        : this(JsonKind.Object, span, string.Empty) => Members = members;

    /// <summary>Initializes a new instance of the <see cref="JsonNode"/> class for an array.</summary>
    /// <param name="span">Where the array is in the file.</param>
    /// <param name="items">The array's items, in file order.</param>
    internal JsonNode(TextSpan span, JsonNode[] items)
        : this(JsonKind.Array, span, string.Empty) => Items = items;

    /// <summary>Gets the kind.</summary>
    internal JsonKind Kind { get; }

    /// <summary>Gets where the value is in the file.</summary>
    internal TextSpan Span { get; }

    /// <summary>Gets a string's text, a number's digits as written, or empty.</summary>
    internal string Text { get; }

    /// <summary>Gets an object's members, in the order written.</summary>
    internal JsonMember[] Members { get; private init; } = [];

    /// <summary>Gets an array's items.</summary>
    internal JsonNode[] Items { get; private init; } = [];

    /// <summary>Finds a member of an object by name.</summary>
    /// <param name="name">The name.</param>
    /// <returns>The member, or <see langword="null"/>.</returns>
    internal JsonMember? Member(string name)
    {
        foreach (var member in Members)
        {
            if (member.Name == name)
            {
                return member;
            }
        }

        return null;
    }
}
