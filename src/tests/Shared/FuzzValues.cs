// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;

namespace HyperPresentation.Testing;

/// <summary>Edge-heavy generators of the plain .NET values the fuzz tests of several test projects share.</summary>
internal static class FuzzValues
{
    /// <summary>The longest generated array or list.</summary>
    internal const int ListLength = 6;

    /// <summary>The largest ordinary index or count.</summary>
    internal const int IndexLimit = 400;

    /// <summary>The largest ordinary number generated for a size or position.</summary>
    private const int Ordinary = 2_000;

    /// <summary>The most negative ordinary number generated for a size or position.</summary>
    private const int Low = -50;

    /// <summary>A small negative number other than -1.</summary>
    private const int FarNegative = -2;

    /// <summary>Text fragments known to trip up parsers and label builders.</summary>
    private static readonly string[] Hostile =
        [string.Empty, " ", "KDE", "kde", "GNOME", "plasma:KDE", "\0", "\u202e", "..", "%00", "C:\\", "😀", "\ud800", new('x', IndexLimit)];

    /// <summary>Gets ordinary sizes and positions, with NaN, the infinities, the extremes and zero now and then.</summary>
    internal static Gen<double> Double { get; } = Gen.Frequency(
        (FuzzCounts.Common, Gen.Double[Low, Ordinary]),
        (FuzzCounts.Rare, Gen.OneOf(double.NaN, double.PositiveInfinity, double.NegativeInfinity, 0D, -1D, double.MaxValue, double.MinValue, double.Epsilon)));

    /// <summary>Gets ordinary indexes and counts, with the extremes and small negatives now and then.</summary>
    internal static Gen<int> Int { get; } = Gen.Frequency(
        (FuzzCounts.Common, Gen.Int[-1, IndexLimit]),
        (FuzzCounts.Rare, Gen.OneOf(int.MinValue, int.MaxValue, FarNegative, 0)));

    /// <summary>Gets text mixing hostile fragments with random strings, or null.</summary>
    internal static Gen<string?> Text { get; } = Gen.Frequency(
        (FuzzCounts.Common, Gen.OneOf(Hostile).Select(static text => (string?)text)),
        (FuzzCounts.Common, Gen.String.Select(static text => (string?)text)),
        (FuzzCounts.Rare, Gen.Const((string?)null)));

    /// <summary>Gets single precision sizes and positions, with the same edges as <see cref="Double"/>.</summary>
    internal static Gen<float> Float { get; } = Double.Select(static value => (float)value);

    /// <summary>Gives null now and then among a generator's values, as callers without nullable annotations can pass.</summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="values">The values' generator.</param>
    /// <returns>The generator that also gives null.</returns>
    internal static Gen<T?> OrNull<T>(Gen<T> values)
        where T : class => Gen.Frequency((FuzzCounts.Common, values.Select(static value => (T?)value)), (FuzzCounts.Rare, Gen.Const((T?)null)));
}
