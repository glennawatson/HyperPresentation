// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// Joins numbers of different types in a binding, such as a number box's <see langword="double"/> and a view model's
/// <see langword="int"/> or <see langword="decimal"/>. Where C# converts implicitly the value passes as it is; otherwise it goes
/// through <c>System.Convert</c>, which rounds to the nearest whole number, halves to even, and throws for a value the target cannot
/// hold. An enum counts as its underlying number, so a list's chosen index binds both ways to an enum whose members follow the list.
/// </summary>
internal static class NumberConversions
{
    /// <summary>Gets whether values of one type reach another only through a number conversion.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="from">The values' type.</param>
    /// <param name="to">The target type.</param>
    /// <returns><see langword="true"/> when both are numbers or enums and C# does not convert one to the other implicitly.</returns>
    internal static bool Joins(LayoutContext context, ITypeSymbol from, ITypeSymbol to) =>
        NumberOf(to) is not null && NumberOf(from) is not null && !context.Symbols.Converts(from, to);

    /// <summary>Writes the C# that turns a value of one type into another, through a number conversion when one is needed.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="value">The C# for the value.</param>
    /// <param name="from">The value's type.</param>
    /// <param name="to">The target type.</param>
    /// <returns>The C# for the target's value.</returns>
    internal static string Convert(LayoutContext context, string value, ITypeSymbol from, ITypeSymbol to)
    {
        if (NumberOf(to) is not { } target || NumberOf(from) is not { } source || context.Symbols.Converts(from, to))
        {
            return value;
        }

        var number = from.TypeKind == TypeKind.Enum ? $"({Names.Type(source)})({value})" : value;
        var made = $"global::System.Convert.{MethodFor(target)}({number})";
        return to.TypeKind == TypeKind.Enum ? $"({Names.Type(to)}){made}" : made;
    }

    /// <summary>Gets the number type a type is carried as: an enum's underlying type, a number's own type.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The number type, or <see langword="null"/> when the type is neither a number nor an enum.</returns>
    private static ITypeSymbol? NumberOf(ITypeSymbol type)
    {
        if (type is INamedTypeSymbol { TypeKind: TypeKind.Enum, EnumUnderlyingType: { } underlying })
        {
            return underlying;
        }

        return MethodFor(type) is null ? null : type;
    }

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
