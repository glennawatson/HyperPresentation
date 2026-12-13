// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// Joins numbers of different types in a binding, such as a number box's <see langword="double"/> and a view model's
/// <see langword="int"/> or <see langword="decimal"/>. Where C# converts implicitly the value passes as it is; otherwise it goes
/// through <c>System.Convert</c>, which rounds to the nearest whole number, halves to even, and throws for a value the target cannot
/// hold, which the binding's error handler reports.
/// </summary>
internal static class NumberConversions
{
    /// <summary>Gets whether values of one type reach another only through a number conversion.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="from">The values' type.</param>
    /// <param name="to">The target type.</param>
    /// <returns><see langword="true"/> when both are numbers and C# does not convert one to the other implicitly.</returns>
    internal static bool Joins(LayoutContext context, ITypeSymbol from, ITypeSymbol to) =>
        MethodFor(to) is not null && MethodFor(from) is not null && !context.Symbols.Converts(from, to);

    /// <summary>Writes the C# that turns a value of one type into another, through a number conversion when one is needed.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="value">The C# for the value.</param>
    /// <param name="from">The value's type.</param>
    /// <param name="to">The target type.</param>
    /// <returns>The C# for the target's value.</returns>
    internal static string Convert(LayoutContext context, string value, ITypeSymbol from, ITypeSymbol to) =>
        Joins(context, from, to) ? $"global::System.Convert.{MethodFor(to)}({value})" : value;

    /// <summary>Gets the method of <c>System.Convert</c> that makes a number of a type.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The method's name, or <see langword="null"/> when the type is not a number.</returns>
    private static string? MethodFor(ITypeSymbol type) => type.SpecialType switch
    {
        SpecialType.System_SByte => "ToSByte",
        SpecialType.System_Byte => "ToByte",
        SpecialType.System_Int16 => "ToInt16",
        SpecialType.System_UInt16 => "ToUInt16",
        SpecialType.System_Int32 => "ToInt32",
        SpecialType.System_UInt32 => "ToUInt32",
        SpecialType.System_Int64 => "ToInt64",
        SpecialType.System_UInt64 => "ToUInt64",
        SpecialType.System_Single => "ToSingle",
        SpecialType.System_Double => "ToDouble",
        SpecialType.System_Decimal => "ToDecimal",
        _ => null,
    };
}
