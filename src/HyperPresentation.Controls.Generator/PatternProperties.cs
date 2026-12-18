// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator;

/// <summary>Finds the properties whose patterns the generator compiles ahead.</summary>
internal static class PatternProperties
{
    /// <summary>The attribute that gives the pattern.</summary>
    internal const string Attribute = $"{DeclaredLimits.Namespace}.RegularExpressionAttribute";

    /// <summary>The end of the name of each file written.</summary>
    internal const string FileSuffix = ".Pattern.cs";

    /// <summary>The type such a property has.</summary>
    private const string PatternType = "HyperPresentation.Core.Patterns.TextPattern";

    /// <summary>Gets the pattern a property asks to have compiled.</summary>
    /// <param name="symbol">The symbol.</param>
    /// <returns>
    /// The pattern of a static partial get-only <c>TextPattern</c> property marked <c>RegularExpression</c> whose body is the
    /// generator's to write, or <see langword="null"/> for anything else.
    /// </returns>
    internal static string? Pattern(ISymbol symbol) =>
        symbol is IPropertySymbol { IsStatic: true, IsPartialDefinition: true, SetMethod: null } property
        && property.Type.ToDisplayString() == PatternType
        && IsOurs(property.PartialImplementationPart)
        && DeclaredLimits.Find(property, "RegularExpressionAttribute") is { } attribute
            ? DeclaredLimits.Only(attribute) as string
            : null;

    /// <summary>Gets whether a property's body is missing still, or is the one the generator wrote.</summary>
    /// <param name="implementation">The implementing part, or <see langword="null"/>.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    private static bool IsOurs(IPropertySymbol? implementation) =>
        implementation is null || implementation.Locations[0].SourceTree!.FilePath.EndsWith(FileSuffix, StringComparison.Ordinal);
}
