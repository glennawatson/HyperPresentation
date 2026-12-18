// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using CsCheck;

namespace HyperPresentation.Testing;

/// <summary>The properties every public enum of the toolkit keeps, which the fuzz tests of each enum run.</summary>
internal static class EnumFuzz
{
    /// <summary>The most values combined into one flag value.</summary>
    private const int MostCombined = 6;

    /// <summary>Checks that the defined values have distinct names and numbers, and that every one is read back from its name and from its number.</summary>
    /// <typeparam name="T">The enum.</typeparam>
    /// <exception cref="InvalidOperationException">The enum has no values, two values share a name or a number, or a value is not read back.</exception>
    internal static void RoundTrips<T>()
        where T : struct, Enum
    {
        var all = Enum.GetValues<T>();
        if (all.Length == 0 || all.Distinct().Count() != all.Length || Enum.GetNames<T>().Distinct(StringComparer.Ordinal).Count() != all.Length)
        {
            throw new InvalidOperationException($"{typeof(T).Name} has no values, or two values share a name or a number.");
        }

        Gen.Enum<T>().Sample(
            static value =>
            {
                var number = Convert.ToInt64(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture);
                if (!Enum.IsDefined(value) || !Enum.Parse<T>(value.ToString()).Equals(value) || !Enum.Parse<T>(number).Equals(value) || value.ToString("D") != number)
                {
                    throw new InvalidOperationException($"{value} was not read back from its name and number.");
                }
            },
            iter: FuzzCounts.Iterations);
    }

    /// <summary>Checks that combinations of the values of a flags enum keep every flag put in, print as names and are read back from them.</summary>
    /// <typeparam name="T">The flags enum.</typeparam>
    /// <exception cref="InvalidOperationException">A combination lost a flag or was not read back from its name.</exception>
    internal static void Combines<T>()
        where T : struct, Enum =>
        Gen.Enum<T>().Array[0, MostCombined].Sample(
            static parts =>
            {
                var bits = 0L;
                foreach (var part in parts)
                {
                    bits |= Convert.ToInt64(part, CultureInfo.InvariantCulture);
                }

                var combined = Enum.Parse<T>(bits.ToString(CultureInfo.InvariantCulture));
                if (Convert.ToInt64(combined, CultureInfo.InvariantCulture) != bits || !Enum.Parse<T>(combined.ToString()).Equals(combined))
                {
                    throw new InvalidOperationException($"{combined} was not read back from its name.");
                }

                foreach (var part in parts)
                {
                    if (!combined.HasFlag(part))
                    {
                        throw new InvalidOperationException($"{combined} lost the flag {part}.");
                    }
                }
            },
            iter: FuzzCounts.Iterations);
}
