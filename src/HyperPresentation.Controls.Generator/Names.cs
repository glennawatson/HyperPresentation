// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace HyperPresentation.Controls.Generator;

/// <summary>Turns layout names into C# names.</summary>
internal static class Names
{
    /// <summary>The format that writes a type fully qualified, with the <c>?</c> of a reference type that can be null.</summary>
    private static readonly SymbolDisplayFormat AnnotatedFormat =
        SymbolDisplayFormat.FullyQualifiedFormat.AddMiscellaneousOptions(SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

    /// <summary>Turns a camel case name into Pascal case: the first letter up.</summary>
    /// <param name="name">The name.</param>
    /// <returns>The Pascal case name.</returns>
    internal static string Pascal(string name) =>
        name.Length == 0 || char.IsUpper(name[0]) ? name : $"{char.ToUpperInvariant(name[0])}{name.Remove(0, 1)}";

    /// <summary>Turns a Pascal case name into camel case: the first letter down.</summary>
    /// <param name="name">The name.</param>
    /// <returns>The camel case name.</returns>
    internal static string Camel(string name) =>
        name.Length == 0 || char.IsLower(name[0]) ? name : $"{char.ToLowerInvariant(name[0])}{name.Remove(0, 1)}";

    /// <summary>Gets whether a name can be a C# identifier.</summary>
    /// <param name="name">The name.</param>
    /// <returns><see langword="true"/> when it can.</returns>
    internal static bool IsIdentifier(string name) => SyntaxFacts.IsValidIdentifier(name) && SyntaxFacts.GetKeywordKind(name) == SyntaxKind.None;

    /// <summary>Gets whether a property name is one the generated class already uses.</summary>
    /// <param name="name">The name.</param>
    /// <returns><see langword="true"/> for Content, Build, Bind and the hooks.</returns>
    internal static bool IsReserved(string name) => name is "Content" or "Build" or "Bind" or HookReader.Built or HookReader.Bound;

    /// <summary>Gets a string as a C# literal.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The literal, quoted and escaped.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static string Literal(string text) => SymbolDisplay.FormatLiteral(text, true);

    /// <summary>
    /// Writes a type as fully qualified C#, without the <c>?</c> of the type itself and with that of each type inside it, so a
    /// <c>Box&lt;string?&gt;</c> is not written as a <c>Box&lt;string&gt;</c>.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <returns>The C#, such as <c>global::System.String</c>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static string Type(ITypeSymbol type) => type.WithNullableAnnotation(NullableAnnotation.NotAnnotated).ToDisplayString(AnnotatedFormat);

    /// <summary>Writes a type as fully qualified C#, keeping the <c>?</c> of a reference type that can be null.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The C#, such as <c>global::System.String?</c>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static string Annotated(ITypeSymbol type) => type.ToDisplayString(AnnotatedFormat);

    /// <summary>Gets whether a dotted binding path is made of identifiers, such as <c>SelectedTab.Title</c>.</summary>
    /// <param name="path">The path.</param>
    /// <returns><see langword="true"/> when every step is an identifier.</returns>
    internal static bool IsPath(string path)
    {
        foreach (var step in path.Split('.'))
        {
            if (!IsIdentifier(step))
            {
                return false;
            }
        }

        return true;
    }
}
