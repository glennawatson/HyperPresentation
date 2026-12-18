// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator;

/// <summary>Writes the C# that hands a value which may be null to something that takes none.</summary>
internal static class Nullness
{
    /// <summary>
    /// Writes a value as its destination takes it. Where the destination takes no null, a missing text becomes empty text, a
    /// missing array an empty one, and any other value is passed as it is, since there is nothing to stand in for it.
    /// </summary>
    /// <param name="code">The C# for the value.</param>
    /// <param name="from">The value's type.</param>
    /// <param name="to">The destination's type.</param>
    /// <returns>The C#.</returns>
    internal static string Filled(string code, ITypeSymbol from, ITypeSymbol to)
    {
        if (from.NullableAnnotation != NullableAnnotation.Annotated || from.IsValueType || to.IsValueType || to.NullableAnnotation != NullableAnnotation.NotAnnotated)
        {
            return code;
        }

        if (to.SpecialType == SpecialType.System_String)
        {
            return $"{code} ?? string.Empty";
        }

        return to is IArrayTypeSymbol ? $"{code} ?? []" : $"{code}!";
    }
}
