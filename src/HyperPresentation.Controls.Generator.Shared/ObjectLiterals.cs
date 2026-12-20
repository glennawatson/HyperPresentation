// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator;

/// <summary>Tells a JSON object that binds a property from one that writes the property's value, by the object's first member.</summary>
internal static class ObjectLiterals
{
    /// <summary>
    /// Gets whether an object is a binding. It is, unless the property's type is one a JSON object can make and the first member
    /// is no member of a binding.
    /// </summary>
    /// <param name="json">The stream, on the object's start; it is not moved.</param>
    /// <param name="type">The property's type.</param>
    /// <returns><see langword="true"/> for a binding.</returns>
    internal static bool IsBinding(LayoutStream json, ITypeSymbol type)
    {
        var plain = type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable
            ? nullable.TypeArguments[0]
            : type.WithNullableAnnotation(NullableAnnotation.NotAnnotated);
        if (LiteralShapes.FullConstructor(plain) is null && LiteralShapes.SettableMembers(plain) is null)
        {
            return true;
        }

        var first = json.FirstMemberName();
        return first.Length == 0 || Array.IndexOf(BindingOptions.Keys, first) >= 0;
    }
}
