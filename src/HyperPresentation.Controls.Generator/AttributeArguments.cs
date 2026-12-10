// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator;

/// <summary>Reads the constructor arguments of an attribute, which are missing or of no value when the attribute does not compile.</summary>
internal static class AttributeArguments
{
    /// <summary>Gets a constructor argument that is a number, such as an enum value.</summary>
    /// <param name="arguments">The attribute's constructor arguments.</param>
    /// <param name="index">The argument's place.</param>
    /// <param name="fallback">The number when the argument is missing or not a number.</param>
    /// <returns>The number.</returns>
    internal static int Number(ImmutableArray<TypedConstant> arguments, int index, int fallback) =>
        index < arguments.Length && arguments[index].Value is int value ? value : fallback;
}
