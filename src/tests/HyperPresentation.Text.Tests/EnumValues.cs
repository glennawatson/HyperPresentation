// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using CsCheck;
using HyperPresentation.Testing;

namespace HyperPresentation.Text.Tests;

/// <summary>Checks the rules every enum of the library keeps, and makes the code points the enums' lookups are given.</summary>
public static class EnumValues
{
    /// <summary>The largest Unicode code point.</summary>
    private const int LastCodePoint = 0x10FFFF;

    /// <summary>Gets code points from the whole range of Unicode, with the edges.</summary>
    public static Gen<int> CodePoints { get; } = Gen.Frequency(
        (FuzzCounts.Common, Gen.Int[0, 0x31000]),
        (FuzzCounts.Common, Gen.Int[0xA000, 0x1FFFF]),
        (FuzzCounts.Rare, Gen.OneOf(0, LastCodePoint)));

    /// <summary>Gets numbers that are not Unicode code points.</summary>
    public static Gen<int> NotCodePoints { get; } = Gen.OneOf(Gen.Int[int.MinValue, -1], Gen.Int[LastCodePoint + 1, int.MaxValue]);

    /// <summary>Determines whether a defined value is named, and its name parses back to it.</summary>
    /// <typeparam name="T">The enum.</typeparam>
    /// <param name="value">The value.</param>
    /// <returns><see langword="true"/> when the value is defined and round trips through its name.</returns>
    public static bool IsNamedAndParses<T>(T value)
        where T : struct, Enum => Enum.IsDefined(value) && Enum.Parse<T>(value.ToString()).Equals(value) && !char.IsDigit(value.ToString()[0]);

    /// <summary>Determines whether a number is a Unicode scalar value: a code point that is not half of a surrogate pair.</summary>
    /// <param name="number">The number.</param>
    /// <returns><see langword="true"/> when it is a scalar value.</returns>
    public static bool IsScalar(int number) => Rune.IsValid(number);

    /// <summary>Determines whether a value is one of the defined values of its enum.</summary>
    /// <typeparam name="T">The enum.</typeparam>
    /// <param name="value">The value.</param>
    /// <returns><see langword="true"/> when the value is defined.</returns>
    public static bool IsDefined<T>(T value)
        where T : struct, Enum => Enum.IsDefined(value);
}
