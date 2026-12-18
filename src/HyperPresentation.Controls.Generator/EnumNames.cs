// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator;

/// <summary>Reads the names and numbers of an enum's members.</summary>
internal static class EnumNames
{
    /// <summary>Gets the members of an enum and their numbers, in declaration order.</summary>
    /// <param name="type">The enum.</param>
    /// <returns>The members.</returns>
    internal static IEnumerable<IFieldSymbol> Members(ITypeSymbol type)
    {
        foreach (var member in type.GetMembers())
        {
            if (member is IFieldSymbol { HasConstantValue: true } field)
            {
                yield return field;
            }
        }
    }

    /// <summary>Gets whether every name of a comma separated text is a member, written as declared.</summary>
    /// <param name="type">The enum.</param>
    /// <param name="text">The names.</param>
    /// <returns><see langword="true"/> when all are.</returns>
    internal static bool AllNamed(ITypeSymbol type, string text)
    {
        if (text.IndexOf(',') >= 0 && !IsFlags(type))
        {
            return false;
        }

        foreach (var name in text.Split(','))
        {
            if (type.GetMembers(name.Trim()).IsEmpty)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Gets whether a number is a member's, or is made of the bits of members.</summary>
    /// <param name="type">The enum.</param>
    /// <param name="value">The number.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    internal static bool IsDefined(ITypeSymbol type, double value)
    {
        var whole = (long)value;
        if (Math.Abs(value - whole) > 0)
        {
            return false;
        }

        var bits = 0L;
        foreach (var member in Members(type))
        {
            var number = Convert.ToInt64(member.ConstantValue, CultureInfo.InvariantCulture);
            if (number == whole)
            {
                return true;
            }

            bits |= number;
        }

        return IsFlags(type) && whole == (whole & bits);
    }

    /// <summary>Gets whether an enum's members can be combined.</summary>
    /// <param name="type">The enum.</param>
    /// <returns><see langword="true"/> when it has <c>[Flags]</c>.</returns>
    internal static bool IsFlags(ITypeSymbol type)
    {
        foreach (var attribute in type.GetAttributes())
        {
            if (attribute.AttributeClass is { Name: nameof(FlagsAttribute), ContainingNamespace.Name: nameof(System) })
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Gets the number a layout's enum text stands for, its names in any casing of the first letter.</summary>
    /// <param name="type">The enum.</param>
    /// <param name="text">The name, or several separated by commas.</param>
    /// <returns>The number.</returns>
    internal static double NumberOf(ITypeSymbol type, string text)
    {
        var bits = 0L;
        foreach (var name in text.Split(','))
        {
            foreach (var member in type.GetMembers(Names.Pascal(name.Trim())))
            {
                bits |= Convert.ToInt64(((IFieldSymbol)member).ConstantValue, CultureInfo.InvariantCulture);
            }
        }

        return bits;
    }
}
